using GBX.NET;
using GBX.NET.PAK;
using System.IO.Compression;

namespace GbxCLI.Commands;

internal static class PackExtractCommand
{
    private static readonly char[] invalidFileNameChars = Path.GetInvalidFileNameChars();

    private static StringComparer PathComparer => OperatingSystem.IsLinux() ? StringComparer.Ordinal : StringComparer.OrdinalIgnoreCase;

    public static async Task RunAsync(IEnumerator<string> args, CliContext context)
    {
        string? inputPath = null;
        string? outputPath = null;
        var existing = ExistingFiles.Fail;

        while (args.MoveNext())
        {
            switch (args.Current)
            {
                case "-h" or "--help":
                    await CliHelp.WriteCommandAsync(context.Console, "pack");
                    return;
                case "-o" or "--output":
                    outputPath = outputPath is null ? args.NextValue("--output") : throw new ArgumentException("Output can only be specified once.");
                    break;
                case "--overwrite":
                    existing = existing is ExistingFiles.Skip ? throw ConflictingExistingOptions() : ExistingFiles.Overwrite;
                    break;
                case "--skip-existing":
                    existing = existing is ExistingFiles.Overwrite ? throw ConflictingExistingOptions() : ExistingFiles.Skip;
                    break;
                case var arg when inputPath is null:
                    inputPath = arg;
                    break;
                case var arg:
                    throw ArgumentExtensions.Unexpected("pack extract", arg);
            }
        }

        if (string.IsNullOrWhiteSpace(inputPath))
        {
            throw ArgumentExtensions.MissingInput("pack extract");
        }

        var isZip = IsZipPath(outputPath);

        if (isZip && existing is ExistingFiles.Skip)
        {
            throw new ArgumentException("--skip-existing cannot be used with a ZIP output.");
        }

        await using var file = await FileObject.OpenArchiveAsync(inputPath, context.CancellationToken);

        var fullOutputPath = Path.GetFullPath(outputPath ?? GetDefaultDirectoryName(file));
        var unstored = 0;

        IReadOnlyList<ExtractEntry> entries;

        switch (file.Value)
        {
            case ZipArchive zip:
                entries = [.. zip.Select(file.EntryPattern).Select(entry => new ExtractEntry(entry.FullName, (destination, cancellationToken) => CopyZipEntryAsync(entry, destination, cancellationToken)))];
                break;
            case Pak pak:
                var pakEntries = pak.Select(file.EntryPattern).ToArray();
                unstored = pakEntries.Count(entry => entry.IsUnstored);
                entries = [.. pakEntries.Where(entry => !entry.IsUnstored).Select(entry => new ExtractEntry(entry.Path, (destination, cancellationToken) => CopyPakEntryAsync(pak, entry, destination, cancellationToken)))];
                break;
            default:
                throw new InvalidOperationException("Unexpected archive type.");
        }

        if (file.EntryPattern is not null && entries.Count + unstored == 0)
        {
            throw new FileNotFoundException($"No files matching '{file.EntryPattern}' were found in '{file.Name}'.");
        }

        var (extracted, failed, skipped) = isZip
            ? await ExtractToZipAsync(fullOutputPath, entries, existing, context)
            : await ExtractToDirectoryAsync(fullOutputPath, entries, existing, context);

        await context.Console.WriteLineAsync(CliConsole.Escape(GetSummary(fullOutputPath, extracted, failed, skipped, unstored)));

        if (failed > 0)
        {
            throw new IOException($"{failed} entries could not be extracted.");
        }
    }

    /// <summary>
    /// Whether the output is a ZIP file. A path that ends with a separator is always a folder.
    /// </summary>
    private static bool IsZipPath(string? outputPath) => ".zip".Equals(Path.GetExtension(outputPath), StringComparison.OrdinalIgnoreCase);

    private static async Task<ExtractCounts> ExtractToDirectoryAsync(string directoryPath, IReadOnlyList<ExtractEntry> entries, ExistingFiles existing, CliContext context)
    {
        if (File.Exists(directoryPath))
        {
            throw new IOException($"Cannot extract to '{directoryPath}', because it is a file. Choose a folder with -o.");
        }

        // Every destination is checked before anything is written, so a rejected extraction leaves no files behind.
        var destinations = GetDestinations(directoryPath, entries, existing);

        Directory.CreateDirectory(directoryPath);

        var extracted = 0;
        var failed = 0;
        var skipped = 0;

        for (var i = 0; i < entries.Count; i++)
        {
            context.CancellationToken.ThrowIfCancellationRequested();

            var (destinationPath, exists) = destinations[i];

            if (exists && existing is ExistingFiles.Skip)
            {
                skipped++;
                continue;
            }

            // An entry that cannot be read is reported, and the others are still extracted.
            // The temporary file leaves no partial file behind, and keeps the file that --overwrite would replace.
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(destinationPath)!);
                await OutputFile.WriteAsync(destinationPath, entries[i].CopyAsync, backup: false, context.CancellationToken);
            }
            catch (Exception exception) when (exception is not OperationCanceledException)
            {
                failed++;
                await WriteFailureAsync(entries[i], exception, context);
                continue;
            }

            extracted++;
            await WriteExtractedAsync(destinationPath, context);
        }

        return new(extracted, failed, skipped);
    }

    private static async Task<ExtractCounts> ExtractToZipAsync(string zipPath, IReadOnlyList<ExtractEntry> entries, ExistingFiles existing, CliContext context)
    {
        if (Directory.Exists(zipPath))
        {
            throw new IOException($"'{zipPath}' already exists as a folder.");
        }

        if (File.Exists(zipPath) && existing is ExistingFiles.Fail)
        {
            throw new IOException($"'{zipPath}' already exists. Use --overwrite.");
        }

        // The ZIP has to be extractable too, so its entries follow the same rules as files in a folder.
        GetDestinations(zipPath, entries, existing);

        Directory.CreateDirectory(Path.GetDirectoryName(zipPath)!);

        var extracted = 0;
        var failed = 0;

        await OutputFile.WriteAsync(zipPath, async (destination, cancellationToken) =>
        {
            await using var zip = await ZipArchive.CreateAsync(destination, ZipArchiveMode.Create, leaveOpen: true, entryNameEncoding: null, cancellationToken);
            using var buffer = new MemoryStream();

            foreach (var entry in entries)
            {
                cancellationToken.ThrowIfCancellationRequested();
                buffer.SetLength(0);

                // A ZIP entry cannot be removed while the ZIP is being created, so the whole entry is read before it is added.
                try
                {
                    await entry.CopyAsync(buffer, cancellationToken);
                }
                catch (Exception exception) when (exception is not OperationCanceledException)
                {
                    failed++;
                    await WriteFailureAsync(entry, exception, context);
                    continue;
                }

                var name = PathPattern.Normalize(entry.Path);

                await using (var stream = await zip.CreateEntry(name).OpenAsync(cancellationToken))
                {
                    buffer.Position = 0;
                    await buffer.CopyToAsync(stream, cancellationToken);
                }

                extracted++;
                await WriteExtractedAsync(name, context);
            }
        }, backup: false, context.CancellationToken);

        return new(extracted, failed, Skipped: 0);
    }

    private static Task WriteExtractedAsync(string path, CliContext context)
        => context.Console.WriteLineAsync($"{CliConsole.Written}Written:{CliConsole.Reset} {CliConsole.Escape(path)}");

    private static Task WriteFailureAsync(ExtractEntry entry, Exception exception, CliContext context)
        => context.Console.WriteLineAsync(CliConsole.Escape($"{PathPattern.ToDisplay(entry.Path)}: {exception.GetType().Name}: {exception.Message.ReplaceLineEndings(" ")}"));

    private static ArgumentException ConflictingExistingOptions() => new("--overwrite and --skip-existing cannot be used together.");

    private static string GetSummary(string outputPath, int extracted, int failed, int skipped, int unstored)
    {
        var summary = $"Extracted {extracted} files to {outputPath}";

        if (failed > 0)
        {
            summary += $"; {failed} failed";
        }

        if (skipped > 0)
        {
            summary += $"; {skipped} existing files skipped";
        }

        if (unstored > 0)
        {
            summary += $"; {unstored} entries without stored data skipped";
        }

        return summary + ".";
    }

    /// <summary>
    /// A folder in the working directory, named after the title ID of a title pack. Other archives, such as ZIP files
    /// and PAK files before version 12, use their name without the whole extension, so <c>Model.Pack.Gbx</c> becomes <c>Model</c>.
    /// </summary>
    private static string GetDefaultDirectoryName(FileObject file)
    {
        if (file.Value is Pak6 { TitleId: { } titleId } && !string.IsNullOrWhiteSpace(titleId)
            && titleId.IndexOfAny(invalidFileNameChars) < 0 && titleId is not ("." or ".."))
        {
            return titleId;
        }

        // A leading dot is part of the name, not an extension.
        var extension = file.Name.IndexOf('.', 1);
        return extension > 0 ? file.Name[..extension] : file.Name;
    }

    /// <summary>
    /// Resolves the destination of every entry under <paramref name="directoryPath"/>, and whether a file already exists there.
    /// </summary>
    /// <exception cref="InvalidDataException">An entry path is unsafe, or two entries would be written to the same file.</exception>
    /// <exception cref="IOException">A destination is a folder, or it already exists and <paramref name="existing"/> doesn't allow it.</exception>
    private static (string Path, bool Exists)[] GetDestinations(string directoryPath, IReadOnlyList<ExtractEntry> entries, ExistingFiles existing)
    {
        var root = OutputFile.GetRoot(directoryPath);
        var destinations = new (string Path, bool Exists)[entries.Count];
        var files = new Dictionary<string, string>(PathComparer);
        var folders = new HashSet<string>(PathComparer);

        for (var i = 0; i < entries.Count; i++)
        {
            var entryPath = entries[i].Path;
            var destination = OutputFile.GetDestination(root, entryPath);

            if (!files.TryAdd(destination, entryPath))
            {
                throw new InvalidDataException($"Entries '{files[destination]}' and '{entryPath}' would both be extracted to '{destination}'.");
            }

            if (Directory.Exists(destination))
            {
                throw new IOException($"'{destination}' already exists as a folder.");
            }

            var exists = File.Exists(destination);

            if (exists && existing is ExistingFiles.Fail)
            {
                throw new IOException($"'{destination}' already exists. Use --overwrite or --skip-existing.");
            }

            for (var folder = Path.GetDirectoryName(destination); folder is not null && folder.Length >= root.Length && folders.Add(folder); folder = Path.GetDirectoryName(folder))
            {
                if (File.Exists(folder))
                {
                    throw new IOException($"'{folder}' already exists as a file.");
                }
            }

            destinations[i] = (destination, exists);
        }

        if (files.Keys.FirstOrDefault(folders.Contains) is { } conflict)
        {
            throw new InvalidDataException($"Entry '{files[conflict]}' would be extracted to '{conflict}', which other entries need as a folder.");
        }

        return destinations;
    }

    private static async Task CopyZipEntryAsync(ZipArchiveEntry entry, Stream destination, CancellationToken cancellationToken)
    {
        await using var source = entry.Open();
        await source.CopyToAsync(destination, cancellationToken);
    }

    /// <summary>
    /// A Gbx is saved again through GBX.NET, because the stored data can depend on how the game reads it. Anything else,
    /// and a Gbx that cannot be fully parsed, is written as stored, without the padding after it.
    /// </summary>
    /// <remarks>
    /// The Gbx check reads only the signature. Reading a whole Gbx raw fails when it uses dummy writes,
    /// because they change the cipher state only while the Gbx is parsed.
    /// </remarks>
    private static async Task CopyPakEntryAsync(Pak pak, PakEntry entry, Stream destination, CancellationToken cancellationToken)
    {
        if (await pak.CheckFileIsGbxAsync(entry.File, cancellationToken) && await TrySaveGbxAsync(pak, entry, cancellationToken) is { } saved)
        {
            await destination.WriteAsync(saved, cancellationToken);
            return;
        }

        var data = new byte[entry.File.UncompressedSize];

        await using (var source = await pak.OpenFileAsync(entry.File, cancellationToken))
        {
            await source.ReadExactlyAsync(data, cancellationToken);
        }

        await destination.WriteAsync(data, cancellationToken);
    }

    /// <returns>The saved Gbx, or null if it could not be fully parsed.</returns>
    private static async Task<byte[]?> TrySaveGbxAsync(Pak pak, PakEntry entry, CancellationToken cancellationToken)
    {
        try
        {
            var gbx = await pak.OpenGbxFileAsync(entry.File, cancellationToken: cancellationToken);

            if (gbx.Node is null || gbx.Body.Exception is not null)
            {
                return null;
            }

            using var memory = new MemoryStream();
            gbx.Save(memory);
            return memory.ToArray();
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            return null;
        }
    }

    private sealed record ExtractEntry(string Path, Func<Stream, CancellationToken, Task> CopyAsync);

    private readonly record struct ExtractCounts(int Extracted, int Failed, int Skipped);

    /// <summary>
    /// What happens to an entry whose destination file already exists.
    /// </summary>
    private enum ExistingFiles
    {
        Fail,
        Overwrite,
        Skip
    }
}
