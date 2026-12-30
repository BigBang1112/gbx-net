using GBX.NET.PAK;
using System.Globalization;

namespace GbxCLI;

/// <summary>
/// Decrypts private PAK files with known keys, looked up by filename and by the title ID in the public header.
/// </summary>
internal static class PakLoader
{
    private static readonly Lazy<Dictionary<string, string[]>> keys = new(Load);

    /// <summary>
    /// Gets the known keys for a PAK filename. Dated copies like <c>TMNext_2014-04-30.pak</c> use the key of the undated name.
    /// </summary>
    internal static IReadOnlyList<string> GetKeys(string path)
    {
        var name = Path.GetFileNameWithoutExtension(path);

        if (keys.Value.TryGetValue(name, out var candidates))
        {
            return candidates;
        }

        var separator = name.LastIndexOf('_');

        return separator > 0
            && DateOnly.TryParseExact(name.AsSpan(separator + 1), "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out _)
            && keys.Value.TryGetValue(name[..separator], out candidates) ? candidates : [];
    }

    /// <summary>
    /// Parses the PAK, decrypting it with the first known key that works. Without one, only the public header is available.
    /// </summary>
    /// <param name="path">Path or name of the PAK, used to look up its key.</param>
    /// <returns>The PAK, and whether a key decrypted it.</returns>
    internal static async Task<(Pak Pak, bool HasKey)> ParseAsync(Stream stream, string path, CancellationToken cancellationToken = default)
    {
        var pak = await Pak.ParseAsync(stream, cancellationToken: cancellationToken);

        if (!pak.IsHeaderPrivate && !pak.IsDataPrivate)
        {
            return (pak, false);
        }

        var candidates = GetKeys(path);

        // Title packs can be renamed, so also try the title ID stored in the public header.
        if (pak is Pak6 { TitleId: { } titleId } && keys.Value.TryGetValue(titleId, out var titleKeys))
        {
            candidates = [.. candidates, .. titleKeys.Except(candidates)];
        }

        foreach (var baseKey in candidates)
        {
            stream.Position = 0;

            try
            {
                var decrypted = await Pak.ParseAsync(stream, Pak.ComputeKey(Convert.FromHexString(baseKey)), KeyType.EncryptionKey, cancellationToken);

                // A wrong key decrypts the header into garbage, which either fails to parse
                // or lists files at offsets past the end of the archive. Unstored files have no offset.
                if (decrypted.Files.Values.All(file => file.Offset == uint.MaxValue || file.Offset <= stream.Length))
                {
                    return (decrypted, true);
                }
            }
            catch (Exception exception) when (exception is not OperationCanceledException)
            {
            }
        }

        return (pak, false);
    }

    /// <summary>
    /// Reads the embedded <c>Resources/BaseKeys*.txt</c> files. Different games can use the same PAK name with a different key.
    /// </summary>
    private static Dictionary<string, string[]> Load()
    {
        var assembly = typeof(PakLoader).Assembly;
        var result = new Dictionary<string, List<string>>(StringComparer.OrdinalIgnoreCase);

        foreach (var resourceName in assembly.GetManifestResourceNames().Where(name => name.StartsWith("GbxCLI.BaseKeys", StringComparison.Ordinal)).Order(StringComparer.Ordinal))
        {
            using var reader = new StreamReader(assembly.GetManifestResourceStream(resourceName)!);

            // Each line is a PAK name, a space and the key.
            while (reader.ReadLine() is { } line)
            {
                if (line.Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries) is not [var name, var key])
                {
                    continue;
                }

                if (!result.TryGetValue(name, out var candidates))
                {
                    result.Add(name, candidates = []);
                }

                if (!candidates.Contains(key, StringComparer.OrdinalIgnoreCase))
                {
                    candidates.Add(key);
                }
            }
        }

        return result.Count > 0
            ? result.ToDictionary(pair => pair.Key, pair => pair.Value.ToArray(), StringComparer.OrdinalIgnoreCase)
            : throw new InvalidOperationException("The embedded PAK keys are missing.");
    }
}
