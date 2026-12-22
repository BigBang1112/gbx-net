using GBX.NET.Engines.Game;
using GBX.NET.Exceptions;
using GBX.NET.Serialization;
using System.Text;

namespace GBX.NET.Tests.Unit.Serialization;

[Category("Unit")]
public class GbxWriterTests
{
    [Test]
    public async Task Constructor_OutputStream_AssignsBaseStream()
    {
        // Arrange
        using var ms = new MemoryStream();

        // Act
        using var w = new GbxWriter(ms);

        // Assert
        await Assert.That(w.BaseStream).IsSameReferenceAs(ms);
    }

    [Test]
    public async Task Constructor_OutputStreamWithLeaveOpen_AssignsBaseStream()
    {
        // Arrange
        using var ms = new MemoryStream();

        // Act
        using var w = new GbxWriter(ms);

        // Assert
        await Assert.That(w.BaseStream).IsSameReferenceAs(ms);
    }

    [Test]
    [Arguments(null, (byte)3)]
    [Arguments((byte)0, (byte)0)]
    [Arguments((byte)2, (byte)2)]
    public async Task WritePackDesc_UsesConfiguredVersion(byte? configuredVersion, byte expectedVersion)
    {
        using var stream = new MemoryStream();
        using var writer = new GbxWriter(stream, new GbxWriteSettings { PackDescVersion = configuredVersion });

        writer.Write(new PackDesc("Skin.zip"));

        await Assert.That(stream.ToArray()[0]).IsEqualTo(expectedVersion);
    }

    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task WriteBufferedPayload_UsesParentSerializationOptions(bool compressed)
    {
        using var stream = new MemoryStream();
        using var writer = new GbxWriter(stream, new GbxWriteSettings { PackDescVersion = 0 })
        {
            ClassIdRemapMode = ClassIdRemapMode.Id2006
        };

        if (compressed)
        {
            writer.WriteZlibData(null, WritePayload);
        }
        else
        {
            writer.WriteEncapsulated(WritePayload);
        }

        stream.Position = 0;
        using var reader = new GbxReader(stream);
        if (compressed)
        {
            using var payloadReader = reader.ReadZlibData().OpenDecompressedReader();
            await AssertPayload(payloadReader);
        }
        else
        {
            using var payload = new MemoryStream(reader.ReadEncapsulated().Data);
            using var payloadReader = new GbxReader(payload);
            await AssertPayload(payloadReader);
        }

        static void WritePayload(GbxWriter writer)
        {
            writer.Write(new PackDesc("Skin.zip"));
            writer.WriteChunkId(0x2E001123);
        }

        static async Task AssertPayload(GbxReader reader)
        {
            await Assert.That(reader.ReadPackDesc().FilePath).IsEqualTo("Skin.zip");
            await Assert.That(reader.PackDescVersion).IsEqualTo((byte)0);
            await Assert.That(reader.ReadUInt32()).IsEqualTo(0x2400A123u);
        }
    }

    [Test]
    [Arguments(null, (byte)2)]
    [Arguments((byte)0, (byte)0)]
    public async Task Save_PrefersConfiguredPackDescVersionOverGbxVersion(byte? configuredVersion, byte expectedVersion)
    {
        var node = new CGameCtnMediaBlockSound { Sound = new PackDesc("sound.ogg") };
        node.Chunks.Add(new CGameCtnMediaBlockSound.Chunk030A7001());
        var gbx = new Gbx<CGameCtnMediaBlockSound>(node)
        {
            PackDescVersion = 2,
            BodyCompression = GbxCompression.Uncompressed
        };
        using var stream = new MemoryStream();

        gbx.Save(stream, new GbxWriteSettings { PackDescVersion = configuredVersion });
        stream.Position = 0;

        var parsed = Gbx.Parse<CGameCtnMediaBlockSound>(stream);
        await Assert.That(parsed.PackDescVersion).IsEqualTo(expectedVersion);
    }

    [Test]
    public async Task WriteGbxMagic_EmptyStream_WritesExpectedMagic()
    {
        // Arrange
        using var ms = new MemoryStream();
        using var w = new GbxWriter(ms);

        // Act
        w.WriteGbxMagic();

        // Assert
        await Assert.That(ms.Position).IsEqualTo(3);

        var data = ms.ToArray();
        await Assert.That((char)data[0]).IsEqualTo('G');
        await Assert.That((char)data[1]).IsEqualTo('B');
        await Assert.That((char)data[2]).IsEqualTo('X');
    }

    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task Write_BooleanValue_WritesFourBytes(bool value)
    {
        // Arrange
        using var ms = new MemoryStream();
        using var w = new GbxWriter(ms);

        // Act
        w.Write(value);

        // Assert
        await Assert.That(ms.Position).IsEqualTo(4);

        var data = ms.ToArray();
        await Assert.That(data).IsEquivalentTo((byte[])[value ? (byte)1 : (byte)0, 0, 0, 0], CollectionOrdering.Matching);
    }

    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task Write_BooleanWithAsByteFalse_WritesFourBytes(bool value)
    {
        // Arrange
        using var ms = new MemoryStream();
        using var w = new GbxWriter(ms);

        // Act
        w.Write(value, asByte: false);

        // Assert
        await Assert.That(ms.Position).IsEqualTo(4);

        var data = ms.ToArray();
        await Assert.That(data).IsEquivalentTo((byte[])[value ? (byte)1 : (byte)0, 0, 0, 0], CollectionOrdering.Matching);
    }

    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task Write_BooleanWithAsByteTrue_WritesOneByte(bool value)
    {
        // Arrange
        using var ms = new MemoryStream();
        using var w = new GbxWriter(ms);

        // Act
        w.Write(value, asByte: true);

        // Assert
        await Assert.That(ms.Position).IsEqualTo(1);

        var data = ms.ToArray();
        await Assert.That(data).IsEquivalentTo((byte[])[value ? (byte)1 : (byte)0], CollectionOrdering.Matching);
    }

    [Test]
    [Arguments(null)]
    [Arguments("")]
    public async Task WriteString_BytePrefixNullOrEmpty_WritesZeroLength(string? value)
    {
        // Arrange
        using var ms = new MemoryStream();
        using var w = new GbxWriter(ms);

        // Act
        w.Write(value, StringLengthPrefix.Byte);

        // Assert
        await Assert.That(ms.Position).IsEqualTo(1);

        var data = ms.ToArray();
        await Assert.That(data).IsEquivalentTo((byte[])[0], CollectionOrdering.Matching);
    }

    [Test]
    public async Task WriteString_BytePrefixNonEmpty_WritesLengthAndUtf8Bytes()
    {
        // Arrange
        using var ms = new MemoryStream();
        using var w = new GbxWriter(ms);

        // Act
        w.Write("Hi!", StringLengthPrefix.Byte);

        // Assert
        await Assert.That(ms.Position).IsEqualTo(4);

        var data = ms.ToArray();
        await Assert.That(data).IsEquivalentTo((byte[])[3, (byte)'H', (byte)'i', (byte)'!'], CollectionOrdering.Matching);
    }

    [Test]
    public async Task WriteString_BytePrefixLengthOver255_ThrowsLengthLimitException()
    {
        // Arrange
        using var ms = new MemoryStream();
        using var w = new GbxWriter(ms);

        // Act & Assert
        Assert.Throws<LengthLimitException>(() => w.Write(GetRandomString(256), StringLengthPrefix.Byte));
        await Assert.That(ms.Position).IsEqualTo(0);
    }

    [Test]
    public async Task WriteString_BytePrefixUtf8LengthOver255_ThrowsLengthLimitException()
    {
        // Arrange
        using var ms = new MemoryStream();
        using var w = new GbxWriter(ms);

        // Act & Assert
        Assert.Throws<LengthLimitException>(() => w.Write(GetRandomString(254) + "š", StringLengthPrefix.Byte));
        await Assert.That(ms.Position).IsEqualTo(0);
    }

    [Test]
    [Arguments(null)]
    [Arguments("")]
    public async Task WriteString_Int32PrefixNullOrEmpty_WritesZeroLength(string? value)
    {
        // Arrange
        using var ms = new MemoryStream();
        using var w = new GbxWriter(ms);

        // Act
        w.Write(value);

        // Assert
        await Assert.That(ms.Position).IsEqualTo(4);

        var data = ms.ToArray();
        await Assert.That(data).IsEquivalentTo((byte[])[0, 0, 0, 0], CollectionOrdering.Matching);
    }

    [Test]
    public async Task WriteString_Int32PrefixNonEmpty_WritesLengthAndUtf8Bytes()
    {
        // Arrange
        using var ms = new MemoryStream();
        using var w = new GbxWriter(ms);

        // Act
        w.Write("Hi!", StringLengthPrefix.Int32);

        // Assert
        await Assert.That(ms.Position).IsEqualTo(7);

        var data = ms.ToArray();
        await Assert.That(data).IsEquivalentTo((byte[])[3, 0, 0, 0, (byte)'H', (byte)'i', (byte)'!'], CollectionOrdering.Matching);
    }

    [Test]
    public async Task WriteString_Int32PrefixLargeText_WritesLengthAndUtf8Bytes()
    {
        // Arrange
        using var ms = new MemoryStream();
        using var w = new GbxWriter(ms);
        var str = GetRandomString(128);
        var expected = BitConverter.GetBytes(str.Length).Concat(Encoding.UTF8.GetBytes(str)).ToArray();

        // Act
        w.Write(str, StringLengthPrefix.Int32);

        // Assert
        await Assert.That(ms.Position).IsEqualTo(132);

        var data = ms.ToArray();
        await Assert.That(data).IsEquivalentTo(expected, CollectionOrdering.Matching);
    }

    [Test]
    public async Task WriteString_Int32PrefixVeryLargeText_WritesLengthAndUtf8Bytes()
    {
        // Arrange
        using var ms = new MemoryStream();
        using var w = new GbxWriter(ms);
        var str = GetRandomString(ushort.MaxValue);
        var expected = BitConverter.GetBytes(str.Length).Concat(Encoding.UTF8.GetBytes(str)).ToArray();

        // Act
        w.Write(str, StringLengthPrefix.Int32);

        // Assert
        await Assert.That(ms.Position).IsEqualTo(ushort.MaxValue + 4);

        var data = ms.ToArray();
        await Assert.That(data).IsEquivalentTo(expected, CollectionOrdering.Matching);
    }

    private static string GetRandomString(int length)
    {
        const string chars = "ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789";
        return new string(Enumerable.Repeat(chars, length)
            .Select(s => s[Random.Shared.Next(s.Length)]).ToArray());
    }
}
