using GBX.NET.Exceptions;
using GBX.NET.PAK;

namespace GbxCLI.Commands;

internal static class PackHashesCommand
{
    public static async Task RunAsync(IEnumerator<string> args, CliContext context)
    {
        string? inputPath = null;
        var candidateFiles = new List<string>();
        var onlyNew = false;
        var resolve = false;

        while (args.MoveNext())
        {
            switch (args.Current)
            {
                case "-h" or "--help":
                    await CliHelp.WriteCommandAsync(context.Console, "pack hashes");
                    return;
                case "--new":
                    onlyNew = true;
                    break;
                case "--resolve":
                    resolve = true;
                    break;
                case "--candidates":
                    candidateFiles.Add(args.NextValue("--candidates"));
                    break;
                case var arg when inputPath is null && !arg.StartsWith('-'):
                    inputPath = arg;
                    break;
                case var arg:
                    throw ArgumentExtensions.Unexpected("pack hashes", arg);
            }
        }

        if (string.IsNullOrWhiteSpace(inputPath))
        {
            throw ArgumentExtensions.MissingInput("pack hashes");
        }

        var paths = Directory.Exists(inputPath)
            ? Directory.EnumerateFiles(inputPath).Where(IsPakName).Order(StringComparer.Ordinal).ToArray()
            : [inputPath];

        if (paths.Length == 0)
        {
            throw new FileNotFoundException($"No PAK files were found in '{inputPath}'.");
        }

        var hashes = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        var archiveErrors = new Dictionary<string, string>(StringComparer.Ordinal);
        var cancellationToken = context.CancellationToken;

        async Task ReadArchivesAsync(Func<Pak, bool, Task> readAsync)
        {
            foreach (var path in paths)
            {
                cancellationToken.ThrowIfCancellationRequested();
                if (archiveErrors.ContainsKey(path))
                {
                    continue;
                }

                try
                {
                    await using var archive = await FileObject.OpenArchiveAsync(path, cancellationToken);
                    if (archive.Value is not Pak pak || archive.EntryPattern is not null)
                    {
                        throw new InvalidDataException("Expected a whole PAK archive, without an entry or pattern.");
                    }

                    await readAsync(pak, archive.HasKey);
                }
                catch (Exception exception) when (exception is IOException or InvalidDataException or NotSupportedException
                    or UnauthorizedAccessException or LengthLimitException or LZ4Exception)
                {
                    archiveErrors.Add(path, exception.Message);
                }
            }
        }

        await ReadArchivesAsync((pak, _) =>
        {
            foreach (var storedPath in pak.Files.Keys)
            {
                cancellationToken.ThrowIfCancellationRequested();
                var path = PathPattern.Normalize(storedPath);
                var name = path[(path.LastIndexOf('/') + 1)..];
                if (!PakFileHashes.IsHashName(name))
                {
                    continue;
                }

                var knownName = PakFileHashes.GetName(name);
                if (!onlyNew || knownName is null)
                {
                    hashes.TryAdd(name.ToUpperInvariant(), knownName ?? string.Empty);
                }
            }

            return Task.CompletedTask;
        });

        if (resolve || candidateFiles.Count > 0)
        {
            var resolver = new PakHashResolver(hashes);
            foreach (var candidateFile in candidateFiles)
            {
                await foreach (var name in File.ReadLinesAsync(candidateFile, cancellationToken))
                {
                    resolver.CheckPath(name);
                }
            }

            // Index all archives first. A reference in one PAK can name an entry in another.
            if (resolve && resolver.HasUnresolved)
            {
                await ReadArchivesAsync((pak, hasKey) => resolver.ReadReferencesAsync(pak, hasKey, cancellationToken));
            }
        }

        foreach (var (hash, name) in hashes.OrderBy(pair => pair.Key, StringComparer.Ordinal))
        {
            cancellationToken.ThrowIfCancellationRequested();
            await context.Output.WriteLineAsync(name.Length == 0 ? hash : $"{hash} {name}");
        }

        if (archiveErrors.Count > 0)
        {
            throw new InvalidDataException(string.Join(Environment.NewLine, archiveErrors.Select(pair => $"{pair.Key}: {pair.Value}")));
        }
    }

    private static bool IsPakName(string path) => path.EndsWith(".pak", StringComparison.OrdinalIgnoreCase)
        || path.EndsWith(".Pack.Gbx", StringComparison.OrdinalIgnoreCase);
}
