using GBX.NET.Components;
using Microsoft.Extensions.Logging;

namespace GBX.NET.Serialization;

internal sealed class GbxRefTableReader(GbxReader reader, GbxHeader header, string? fileSystemPath)
{
    private readonly ILogger? logger = reader.Settings.Logger;

    private GbxReadSettings Settings => reader.Settings;

    /// <summary>
    /// Parses the reference table and provides its descriptors to the reader, so that the body can link them to nodes.
    /// </summary>
    public GbxRefTable? Parse()
    {
        var refTable = Parse(out var externalNodes);

        if (refTable is null)
        {
            return null;
        }

        var refTableForReader = new Dictionary<int, GbxRefTableNode>();

        foreach (var node in externalNodes)
        {
            // Some game files list the same node index more than once. The first entry is kept for lookups.
            if (refTableForReader.ContainsKey(node.NodeIndex))
            {
                continue;
            }

            refTableForReader.Add(node.NodeIndex, node switch
            {
                UnlinkedGbxRefTableFile file => new GbxRefTableFile(refTable, file.Flags, file.UseFile, file.FilePath),
                UnlinkedGbxRefTableResource resource => new GbxRefTableResource(refTable, resource.Flags, resource.UseFile, resource.ResourceIndex),
                _ => throw new NotSupportedException("Unknown reference table node.")
            });
        }

        reader.LoadRefTable(refTableForReader);

        return refTable;
    }

    /// <summary>
    /// Parses the reference table without descriptors that can resolve nodes.
    /// </summary>
    /// <remarks>
    /// Resolving a node can parse any Gbx, so using <see cref="GbxRefTableFile"/> here would keep every body chunk in trimmed apps that only read headers.
    /// </remarks>
    public GbxRefTable? ParseHeaderOnly() => Parse(out _);

    private GbxRefTable? Parse(out List<UnlinkedGbxRefTableNode> externalNodes)
    {
        // In the order they are stored
        externalNodes = [];

        var numExternalNodes = reader.ReadInt32();

        logger?.LogDebug("Number of external nodes: {NumExternalNodes}", numExternalNodes);

        if (numExternalNodes == 0)
        {
            return null;
        }

        if (numExternalNodes < 0)
        {
            throw new InvalidDataException($"Number of external nodes is negative ({numExternalNodes}).");
        }

        if (numExternalNodes > 1_000_000)
        {
            throw new InvalidDataException($"Number of external nodes is way too many ({numExternalNodes}). Maybe OpenPlanetHookExtractMode is on?");
        }

        using var _ = logger?.BeginScope("RefTable");

        var refTable = new GbxRefTable
        {
            AncestorLevel = reader.ReadInt32(),
            ReadSettings = Settings,
            FileSystemPath = fileSystemPath
        };

        logger?.LogDebug("Ancestor level: {AncestorLevel}", refTable.AncestorLevel);

        var root = new Dir(string.Empty, Parent: null);

        var directoryList = ReadDirectories(root);

        var unlinkedFiles = new List<UnlinkedGbxRefTableFile>();
        var unlinkedResources = new List<UnlinkedGbxRefTableResource>();

        var maxPathLength = Settings.MaxDataSize ?? GbxReader.MaxDataSize;
        var totalPathLength = 0L;

        for (var i = 0; i < numExternalNodes; i++)
        {
            var flags = reader.ReadInt32();
            var isResource = (flags & 4) != 0;

            var name = string.Empty;
            var resourceIndex = default(int?);

            if (isResource)
            {
                resourceIndex = reader.ReadInt32();
            }
            else
            {
                name = reader.ReadString();
            }

            var nodeIndex = reader.ReadInt32();
            var useFile = header.Basic.Version >= 5 && reader.ReadBoolean();

            if (isResource)
            {
                var resource = new UnlinkedGbxRefTableResource(flags, useFile, nodeIndex, resourceIndex.GetValueOrDefault());
                logger?.LogInformation("External resource: Index: {ResourceIndex}, Flags: {Flags}, UseFile: {UseFile}", resource.ResourceIndex, flags, useFile);

                unlinkedResources.Add(resource);
                externalNodes.Add(resource);
                continue;
            }

            var dirIndex = reader.ReadInt32() - 1;
            var directoryPath = dirIndex == -1 ? string.Empty : directoryList[dirIndex].Path;

            // Every file repeats the path of its folder, so many files in a long path can take much more memory than the file itself
            totalPathLength += directoryPath.Length + name.Length;

            if (totalPathLength > maxPathLength)
            {
                throw new LengthLimitException($"File paths in the reference table exceed maximum allowed size {maxPathLength}.");
            }

            var filePath = dirIndex == -1 ? name : Path.Combine(directoryPath, name);

            var file = new UnlinkedGbxRefTableFile(flags, useFile, nodeIndex, filePath);
            logger?.LogInformation("External file: {FilePath}, Flags: {Flags}, UseFile: {UseFile}", filePath, flags, useFile);

            unlinkedFiles.Add(file);
            externalNodes.Add(file);
        }

        refTable.Files = unlinkedFiles;
        refTable.Resources = unlinkedResources;

        return refTable;
    }

    /// <summary>
    /// Reads all folders in the order they are stored, each one followed by its subfolders.
    /// </summary>
    private List<Dir> ReadDirectories(Dir root)
    {
        var directories = new List<Dir>();

        // Folders can be nested without a limit, so recursion could overflow the stack
        var pending = new Stack<(Dir Dir, int RemainingChildren)>();
        pending.Push((root, reader.ReadInt32()));

        while (pending.Count > 0)
        {
            var (currentDir, remainingChildren) = pending.Pop();

            if (remainingChildren <= 0)
            {
                continue;
            }

            pending.Push((currentDir, remainingChildren - 1));

            if (pending.Count > Settings.MaxDepth)
            {
                throw new LengthLimitException($"Folder depth in the reference table exceeds maximum allowed depth {Settings.MaxDepth}.");
            }

            var subDir = new Dir(reader.ReadString(), currentDir);

            logger?.LogTrace("Dir: {Dir}", subDir);

            directories.Add(subDir);
            pending.Push((subDir, reader.ReadInt32()));
        }

        return directories;
    }

    private sealed record Dir(string Name, Dir? Parent)
    {
        private string? path;

        public string Path => path ??= GetPath();

        public override string ToString() => Path;

        private string GetPath()
        {
            var names = new Stack<string>();

            for (var dir = this; dir is not null; dir = dir.Parent)
            {
                names.Push(dir.Name);
            }

            return System.IO.Path.Combine(names.ToArray());
        }
    }
}
