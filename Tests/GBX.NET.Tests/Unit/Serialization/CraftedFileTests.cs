using GBX.NET.Components;
using GBX.NET.Engines.Game;
using GBX.NET.Engines.MwFoundations;
using GBX.NET.Engines.Plug;
using GBX.NET.Engines.Script;
using GBX.NET.Exceptions;
using GBX.NET.Serialization;
using GBX.NET.Serialization.Chunking;
using GBX.NET.Tests.Mocks;

namespace GBX.NET.Tests.Unit.Serialization;

/// <summary>
/// A stack overflow cannot be caught, so a regression in the nesting tests ends the whole test process.
/// </summary>
[Category("Unit")]
public class CraftedFileTests
{
    private const int TooDeep = 100_000;

    [Test]
    public void ReadNode_NodesNestedTooDeep_ThrowsCatchableException()
    {
        using var stream = NestedTrees(TooDeep);
        using var reader = new GbxReader(stream);

        Assert.Throws<InsufficientExecutionStackException>(() => reader.ReadNode<CPlugTree>());
    }

    [Test]
    public async Task ReadNode_NodesWithinMaxDepth_ReadsAll()
    {
        using var stream = NestedTrees(10);
        using var reader = new GbxReader(stream, new GbxReadSettings { MaxDepth = 10 });

        var tree = reader.ReadNode<CPlugTree>()!;

        var depth = 1;
        while (tree.Children is { Count: > 0 } children)
        {
            tree = children[0]!;
            depth++;
        }

        await Assert.That(depth).IsEqualTo(10);
        await Assert.That(stream.Position).IsEqualTo(stream.Length);
    }

    [Test]
    public void ReadNode_NodesOverMaxDepth_Throws()
    {
        using var stream = NestedTrees(11);
        using var reader = new GbxReader(stream, new GbxReadSettings { MaxDepth = 10 });

        Assert.Throws<LengthLimitException>(() => reader.ReadNode<CPlugTree>());
    }

    [Test]
    public async Task ReadNode_ManySiblings_DoNotCountAsDepth()
    {
        using var stream = Payload(w =>
        {
            w.Write(0x0904F006u);
            w.Write(10);
            w.Write(50);
            for (var i = 0; i < 50; i++)
            {
                w.Write(i + 1);
                w.Write(0x0904F000u);
                w.Write(0xFACADE01u);
            }
            w.Write(0xFACADE01u);
        });
        using var reader = new GbxReader(stream, new GbxReadSettings { MaxDepth = 2 });

        await Assert.That(reader.ReadNode<CPlugTree>()!.Children!.Count).IsEqualTo(50);
    }

    [Test]
    public async Task ParseRefTable_DeeplyNestedFolders_ReadsAll()
    {
        using var stream = NestedFolders(TooDeep);
        using var reader = new GbxReader(stream);

        var refTable = new GbxRefTableReader(reader, new GbxHeader<CPlugTree>(GbxHeaderBasic.Default), null).Parse()!;

        await Assert.That(refTable.Files.Single().FilePath.Length).IsEqualTo(TooDeep * 2 + "File".Length);
        await Assert.That(stream.Position).IsEqualTo(stream.Length);
    }

    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task ParseRefTable_RepeatedNodeIndex_KeepsAllEntriesAndLinksFirst(bool headerOnly)
    {
        using var stream = Payload(w =>
        {
            w.Write(4); // External node count
            w.Write(0); // Ancestor level
            w.Write(0); // Folder count
            WriteExternalFile(w, "First.Gbx", nodeIndex: 1);
            WriteExternalFile(w, "Second.Gbx", nodeIndex: 1);
            WriteExternalResource(w, resourceIndex: 42, nodeIndex: 2);
            WriteExternalFile(w, "Third.Gbx", nodeIndex: 2);
            w.Write(1); // Node references
            w.Write(2);
        });
        using var reader = new GbxReader(stream);
        var parser = new GbxRefTableReader(reader, new GbxHeader<CPlugTree>(GbxHeaderBasic.Default), null);

        var refTable = (headerOnly ? parser.ParseHeaderOnly() : parser.Parse())!;

        await Assert.That(refTable.Files.Select(x => (x.FilePath, x.NodeIndex, x.UseFile)))
            .IsEquivalentTo([("First.Gbx", 1, true), ("Second.Gbx", 1, true), ("Third.Gbx", 2, true)], CollectionOrdering.Matching);
        await Assert.That(refTable.Resources.Select(x => (x.ResourceIndex, x.NodeIndex, x.Flags)))
            .IsEquivalentTo([(42, 2, 4)], CollectionOrdering.Matching);

        if (headerOnly)
        {
            return;
        }

        var file = reader.ReadNodeRef(new NodeRef<CMwNod>());
        var resource = reader.ReadNodeRef(new NodeRef<CMwNod>());

        await Assert.That((file.Descriptor as GbxRefTableFile)?.FilePath).IsEqualTo("First.Gbx");
        await Assert.That((resource.Descriptor as GbxRefTableResource)?.ResourceIndex).IsEqualTo(42);

        static void WriteExternalFile(GbxWriter w, string name, int nodeIndex)
        {
            w.Write(0); // Flags
            w.Write(name);
            w.Write(nodeIndex);
            w.Write(true); // Use file
            w.Write(0); // Folder index
        }

        static void WriteExternalResource(GbxWriter w, int resourceIndex, int nodeIndex)
        {
            w.Write(4); // Flags
            w.Write(resourceIndex);
            w.Write(nodeIndex);
            w.Write(true); // Use file
        }
    }

    [Test]
    public async Task ParseRefTable_FolderTree_KeepsStoredOrder()
    {
        // A/B, A/C/D, E
        using var stream = Payload(w =>
        {
            w.Write(5);
            w.Write(0);
            w.Write(2);
            w.Write("A");
            w.Write(2);
            w.Write("B");
            w.Write(0);
            w.Write("C");
            w.Write(1);
            w.Write("D");
            w.Write(0);
            w.Write("E");
            w.Write(0);
            for (var i = 1; i <= 5; i++) WriteFile(w, i, i);
        });
        using var reader = new GbxReader(stream);

        var refTable = new GbxRefTableReader(reader, new GbxHeader<CPlugTree>(GbxHeaderBasic.Default), null).Parse()!;

        await Assert.That(refTable.Files.Select(x => x.FilePath.Replace('\\', '/')))
            .IsEquivalentTo(["A/File", "A/B/File", "A/C/File", "A/C/D/File", "E/File"], CollectionOrdering.Matching);
    }

    [Test]
    [Arguments(3, false)]
    [Arguments(4, true)]
    public async Task ParseRefTable_MaxDepth_LimitsFolders(int depth, bool throws)
    {
        using var stream = NestedFolders(depth);
        using var reader = new GbxReader(stream, new GbxReadSettings { MaxDepth = 3 });
        var parser = new GbxRefTableReader(reader, new GbxHeader<CPlugTree>(GbxHeaderBasic.Default), null);

        if (throws)
        {
            Assert.Throws<LengthLimitException>(() => parser.Parse());
            return;
        }

        await Assert.That(parser.Parse()!.Files.Count).IsEqualTo(1);
    }

    [Test]
    public async Task ReadType_ScriptArraysNestedTooDeep_ThrowsCatchableException()
    {
        using var stream = new MemoryStream([.. Enumerable.Repeat((byte)CScriptTraitsMetadata.EScriptType.Array, TooDeep)]);
        using var reader = new GbxReader(stream);

        // Each level takes so little stack that all of them can fit into the default one on Linux
        var exception = RunOnThread(256 * 1024, () => CScriptTraitsMetadata.ReadType(reader, version: 4));

        await Assert.That(exception).IsTypeOf<InsufficientExecutionStackException>();
    }

    [Test]
    public void ReadSurf_CompoundsNestedTooDeep_ThrowsCatchableException()
    {
        using var stream = Payload(w =>
        {
            for (var i = 0; i < TooDeep; i++)
            {
                w.Write(13);
                w.Write(1);
            }
        });
        using var reader = new GbxReader(stream);

        Assert.Throws<InsufficientExecutionStackException>(() => CPlugSurface.ReadSurf(reader, surfVersion: 0));
    }

    [Test]
    public void ReadableWritable_StructuresNestedTooDeep_ThrowsCatchableException()
    {
        using var stream = Payload(w =>
        {
            for (var i = 0; i < TooDeep; i++)
            {
                w.Write(0); // Type with child nodes
                if (i == 0) w.Write(3); // Id version
                w.Write(-1); // Name
                w.Write(1); // Child count
            }
        });
        using var reader = new GbxReader(stream);
        using var rw = new GbxReaderWriter(reader);

        Assert.Throws<InsufficientExecutionStackException>(() => rw.ReadableWritable<CPlugFxSystem.EffectNode>(null));
    }

    [Test]
    public async Task ReadCollections_SmallStack_DoNotBufferOnStack()
    {
        const int Length = 900_000;
        using var stream = new MemoryStream(new byte[Length * 2]);
        using var reader = new GbxReader(stream);
        var arrayLength = 0;
        var listLength = 0;

        var thread = new Thread(() =>
        {
            arrayLength = reader.ReadArray<byte>(Length).Length;
            listLength = reader.ReadList<byte>(Length).Count;
        }, maxStackSize: 256 * 1024);
        thread.Start();
        thread.Join();

        await Assert.That(arrayLength).IsEqualTo(Length);
        await Assert.That(listLength).IsEqualTo(Length);
    }

    [Test]
    [Arguments(1_000)]
    [Arguments(900_000)]
    [Arguments(1_100_000)] // Too large for the pool
    public async Task ParseCompressedBody_SmallStack_DoesNotBufferOnStack(int size)
    {
        using var stream = CompressedTree(size, out var data);

        var tree = default(CPlugTree);
        var thread = new Thread(() => tree = Gbx.ParseNode<CPlugTree>(stream), maxStackSize: 256 * 1024);
        thread.Start();
        thread.Join();

        await Assert.That(ChunkData(tree!).AsSpan().SequenceEqual(data)).IsTrue();
    }

    [Test]
    [Arguments(1_000)]
    [Arguments(900_000)]
    [Arguments(1_100_000)]
    public async Task ParseCompressedBodyAsync_FragmentedStream_ReadsAll(int size)
    {
        using var compressed = CompressedTree(size, out var data);
        using var stream = new FragmentedReadStream(compressed.ToArray(), maxReadSize: 4000);

        var tree = await Gbx.ParseNodeAsync<CPlugTree>(stream);

        await Assert.That(ChunkData(tree).AsSpan().SequenceEqual(data)).IsTrue();
    }

    [Test]
    public async Task ParseCompressedBodyAsync_TruncatedBody_Throws()
    {
        using var compressed = CompressedTree(1_000, out _);
        using var stream = new MemoryStream(compressed.ToArray()[..500]);

        await Assert.ThrowsAsync<EndOfStreamException>(async () => await Gbx.ParseNodeAsync<CPlugTree>(stream));
    }

    [Test]
    public async Task ParseCompressedBodyAsync_BodyOverMaxDataSize_Throws()
    {
        using var stream = CompressedTree(1_000, out _);

        await Assert.ThrowsAsync<LengthLimitException>(async () => await Gbx.ParseNodeAsync<CPlugTree>(stream, new GbxReadSettings { MaxDataSize = 900 }));
    }

    [Test]
    public async Task ReadCollections_ByteLengthNotMultipleOfElement_ConsumesAllBytes()
    {
        using var stream = new MemoryStream([1, 0, 0, 0, 9, 9, 2, 0, 0, 0, 9, 9]);
        using var reader = new GbxReader(stream);

        await Assert.That(reader.ReadArray<int>(6, lengthInBytes: true)).IsEquivalentTo([1]);
        await Assert.That(stream.Position).IsEqualTo(6);
        await Assert.That(reader.ReadList<int>(6, lengthInBytes: true)).IsEquivalentTo([2]);
        await Assert.That(stream.Position).IsEqualTo(12);
    }

    [Test]
    [Arguments(0x03092011u)]
    [Arguments(0x0309300Du)]
    [Arguments(0x03093003u)]
    public async Task ReadInputs_CountOverAvailableData_DoesNotAllocateForIt(uint chunkId)
    {
        using var stream = Inputs(chunkId, count: 50_000_000);
        using var reader = new GbxReader(stream);

        var allocatedBefore = GC.GetAllocatedBytesForCurrentThread();
        Assert.Throws<EndOfStreamException>(() => ReadInputNode(reader, chunkId));
        var allocated = GC.GetAllocatedBytesForCurrentThread() - allocatedBefore;

        await Assert.That(allocated).IsLessThan(10_000_000);
    }

    [Test]
    [Arguments(0x03092011u, 2_000_000)]
    [Arguments(0x0309300Du, 2_000_000)]
    [Arguments(0x03093003u, 5_000_000)]
    [Arguments(0x03092011u, 500_000_000)] // Overflows an int when multiplied by the entry size
    [Arguments(0x0309300Du, 500_000_000)]
    public void ReadInputs_CountOverMaxDataSize_Throws(uint chunkId, int count)
    {
        using var stream = Inputs(chunkId, count);
        using var reader = new GbxReader(stream, new GbxReadSettings { MaxDataSize = 16_000_000 });

        Assert.Throws<LengthLimitException>(() => ReadInputNode(reader, chunkId));
    }

    [Test]
    [Arguments(1)]
    [Arguments(512)]
    [Arguments(513)]
    [Arguments(2000)]
    [Arguments(65536)]
    [Arguments(65537)]
    [Arguments(200000)] // Grows more than once
    public async Task ReadInputs_AcrossBlocks_ReadsAllInOrder(int count)
    {
        using var stream = Payload(w =>
        {
            for (var i = 0; i < count; i++)
            {
                w.Write(100000 + i);
                w.Write((byte)(i % 2));
                w.Write(1u);
            }
        });
        using var reader = new GbxReader(stream);

        var inputs = GBX.NET.Inputs.Input.ReadArray(reader, ["Accelerate", "Brake"], count);

        await Assert.That(inputs.Length).IsEqualTo(count);
        await Assert.That(inputs.Select(x => x.Time.TotalMilliseconds)).IsEquivalentTo(Enumerable.Range(0, count), CollectionOrdering.Matching);
        await Assert.That(inputs.Where((x, i) => i % 2 == 0).All(x => x is GBX.NET.Inputs.Accelerate)).IsTrue();
        await Assert.That(stream.Position).IsEqualTo(stream.Length);
    }

    [Test]
    public async Task NodeDict_ExpectedCountOverAvailableData_DoesNotAllocateForIt()
    {
        using var reader = new GbxReader(new MemoryStream()) { ExpectedNodeCount = 50_000_000 };

        var allocatedBefore = GC.GetAllocatedBytesForCurrentThread();
        var nodes = reader.NodeDict;
        var allocated = GC.GetAllocatedBytesForCurrentThread() - allocatedBefore;

        await Assert.That(nodes).IsEmpty();
        await Assert.That(allocated).IsLessThan(10_000_000);
    }

    [Test]
    public async Task CompressAndDecompress_DeeplyNestedFolders_KeepsHeader()
    {
        using var folders = NestedFolders(TooDeep);
        using var original = TreeGbx(w =>
        {
            w.Write(folders.ToArray());
            w.Write(0xFACADE01u);
        });
        using var compressed = new MemoryStream();
        using var decompressed = new MemoryStream();

        Gbx.Compress(original, compressed);
        compressed.Position = 0;
        Gbx.Decompress(compressed, decompressed);

        await Assert.That(decompressed.ToArray().AsSpan().SequenceEqual(original.ToArray())).IsTrue();
    }

    [Test]
    public async Task CompressAndDecompress_FolderTree_KeepsHeader()
    {
        // A/B, A/C/D, E
        using var original = TreeGbx(w =>
        {
            w.Write(1);
            w.Write(0);
            w.Write(2);
            w.Write("A");
            w.Write(2);
            w.Write("B");
            w.Write(0);
            w.Write("C");
            w.Write(1);
            w.Write("D");
            w.Write(0);
            w.Write("E");
            w.Write(0);
            WriteFile(w, nodeIndex: 1, dirIndex: 4);
            w.Write(0xFACADE01u);
        });
        using var compressed = new MemoryStream();
        using var decompressed = new MemoryStream();

        Gbx.Compress(original, compressed);
        compressed.Position = 0;
        Gbx.Decompress(compressed, decompressed);

        await Assert.That(decompressed.ToArray().AsSpan().SequenceEqual(original.ToArray())).IsTrue();
    }

    [Test]
    public async Task Decompress_UncompressedSizeOverLimit_Throws()
    {
        using var stream = TreeGbx(w =>
        {
            w.Write(0); // External node count
            w.Write(int.MaxValue); // Uncompressed size
            w.Write(0); // Compressed size
        });
        stream.GetBuffer()[7] = (byte)'C';

        await Assert.That(() => Gbx.Decompress(stream, new MemoryStream())).Throws<LengthLimitException>();
    }

    [Test]
    public async Task SaveHeader_DeeplyNestedFolders_ThrowsCatchableException()
    {
        using var folders = NestedFolders(TooDeep);
        using var stream = TreeGbx(w =>
        {
            w.Write(folders.ToArray());
            w.Write(0xFACADE01u);
        });
        var gbx = Gbx.ParseHeader(stream, new GbxReadSettings { ReadRawBody = true });

        // The path of every level is kept in memory, which takes gigabytes if all of them fit into the stack
        var exception = RunOnThread(256 * 1024, () => gbx.Save(new MemoryStream()));

        await Assert.That(exception).IsTypeOf<InsufficientExecutionStackException>();
    }

    [Test]
    [Arguments("Save")]
    [Arguments("DeepClone")]
    [Arguments("GetAllChildren")]
    [Arguments("GetAllChildrenWithLocation")]
    public async Task DeepTree_SmallerStackThanWhenRead_ThrowsCatchableException(string operation)
    {
        var tree = default(CPlugTree);
        using var stream = NestedTrees(10_000);
        using var reader = new GbxReader(stream);
        RunOnThread(256 * 1024 * 1024, () => tree = reader.ReadNode<CPlugTree>());

        var exception = RunOnThread(256 * 1024, () =>
        {
            switch (operation)
            {
                case "Save": tree!.Save(new MemoryStream()); break;
                case "DeepClone": tree!.DeepClone(); break;
                case "GetAllChildren": _ = tree!.GetAllChildren().Count(); break;
                case "GetAllChildrenWithLocation": _ = tree!.GetAllChildrenWithLocation().Count(); break;
            }
        });

        await Assert.That(exception).IsTypeOf<InsufficientExecutionStackException>();
    }

    [Test]
    public async Task GetAllChildren_TreeContainingItself_ThrowsCatchableException()
    {
        using var stream = TreeGbx(w =>
        {
            w.Write(0); // External node count
            w.Write(0x0904F006u);
            w.Write(10); // List version
            w.Write(1); // Child count
            w.Write(0); // Index of the main node
            w.Write(0xFACADE01u);
        });
        var tree = Gbx.ParseNode<CPlugTree>(stream);

        await Assert.That(tree.Children![0]).IsSameReferenceAs(tree);

        // Every child goes through all levels above it, which takes minutes on the 16 MB stack of GitHub's Ubuntu runners
        var exception = RunOnThread(256 * 1024, () => _ = tree.GetAllChildren().Count());
        var exceptionWithLocation = RunOnThread(256 * 1024, () => _ = tree.GetAllChildrenWithLocation().Count());

        await Assert.That(exception).IsTypeOf<InsufficientExecutionStackException>();
        await Assert.That(exceptionWithLocation).IsTypeOf<InsufficientExecutionStackException>();
    }

    [Test]
    [Arguments(100)]
    [Arguments(65_536)]
    [Arguments(50_000_000)]
    public async Task ReadCollections_CountOverAvailableData_DoNotAllocateForIt(int count)
    {
        var data = BitConverter.GetBytes(count);
        Action<GbxReader>[] reads =
        [
            r => r.ReadArray<int>(),
            r => r.ReadList<Vec2>(),
            r => r.ReadData(),
            r => r.ReadString(),
            r => r.ReadArrayId(),
            r => r.ReadArrayNodeRef<CPlugTree>(),
            r => r.ReadListNodeRef<CPlugTree>()
        ];

        foreach (var read in reads)
        {
            using var reader = new GbxReader(new MemoryStream(data));

            var allocatedBefore = GC.GetAllocatedBytesForCurrentThread();
            Assert.Throws<EndOfStreamException>(() => read(reader));
            var allocated = GC.GetAllocatedBytesForCurrentThread() - allocatedBefore;

            await Assert.That(allocated).IsLessThan(10_000_000);
        }
    }

    [Test]
    public async Task ReadCollections_LargeCountInAvailableData_ReadsAll()
    {
        const int Count = 100_000;
        using var stream = new MemoryStream(new byte[Count * 5]);
        using var reader = new GbxReader(stream);

        await Assert.That(reader.ReadArray<byte>(Count).Length).IsEqualTo(Count);
        await Assert.That(reader.ReadArray<int>(Count).Length).IsEqualTo(Count);
        await Assert.That(stream.Position).IsEqualTo(stream.Length);
    }

    [Test]
    public async Task ReadJaggedArray_LongRowsWithoutAny_ReturnsEmpty()
    {
        using var reader = new GbxReader(new MemoryStream());

        await Assert.That(reader.ReadJaggedArray<int>(innerLength: 100_000, outerLength: 0)).IsEmpty();
    }

    [Test]
    public async Task ReadIndexBuffer_CountOverAvailableData_DoesNotAllocateForIt()
    {
        using var stream = Payload(w =>
        {
            w.Write(0x09057000u);
            w.Write(0); // Flags
            w.Write(500_000_000);
        });
        using var reader = new GbxReader(stream);

        var allocatedBefore = GC.GetAllocatedBytesForCurrentThread();
        Assert.Throws<EndOfStreamException>(() => reader.ReadNode<CPlugIndexBuffer>());
        var allocated = GC.GetAllocatedBytesForCurrentThread() - allocatedBefore;

        await Assert.That(allocated).IsLessThan(10_000_000);
    }

    [Test]
    public async Task ReadTriangles_PositionsOverAvailableData_DoesNotAllocateForThem()
    {
        const int KeyCount = 5_000;
        const int VertexCount = 100_000;
        using var stream = Payload(w =>
        {
            w.Write(KeyCount);
            w.Write(new byte[KeyCount * 4]); // Times
            w.Write(KeyCount);
            w.Write(VertexCount);
            w.Write(new byte[VertexCount * 12]); // Only the first row
        });
        using var rw = new GbxReaderWriter(new GbxReader(stream));

        var allocatedBefore = GC.GetAllocatedBytesForCurrentThread();
        Assert.Throws<LengthLimitException>(() => new CGameCtnMediaBlockTriangles.Chunk03029000().ReadWrite(new CGameCtnMediaBlockTriangles2D(), rw));
        var allocated = GC.GetAllocatedBytesForCurrentThread() - allocatedBefore;

        await Assert.That(allocated).IsLessThan(10_000_000);
    }

    [Test]
    public void ParseRefTable_ManyFilesInLongPath_Throws()
    {
        using var stream = Payload(w =>
        {
            w.Write(1_000);
            w.Write(0);
            w.Write(1);
            w.Write(new string('A', 10_000));
            w.Write(0);
            for (var i = 1; i <= 1_000; i++) WriteFile(w, i, dirIndex: 1);
        });
        using var reader = new GbxReader(stream, new GbxReadSettings { MaxDataSize = 1_000_000 });

        Assert.Throws<LengthLimitException>(() => new GbxRefTableReader(reader, new GbxHeader<CPlugTree>(GbxHeaderBasic.Default), null).Parse());
    }

    [Test]
    public void ReadGhostSamples_ManyWithoutData_Throws()
    {
        using var stream = Payload(w =>
        {
            w.Write(0x0A02B000u);
            w.Write(1); // Fixed time step
            w.Write(0);
            w.Write(100); // Sample period
            w.Write(1); // Version
            w.Write(0); // State buffer size
            w.Write(1_000_000_000); // Sample count
            w.Write(0); // First sample offset
            w.Write(0); // Size per sample
        });
        using var reader = new GbxReader(stream);

        Assert.Throws<LengthLimitException>(() => new CGameGhost.Data().ReadNew(reader, version: 0));
    }

    [Test]
    [Arguments(0)] // Stored size is lower than the real one
    [Arguments(1_000_000)]
    public async Task ZlibData_OverMaxDataSize_Throws(int storedSize)
    {
        using var compressed = new MemoryStream();
        Gbx.ZLib.Compress(new MemoryStream(new byte[1_000_000]), compressed);
        using var stream = Payload(w =>
        {
            w.Write(storedSize);
            w.Write((int)compressed.Length);
            w.Write(compressed.ToArray());
        });
        using var reader = new GbxReader(stream, new GbxReadSettings { MaxDataSize = 500_000 });

        // Decompressed later, when the settings are no longer around
        var data = reader.ReadZlibData();

        await Assert.That(() => data.OpenDecompressedReader()).Throws<LengthLimitException>();
    }

    [Test]
    [Arguments(0)]
    [Arguments(1_000)]
    [Arguments(200_000)]
    public async Task ZlibData_DifferentStoredSize_DecompressesAll(int storedSize)
    {
        var random = new byte[200_000];
        new Random(1).NextBytes(random);
        using var compressed = new MemoryStream();
        Gbx.ZLib.Compress(new MemoryStream(random), compressed);

        using var reader = new ZlibData(storedSize, compressed.ToArray(), exception: null).OpenDecompressedReader();

        await Assert.That(reader.ReadToEnd().AsSpan().SequenceEqual(random)).IsTrue();
    }

    [Test]
    [Arguments(0)]
    [Arguments(1)]
    [Arguments(1024)]
    [Arguments(1025)]
    [Arguments(5_000_000)]
    public async Task WriteData_ShorterThanLength_WritesZeros(int padding)
    {
        using var stream = new MemoryStream();
        using var writer = new GbxWriter(stream);

        writer.WriteData([1, 2], length: 2 + padding);
        writer.WriteData(null, length: padding);

        await Assert.That(stream.Length).IsEqualTo(2 + padding * 2);
        await Assert.That(stream.ToArray().AsSpan(2).IndexOfAnyExcept((byte)0)).IsEqualTo(-1);
    }

    private static Exception? RunOnThread(int maxStackSize, Action action)
    {
        var exception = default(Exception);
        var thread = new Thread(() =>
        {
            try
            {
                action();
            }
            catch (Exception ex)
            {
                exception = ex;
            }
        }, maxStackSize);
        thread.Start();
        thread.Join();
        return exception;
    }

    /// <summary>
    /// Uncompressed <see cref="CPlugTree"/> Gbx up to the node count, with <paramref name="write"/> adding the rest.
    /// </summary>
    private static MemoryStream TreeGbx(Action<GbxWriter> write) => Payload(w =>
    {
        w.Write("GBX"u8.ToArray());
        w.Write((short)6);
        w.Write("BUUR"u8.ToArray());
        w.Write(0x0904F000u);
        w.Write(0); // User data size
        w.Write(1); // Node count
        write(w);
    });

    private static MemoryStream CompressedTree(int size, out byte[] data)
    {
        var random = new byte[size];
        new Random(1).NextBytes(random); // Random data stays about the same size when compressed
        data = random;

        using var uncompressed = Payload(w =>
        {
            w.Write("GBX"u8.ToArray());
            w.Write((short)6);
            w.Write("BUUR"u8.ToArray());
            w.Write(0x0904F000u);
            w.Write(0); // User data size
            w.Write(1); // Node count
            w.Write(0); // External node count
            w.Write(0x0904FFFEu); // Unknown chunk
            w.Write(0x534B4950u);
            w.Write(size);
            w.Write(random);
            w.Write(0xFACADE01u);
        });

        var compressed = new MemoryStream();
        Gbx.Compress(uncompressed, compressed);
        compressed.Position = 0;
        return compressed;
    }

    private static byte[] ChunkData(CPlugTree tree) => ((SkippableChunk)tree.Chunks.Single()).Data!;

    private static void ReadInputNode(GbxReader reader, uint chunkId)
    {
        if ((chunkId & 0xFFFFF000) == 0x03092000)
        {
            reader.ReadNode<CGameCtnGhost>();
            return;
        }

        reader.ReadNode<CGameCtnReplayRecord>();
    }

    private static MemoryStream Inputs(uint chunkId, int count) => Payload(w =>
    {
        w.Write(chunkId);
        w.Write(1000); // Events duration
        w.Write(0); // Version
        w.Write(0); // Input name count
        w.Write(count);
        w.Write(0); // Input count limit, or a zero timestamp
    });

    private static MemoryStream NestedTrees(int depth) => Payload(w =>
    {
        for (var i = 1; i < depth; i++)
        {
            w.Write(0x0904F006u);
            w.Write(10); // List version
            w.Write(1); // Child count
            w.Write(i); // Node index
            w.Write(0x0904F000u);
        }

        for (var i = 0; i < depth; i++)
        {
            w.Write(0xFACADE01u);
        }
    });

    private static MemoryStream NestedFolders(int depth) => Payload(w =>
    {
        w.Write(1); // External node count
        w.Write(0); // Ancestor level

        for (var i = 0; i < depth; i++)
        {
            w.Write(1);
            w.Write("A");
        }

        w.Write(0);
        WriteFile(w, nodeIndex: 1, dirIndex: depth);
    });

    private static void WriteFile(GbxWriter w, int nodeIndex, int dirIndex)
    {
        w.Write(1); // Flags
        w.Write("File");
        w.Write(nodeIndex);
        w.Write(true); // Use file
        w.Write(dirIndex);
    }

    private static MemoryStream Payload(Action<GbxWriter> write)
    {
        var stream = new MemoryStream();
        using var writer = new GbxWriter(stream);
        write(writer);
        stream.Position = 0;
        return stream;
    }
}
