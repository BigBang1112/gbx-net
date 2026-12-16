using GBX.NET.PAK;

var game = PakListGame.TM;
var keys = new Dictionary<string, List<byte[]?>>(StringComparer.OrdinalIgnoreCase);
var hashes = new Dictionary<string, string?>();
var pakDirectoryPaths = new List<string>();

var hashesFilePath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "hashes.txt");
var keysTxtPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "keys.txt");

if (File.Exists(keysTxtPath))
{
    AddKeys(keys, ParseKeysFromTxt(keysTxtPath));
}

var argsEnumerator = args.AsEnumerable().GetEnumerator();

while (argsEnumerator.MoveNext())
{
    var arg = argsEnumerator.Current;
    var argLower = arg.ToLowerInvariant();

    if (argLower == "-k" || argLower == "--keys")
    {
        if (!argsEnumerator.MoveNext())
        {
            throw new Exception("Missing keys file.");
        }

        var keysFilePath = argsEnumerator.Current;

        if (!File.Exists(keysFilePath))
        {
            throw new Exception("Keys file does not exist.");
        }

        AddKeys(keys, ParseKeysFromTxt(keysFilePath));

        continue;
    }

    if (argLower == "-h" || argLower == "--hashes")
    {
        if (!argsEnumerator.MoveNext())
        {
            throw new Exception("Missing hashes file.");
        }

        hashesFilePath = argsEnumerator.Current;

        if (File.Exists(hashesFilePath))
        {
            foreach (var (hash, fileName) in ParseHashesFromTxt(hashesFilePath))
            {
                hashes[hash] = fileName;
            }
        }

        continue;
    }

    if (argLower == "--vsk5")
    {
        game = PakListGame.Vsk5;
        continue;
    }

    if (Directory.Exists(arg))
    {
        pakDirectoryPaths.Add(arg);
        continue;
    }

    if (File.Exists(arg))
    {
        pakDirectoryPaths.Add(Path.GetDirectoryName(arg)!);
        continue;
    }
}

foreach (var pakDirectoryPath in pakDirectoryPaths)
{
    var pakListFilePath = Path.Combine(pakDirectoryPath, "packlist.dat");

    if (File.Exists(pakListFilePath))
    {
        AddKeys(keys, (await PakList.ParseAsync(pakListFilePath, game)).ToKeyInfoDictionary().Select(x => (x.Key, x.Value)));
    }

    Console.WriteLine("Bruteforcing possible file names from hashes...");

    var newHashes = await Pak.BruteforceFileHashesAsync(pakDirectoryPath, await FindKeysAsync(pakDirectoryPath, keys), keepUnresolvedHashes: true, additionalFileHashes: hashes.Keys);

    Console.WriteLine($"Resolved {hashes.Count(x => !string.IsNullOrEmpty(x.Value))}/{hashes.Count} hashes.");

    foreach (var (hash, name) in newHashes)
    {
        if (!hashes.TryGetValue(hash, out var existingName) || string.IsNullOrEmpty(existingName))
        {
            hashes[hash] = name;
        }
    }
}

using var writer = File.CreateText(hashesFilePath);
foreach (var (hash, name) in hashes.OrderBy(x => x.Value ?? "").ThenBy(x => x.Key))
{
    await writer.WriteLineAsync($"{hash:X16} {name}");
}

static void AddKeys(Dictionary<string, List<byte[]?>> keys, IEnumerable<(string, byte[]?)> keysToAdd)
{
    foreach (var (name, key) in keysToAdd)
    {
        if (!keys.TryGetValue(name, out var pakKeys))
        {
            keys[name] = pakKeys = [];
        }

        pakKeys.Add(key);
    }
}

// Different games can use the same Pak name with a different key (for example Resource in TM2020 and Vsk5).
static async Task<byte[]?> FindKeyAsync(string pakFilePath, List<byte[]?> pakKeys)
{
    var pakLength = new FileInfo(pakFilePath).Length;

    // The last added key is the most specific one, so it is tried first and used if no key works.
    for (var i = pakKeys.Count - 1; i >= 0 && pakKeys.Count > 1; i--)
    {
        try
        {
            await using var pak = await Pak.ParseAsync(pakFilePath, pakKeys[i]);

            // A wrong key usually fails to parse, but it could also list files past the end of the Pak.
            if (pak.Files.Count > 0 && pak.Files.Values.All(x => x.Offset == uint.MaxValue || x.Offset <= pakLength))
            {
                return pakKeys[i];
            }
        }
        catch
        {
            // wrong key
        }
    }

    return pakKeys[^1];
}

static async Task<Dictionary<string, byte[]?>> FindKeysAsync(string directoryPath, Dictionary<string, List<byte[]?>> keys)
{
    var foundKeys = new Dictionary<string, byte[]?>(StringComparer.OrdinalIgnoreCase);

    foreach (var pakFilePath in Directory.GetFiles(directoryPath, "*.pak").Concat(Directory.GetFiles(directoryPath, "*.Pack.Gbx")))
    {
        var pakId = Path.GetFileNameWithoutExtension(pakFilePath);

        if (keys.TryGetValue(pakId, out var pakKeys))
        {
            foundKeys[pakId] = await FindKeyAsync(pakFilePath, pakKeys);
        }
    }

    return foundKeys;
}

static IEnumerable<(string, byte[]?)> ParseKeysFromTxt(string keysFileName)
{
    foreach (var line in File.ReadLines(keysFileName))
    {
        var parts = line.Split(' ', StringSplitOptions.RemoveEmptyEntries);

        if (parts.Length < 2)
            continue;

        var pak = parts[0];
        var key = parts[1] != "null" ? Convert.FromHexString(parts[1]) : null;

        yield return (pak, key);
    }
}

static IEnumerable<(string, string?)> ParseHashesFromTxt(string hashesFileName)
{
    foreach (var line in File.ReadLines(hashesFileName))
    {
        var firstSpace = line.IndexOf(' ');

        if (firstSpace == -1)
        {
            continue;
        }

        var hash = line[..firstSpace];
        var path = line[(firstSpace + 1)..];

        yield return (hash, string.IsNullOrEmpty(path) ? null : path);
    }
}