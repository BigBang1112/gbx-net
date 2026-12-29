namespace GBX.NET.Components;

public sealed class GbxRefTable : IDeepCloneable
{
    private GbxReadSettings readSettings;
    private IDictionary<string, Func<Gbx>> externalNodes = new Dictionary<string, Func<Gbx>>();
    private IDictionary<string, Func<CancellationToken, Task<Gbx>>> externalNodesAsync = new Dictionary<string, Func<CancellationToken, Task<Gbx>>>();

    /// <summary>
    /// Settings used to parse external files and propagated to their reference tables.
    /// </summary>
    public GbxReadSettings ReadSettings
    {
        get => readSettings;
        init => readSettings = value;
    }

    internal NodeRefLoadContext? LoadContext { get; set; }
    internal bool InferAncestorLevelOnWrite { get; set; }
    internal bool UseOutputDirectory { get; init; }

    public int AncestorLevel { get; set; }

    /// <summary>
    /// Files in the reference table, available for header-only preview and minimal reference table modifications. This won't be serialized back to Gbx, except if <see cref="GbxBody.RawData"/> is set (for example when <see cref="GbxReadSettings.ReadRawBody"/> was enabled).
    /// </summary>
    public IReadOnlyCollection<UnlinkedGbxRefTableFile> Files { get; internal set; } = [];

    /// <summary>
    /// Resources in the reference table, available for header-only preview and minimal reference table modifications. This won't be serialized back to Gbx, except if <see cref="GbxBody.RawData"/> is set (for example when <see cref="GbxReadSettings.ReadRawBody"/> was enabled).
    /// </summary>
    public IReadOnlyCollection<UnlinkedGbxRefTableResource> Resources { get; internal set; } = [];

    /// <summary>
    /// Synchronous file resolvers, keyed by descriptor path, used when no file-system path is configured.
    /// </summary>
    public IDictionary<string, Func<Gbx>> ExternalNodes
    {
        get => externalNodes;
        set => externalNodes = value ?? throw new ArgumentNullException(nameof(value));
    }

    /// <summary>
    /// Asynchronous file resolvers. Async resolution prefers these and falls back to <see cref="ExternalNodes"/>.
    /// </summary>
    /// <remarks>
    /// Canceling one waiter does not cancel a shared load. The resolver receives <see cref="CancellationToken.None"/>.
    /// </remarks>
    public IDictionary<string, Func<CancellationToken, Task<Gbx>>> ExternalNodesAsync
    {
        get => externalNodesAsync;
        set => externalNodesAsync = value ?? throw new ArgumentNullException(nameof(value));
    }

    /// <summary>
    /// Creates a file descriptor owned by this table without resolving it or adding it to the header preview.
    /// </summary>
    public GbxRefTableFile CreateFile(string filePath, int flags = 0, bool useFile = true)
    {
        if ((flags & 4) != 0)
        {
            throw new ArgumentException("A file descriptor cannot have the resource flag.", nameof(flags));
        }

        return new(this, flags, useFile, filePath);
    }

    /// <summary>
    /// Creates a resource descriptor owned by this table without resolving it or adding it to the header preview.
    /// </summary>
    public GbxRefTableResource CreateResource(int resourceIndex, int flags = 4, bool useFile = true)
    {
        if ((flags & 4) == 0)
        {
            throw new ArgumentException("A resource descriptor must have the resource flag.", nameof(flags));
        }

        return new(this, flags, useFile, resourceIndex);
    }

    internal CMwNod? ResolveNode(GbxRefTableFile file)
    {
        if (!UsesFileSystem(file))
        {
            if (!ExternalNodes.ContainsKey(file.FilePath) && ExternalNodesAsync.ContainsKey(file.FilePath))
            {
                throw new NotSupportedException("This reference has an asynchronous resolver. Use ResolveAsync to load it.");
            }

            return ExternalNodes.TryGetValue(file.FilePath, out var resolve) ? LoadedNode(resolve()) : null;
        }

        var path = FindFilePath(file);

        var ancestor = LoadContext?.FindAncestor(path);
        if (ancestor is not null)
        {
            return ancestor;
        }

        using var contextScope = LoadContext?.Enter();
        using var stream = OpenReference(path, useAsync: false);

        return stream is null ? null : LoadedNode(Gbx.Parse(stream, ReadSettings));
    }

    internal async Task<CMwNod?> ResolveNodeAsync(GbxRefTableFile file)
    {
        if (!UsesFileSystem(file))
        {
            if (ExternalNodesAsync.TryGetValue(file.FilePath, out var resolve))
            {
                return LoadedNode(await resolve(CancellationToken.None).ConfigureAwait(false));
            }

            return ExternalNodes.TryGetValue(file.FilePath, out var resolveSync) ? LoadedNode(resolveSync()) : null;
        }

        var path = FindFilePath(file);

        var ancestor = LoadContext?.FindAncestor(path);
        if (ancestor is not null)
        {
            return ancestor;
        }

        using var contextScope = LoadContext?.Enter();
        using var stream = OpenReference(path, useAsync: true);

        return stream is null ? null : LoadedNode(await Gbx.ParseAsync(stream, ReadSettings).ConfigureAwait(false));
    }

    private bool UsesFileSystem(GbxRefTableFile file)
        => FileSystemPath is not null || (UseOutputDirectory && IsAbsoluteFilePath(file.FilePath));

    private static bool IsAbsoluteFilePath(string path)
    {
#if NETSTANDARD2_0
        var root = Path.GetPathRoot(path);
        return !string.IsNullOrEmpty(root) && (Path.DirectorySeparatorChar != '\\' || root.Length > 2);
#else
        return Path.IsPathFullyQualified(path);
#endif
    }

    private static FileStream? OpenReference(string path, bool useAsync)
    {
        try
        {
            return new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read, 4096, useAsync);
        }
        catch (FileNotFoundException)
        {
            return null;
        }
        catch (DirectoryNotFoundException)
        {
            return null;
        }
    }

    /// <summary>
    /// Returns the resolved node and propagates this table's read settings to its reference table.
    /// Shares the external resolvers when the child has no file-system path so it can resolve nested dependencies.
    /// </summary>
    private CMwNod LoadedNode(Gbx gbx)
    {
        var node = gbx.Node ?? throw new NotSupportedException($"Cannot resolve Gbx class 0x{gbx.Header.ClassId:X8}.");

        if (gbx.RefTable is not null)
        {
            gbx.RefTable.readSettings = ReadSettings;

            if (gbx.RefTable.FileSystemPath is null)
            {
                gbx.RefTable.ExternalNodes = ExternalNodes;
                gbx.RefTable.ExternalNodesAsync = ExternalNodesAsync;
            }
        }

        return node;
    }

    private string FindFilePath(GbxRefTableFile file)
    {
        var path = GetFilePath(file);

        if (Path.DirectorySeparatorChar == '\\' || File.Exists(path))
        {
            return path;
        }

        var directory = Path.GetDirectoryName(path);

        if (string.IsNullOrEmpty(directory))
        {
            return path;
        }

        try
        {
            return Directory.EnumerateFiles(directory).FirstOrDefault(candidate =>
                string.Equals(Path.GetFileName(candidate), Path.GetFileName(path), StringComparison.OrdinalIgnoreCase)) ?? path;
        }
        catch (DirectoryNotFoundException)
        {
            return path;
        }
    }

    /// <summary>
    /// Directory of the Gbx file used to resolve external files. When no directory is set,
    /// resolution uses <see cref="ExternalNodes"/> and <see cref="ExternalNodesAsync"/>.
    /// Absolute paths assigned through <see cref="NodeRef.SetFile"/> can resolve from disk directly.
    /// </summary>
    public string? FileSystemPath { get; init; }

    private string GetFilePath(string filePath)
    {
        var ancestor = string.Concat(Enumerable.Repeat(".." + Path.DirectorySeparatorChar, AncestorLevel));

        return string.IsNullOrEmpty(FileSystemPath)
            ? Path.Combine(ancestor, filePath)
            : Path.Combine(FileSystemPath, ancestor, filePath);
    }

    /// <summary>
    /// Combines this table's location and ancestor level with a descriptor's file path.
    /// </summary>
    public string GetFilePath(GbxRefTableFile file) => GetFilePath((file ?? throw new ArgumentNullException(nameof(file))).FilePath);

    /// <summary>
    /// Combines this table's location and ancestor level with a header-preview file path.
    /// </summary>
    public string GetFilePath(UnlinkedGbxRefTableFile file) => GetFilePath((file ?? throw new ArgumentNullException(nameof(file))).FilePath);

    /// <summary>
    /// Gets the absolute path of a file descriptor relative to this table.
    /// </summary>
    public string GetFullFilePath(GbxRefTableFile file) => Path.GetFullPath(GetFilePath(file));

    /// <summary>
    /// Gets the absolute path of a header-preview file relative to this table.
    /// </summary>
    public string GetFullFilePath(UnlinkedGbxRefTableFile file) => Path.GetFullPath(GetFilePath(file));

    /// <summary>
    /// Copies a file or resource descriptor into this table. File paths are rebased without modifying the source.
    /// </summary>
    public GbxRefTableNode Import(GbxRefTableNode descriptor)
    {
        if (descriptor is null)
        {
            throw new ArgumentNullException(nameof(descriptor));
        }

        return descriptor switch
        {
            GbxRefTableFile file => Import(file),
            GbxRefTableResource resource => Import(resource),
            _ => throw new NotSupportedException("Unknown reference descriptor.")
        };
    }

    /// <summary>
    /// Copies a descriptor into this table, rebasing its path without modifying the source.
    /// </summary>
    public GbxRefTableFile Import(GbxRefTableFile file)
    {
        if (file is null)
        {
            throw new ArgumentNullException(nameof(file));
        }

        if (AncestorLevel < 0 || file.RefTable.AncestorLevel < 0)
        {
            throw new InvalidOperationException("Ancestor levels cannot be negative.");
        }

        if ((file.Flags & 4) != 0)
        {
            throw new InvalidOperationException("A file descriptor cannot have the resource flag.");
        }

        var path = file.FilePath;
        var source = file.RefTable;

        if (!ReferenceEquals(source, this))
        {
            if (FileSystemPath is not null
                && (source.FileSystemPath is not null || source.UseOutputDirectory || IsAbsoluteFilePath(path)))
            {
                var destination = Path.GetFullPath(GetFilePath("."));
                var target = source.UseOutputDirectory
                    ? Path.GetFullPath(Path.Combine(FileSystemPath, source.GetFilePath(file)))
                    : file.GetFullPath();
#if NETSTANDARD2_0
                var directoryUri = new Uri(destination.TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar);
                var relativeUri = directoryUri.MakeRelativeUri(new Uri(target));
                path = relativeUri.IsAbsoluteUri
                    ? target
                    : Uri.UnescapeDataString(relativeUri.ToString()).Replace('/', Path.DirectorySeparatorChar);
#else
                path = Path.GetRelativePath(destination, target);
#endif
            }
            else if (source.AncestorLevel != AncestorLevel || source.FileSystemPath is not null)
            {
                throw new InvalidOperationException("Importing this file requires a destination file-system path for rebasing.");
            }
        }

        return new(this, file.Flags, file.UseFile, path);
    }

    /// <summary>
    /// Copies a resource descriptor into this table without resolving it or modifying the source.
    /// </summary>
    public GbxRefTableResource Import(GbxRefTableResource resource)
    {
        if (resource is null)
        {
            throw new ArgumentNullException(nameof(resource));
        }

        if ((resource.Flags & 4) == 0)
        {
            throw new InvalidOperationException("A resource descriptor must have the resource flag.");
        }

        return new(this, resource.Flags, resource.UseFile, resource.ResourceIndex);
    }

    internal static GbxRefTable? Parse(GbxReader reader, GbxHeader header, string? fileSystemPath)
    {
        return new GbxRefTableReader(reader, header, fileSystemPath).Parse();
    }

    internal static GbxRefTable? ParseHeaderOnly(GbxReader reader, GbxHeader header, string? fileSystemPath)
    {
        return new GbxRefTableReader(reader, header, fileSystemPath).ParseHeaderOnly();
    }

    internal bool Write(GbxWriter writer, GbxHeader header, bool rawBody)
    {
        return new GbxRefTableWriter(this, header, writer).Write(rawBody);
    }

    public GbxRefTable DeepClone()
    {
        var refTable = new GbxRefTable
        {
            AncestorLevel = AncestorLevel,
            Files = Files.Select(x => new UnlinkedGbxRefTableFile(x.Flags, x.UseFile, x.NodeIndex, x.FilePath)).ToList(),
            Resources = Resources.Select(x => new UnlinkedGbxRefTableResource(x.Flags, x.UseFile, x.NodeIndex, x.ResourceIndex)).ToList(),
            FileSystemPath = FileSystemPath,
            UseOutputDirectory = UseOutputDirectory,
            ReadSettings = ReadSettings
        };

        foreach (var pair in ExternalNodes)
        {
            refTable.ExternalNodes.Add(pair.Key, pair.Value);
        }

        foreach (var pair in ExternalNodesAsync)
        {
            refTable.ExternalNodesAsync.Add(pair.Key, pair.Value);
        }

        return refTable;
    }

    object IDeepCloneable.DeepClone(DeepCloneContext context)
    {
        var clone = DeepClone();
        context.Register(this, clone);
        return clone;
    }
}
