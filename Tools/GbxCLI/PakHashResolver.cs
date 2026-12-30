using GBX.NET;
using GBX.NET.Exceptions;
using GBX.NET.PAK;
using MD5 = GBX.NET.Crypto.MD5;

namespace GbxCLI;

internal sealed class PakHashResolver(Dictionary<string, string> hashes)
{
    private readonly HashSet<string> unresolved = hashes.Where(pair => pair.Value.Length == 0)
        .Select(pair => pair.Key)
        .ToHashSet(StringComparer.OrdinalIgnoreCase);
    private readonly HashSet<string> checkedNames = new(StringComparer.Ordinal);

    public bool HasUnresolved => unresolved.Count > 0;

    /// <summary>
    /// Checks the path and its suffixes with both separator styles. Only names whose hash is in the index are accepted.
    /// </summary>
    public void CheckPath(string path)
    {
        // Compute136 uses stack space proportional to the input length.
        if (!HasUnresolved || path.Length is 0 or > 4096 || path.Any(char.IsControl))
        {
            return;
        }

        CheckName(path);
        foreach (var suffix in PathPattern.Suffixes(path))
        {
            CheckName(suffix.Replace('/', '\\'));
            CheckName(suffix);
        }
    }

    private void CheckName(string name)
    {
        if (name.Length == 0 || !checkedNames.Add(name))
        {
            return;
        }

        var hash = MD5.Compute136(name);
        if (unresolved.Remove(hash))
        {
            hashes[hash] = name;
        }
    }

    public async Task ReadReferencesAsync(Pak pak, bool hasKey, CancellationToken cancellationToken)
    {
        if (!HasUnresolved)
        {
            return;
        }

        var settings = new GbxReadSettings { SkipUserData = true };
        foreach (var (storedPath, file) in pak.Files.OrderBy(pair => pair.Value.Offset).ThenBy(pair => pair.Key, StringComparer.Ordinal))
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (!HasUnresolved)
            {
                break;
            }

            if (!PakFileHashes.IsHash(storedPath))
            {
                CheckPath(storedPath);
            }

            if (file.Offset == uint.MaxValue || (file.IsEncrypted && pak.IsDataPrivate && !hasKey))
            {
                continue;
            }

            try
            {
                if (!await pak.CheckFileIsGbxAsync(file, cancellationToken))
                {
                    continue;
                }

                var table = pak.OpenGbxFileHeader(file, settings).RefTable;
                if (table is null)
                {
                    continue;
                }

                var path = PathPattern.Normalize(storedPath);
                var folderEnd = path.LastIndexOf('/');
                foreach (var reference in table.Files)
                {
                    CheckPath(reference.FilePath);
                    if (folderEnd >= 0)
                    {
                        CheckPath(path[..(folderEnd + 1)] + reference.FilePath);
                    }
                }
            }
            catch (Exception exception) when (exception is IOException or InvalidDataException or NotSupportedException
                or NotAGbxException or LengthLimitException or LZ4Exception)
            {
                // A reference scan is best effort. An unreadable entry does not invalidate the PAK index.
            }
        }
    }
}
