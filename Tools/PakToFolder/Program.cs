using GBX.NET.Components;
using GBX.NET.Exceptions;
using GBX.NET.PAK;

var game = PakListGame.TM;
var pakFilePaths = new List<string>();
var keys = new Dictionary<string, List<byte[]?>>(StringComparer.OrdinalIgnoreCase);
var hashes = new Dictionary<string, string?>();
var fileNameEnd = default(string);
var referencedFiles = false;

var keysTxtPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "keys.txt");

if (File.Exists(keysTxtPath))
{
    AddKeys(keys, ParseKeysFromTxt(keysTxtPath));
}

var hashesTxtPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "hashes.txt");

if (File.Exists(hashesTxtPath))
{
    foreach (var (hash, fileName) in ParseHashesFromTxt(hashesTxtPath))
    {
        hashes[hash] = fileName;
    }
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

        var hashesFilePath = argsEnumerator.Current;

        if (!File.Exists(hashesFilePath))
        {
            throw new Exception("Hashes file does not exist.");
        }

        foreach (var (hash, fileName) in ParseHashesFromTxt(hashesFilePath))
        {
            hashes[hash] = fileName;
        }

        continue;
    }

    if (argLower == "-f")
    {
        if (!argsEnumerator.MoveNext())
        {
            throw new Exception("Missing file name.");
        }

        fileNameEnd = argsEnumerator.Current;
        continue;
    }

    if (argLower == "-r")
    {
        referencedFiles = true;
        continue;
    }

    if (argLower == "--vsk5")
    {
        game = PakListGame.Vsk5;
        continue;
    }

    if (Directory.Exists(arg))
    {
        pakFilePaths.AddRange(Directory.GetFiles(arg, "*.pak", SearchOption.AllDirectories));
        pakFilePaths.AddRange(Directory.GetFiles(arg, "*.Pack.Gbx", SearchOption.AllDirectories));
        continue;
    }

    if (File.Exists(arg))
    {
        pakFilePaths.Add(arg);
        continue;
    }
}

var checkedDirectories = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

foreach (var pakFilePath in pakFilePaths)
{
    var directoryPath = Path.GetDirectoryName(pakFilePath)!;

    if (checkedDirectories.Add(directoryPath))
    {
        var keysFilePath = Path.Combine(directoryPath, "keys.txt");
        var pakListFilePath = Path.Combine(directoryPath, "packlist.dat");

        if (File.Exists(keysFilePath))
        {
            AddKeys(keys, ParseKeysFromTxt(keysFilePath));
        }

        if (File.Exists(pakListFilePath))
        {
            AddKeys(keys, (await PakList.ParseAsync(pakListFilePath, game)).ToKeyInfoDictionary().Select(x => (x.Key, x.Value)));

            Console.WriteLine("Bruteforcing possible file names from hashes...");

            foreach (var (hash, fileName) in await Pak.BruteforceFileHashesAsync(directoryPath, await FindKeysAsync(directoryPath, keys), keepUnresolvedHashes: false))
            {
                hashes[hash] = fileName;
            }

            Console.WriteLine("Bruteforcing completed.");
        }
    }

    var pakId = Path.GetFileNameWithoutExtension(pakFilePath);
    var extractFolderPath = pakId;

    await using var pak = keys.TryGetValue(pakId, out var pakKeys)
        ? await Pak.ParseAsync(pakFilePath, await FindKeyAsync(pakFilePath, pakKeys))
        : await Pak.ParseAsync(pakFilePath);

    Console.WriteLine($"Pak: {pakFilePath}");

    foreach (var file in pak.Files.Values)
    {
        var fileName = hashes.GetValueOrDefault(file.Name)?.Replace('\\', Path.DirectorySeparatorChar) ?? file.Name;
        var fullPath = Path.Combine(extractFolderPath, file.FolderPath, fileName);

        if (fileNameEnd is not null && !fullPath.EndsWith(fileNameEnd, StringComparison.OrdinalIgnoreCase))
        {
            continue;
        }

        Console.WriteLine(fullPath);

        Directory.CreateDirectory(Path.GetDirectoryName(fullPath)!);

        await using var stream = File.Create(fullPath);

        try
        {
            var gbx = await pak.OpenGbxFileAsync(file);

            if (referencedFiles && gbx.RefTable is not null)
            {
                foreach (var refTableFile in gbx.RefTable.Files)
                {
                    var refFilePath = Path.Combine(Path.GetDirectoryName(fullPath)!, gbx.RefTable.GetFilePath(refTableFile) + ".ref.txt");

                    Directory.CreateDirectory(Path.GetDirectoryName(refFilePath)!);
                    var referencedFileHashSet = File.Exists(refFilePath) ? File.ReadLines(refFilePath).ToHashSet() : new();
                    referencedFileHashSet.Add(Path.Combine(file.FolderPath, fileName));

                    File.WriteAllLines(refFilePath, referencedFileHashSet.Order());
                }
            }

            if (gbx.Header is GbxHeaderUnknown unknownHeader)
            {
                CopyFileToStream(pak, file, stream);
            }
            else
            {
                gbx.Save(stream);
            }
        }
        catch (NotAGbxException)
        {
            CopyFileToStream(pak, file, stream);
        }
        catch
        {
            try
            {
                CopyFileToStream(pak, file, stream);
            }
            catch (Exception ex)
            {
                Console.WriteLine(ex);
            }
        }
    }
}

static void CopyFileToStream(Pak pak, PakFile file, Stream stream)
{
    var pakItemFileStream = pak.OpenFile(file, out _);
    var data = new byte[file.UncompressedSize];
    var count = pakItemFileStream.Read(data);
    stream.Write(data, 0, count);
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
        var secondKey = parts.Length > 2 && parts[2] != "null" ? Convert.FromHexString(parts[2]) : null;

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