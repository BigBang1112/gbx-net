using GBX.NET;
using GBX.NET.Components;
using GBX.NET.Crypto;
using GBX.NET.Engines.Game;
using System.IO.Compression;
using System.Text;

namespace GbxCLI.Tests;

public class PackHashesCommandTests
{
    [Test]
    public async Task Hashes_New_ExcludesBothNamedAndUnnamedCatalogueEntries()
    {
        using var directory = new TempDirectory();
        const string known = "8231EE0F58447160A78A3CB42EDF8E8461";
        var unnamed = GetUnnamedCatalogueHash();
        var newHash = MD5.Compute136("HashCommand-New-Test.Gbx");
        var path = directory.Write("archive.pak", Fixtures.CreatePak(false,
            (known, [1]), (unnamed, [2]), ("One/" + newHash, [3]), ("Two/" + newHash.ToLowerInvariant(), [4])));

        var all = await CliRun.RunAsync("pack", "hashes", path);
        var filtered = await CliRun.RunAsync("pack", "hashes", path, "--new");

        await Assert.That(all.ExitCode).IsEqualTo(0);
        await Assert.That(Lines(all.Output)).IsEquivalentTo([known + @" RoadTech\ToRoadVistaX2_Ground.Prefab.Gbx", unnamed, newHash]);
        await Assert.That(filtered.ExitCode).IsEqualTo(0);
        await Assert.That(Lines(filtered.Output)).IsEquivalentTo([newHash]);
    }

    [Test]
    public async Task Hashes_Resolve_FindsAReferenceInADifferentPak()
    {
        using var directory = new TempDirectory();
        const string name = "Sub/HashCommand-Reference-Test.Challenge.Gbx";
        var hash = MD5.Compute136(name.Replace('/', '\\'));
        directory.Write("A.pak", Fixtures.CreatePak(false, ("Group.Gbx", CreateGroup(name))));
        directory.Write("Z.Pack.Gbx", Fixtures.CreatePak(false, (hash, [1])));

        var result = await CliRun.RunAsync("pack", "hashes", directory.Path, "--new", "--resolve");

        await Assert.That(result.ExitCode).IsEqualTo(0);
        await Assert.That(Lines(result.Output)).IsEquivalentTo([hash + " " + name.Replace('/', '\\')]);
    }

    [Test]
    public async Task Hashes_Candidates_VerifiesNamesAndListCanFindAForwardSlashHash()
    {
        using var directory = new TempDirectory();
        const string name = "Sub/HashCommand-Candidate-Test.Gbx";
        var hash = MD5.Compute136(name);
        var path = directory.Write("archive.pak", Fixtures.CreatePak(false, ("Media/" + hash, [1])));
        var list = directory.Write("candidates.txt", Encoding.UTF8.GetBytes("Wrong.Gbx\nRoot\\" + name));

        var hashes = await CliRun.RunAsync("pack", "hashes", path, "--candidates", list);
        var entries = await CliRun.RunAsync("pack", "list", path + "/Media/" + name);

        await Assert.That(hashes.ExitCode).IsEqualTo(0);
        await Assert.That(Lines(hashes.Output)).IsEquivalentTo([$"{hash} {name}"]);
        await Assert.That(entries.ExitCode).IsEqualTo(0);
        await Assert.That(Lines(entries.Output)).IsEquivalentTo([Path.Combine("Media", hash)]);
    }

    [Test]
    public async Task Hashes_FolderWithUnreadableIndex_WritesPartialResultsAndFails()
    {
        using var directory = new TempDirectory();
        var hash = MD5.Compute136("HashCommand-Partial-Test.Gbx");
        directory.Write("Good.pak", Fixtures.CreatePak(false, (hash, [1])));
        directory.Write("Unknown.pak", Fixtures.CreatePakData(privateHeader: true));

        var result = await CliRun.RunAsync("pack", "hashes", directory.Path);

        await Assert.That(result.ExitCode).IsEqualTo(1);
        await Assert.That(result.Error).Contains("Unknown.pak");
        await Assert.That(result.Error).Contains("requires a matching key");
        await Assert.That(Lines(result.Output)).IsEquivalentTo([hash]);
    }

    /// <summary>
    /// Finds a recorded hash without a name. The catalogue gains names over time, so no specific hash can be relied on.
    /// </summary>
    private static string GetUnnamedCatalogueHash()
    {
        using var stream = typeof(PakFileHashes).Assembly.GetManifestResourceStream("GbxCLI.FileHashes.txt.gz")!;
        using var decompressed = new GZipStream(stream, CompressionMode.Decompress);
        using var reader = new StreamReader(decompressed);

        while (reader.ReadLine() is { } line)
        {
            var hash = line.TrimEnd();

            if (PakFileHashes.GetName(hash) is "")
            {
                return hash.ToUpperInvariant();
            }
        }

        throw new InvalidOperationException("The catalogue has no unnamed hashes.");
    }

    private static byte[] CreateGroup(string name)
    {
        var maps = new NodeRefList<CGameCtnChallenge>();
        maps.Add(new NodeRef<CGameCtnChallenge> { Descriptor = new GbxRefTableFile(new GbxRefTable(), 0, true, name) });
        var node = new CGameCtnChallengeGroup { MapFiles = maps };
        node.CreateChunk<CGameCtnChallengeGroup.Chunk0308F000>();

        using var stream = new MemoryStream();
        new Gbx<CGameCtnChallengeGroup>(node) { BodyCompression = GbxCompression.Uncompressed }.Save(stream);
        return stream.ToArray();
    }

    private static string[] Lines(string output) => output.Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries);
}
