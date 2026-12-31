using GBX.NET.Engines.Game;
using GBX.NET.Serialization.Chunking;

namespace GBX.NET.Tests.Integration;

[Category("Integration")]
public class CGameCtnMediaClipReplayFixtureTests
{
    [Test]
    [Arguments("TMF 001", "TMF 001.Challenge", 2, 2)]
    [Arguments("TMF 001", "TMU 001.Challenge", 2, 2)]
    [Arguments("MP4 001", "MP4 001.Map", 3, 0)]
    [Arguments("TM2020 001", "TM2020 001.Map", 3, 0)]
    public async Task ClipAndMapSurviveSavingToReplay(string clipName, string mapName, int packDescVersion, int ghostCount)
    {
        // Arrange
        var clip = ParseClip(clipName);
        var map = ParseMap(mapName);
        using var output = new MemoryStream();

        // Act
        clip.Node.SaveToReplay(output, map);
        output.Position = 0;
        var replay = Gbx.Parse<CGameCtnReplayRecord>(output);

        // Assert
        await Assert.That(replay.Node.Ghosts?.Count ?? 0).IsEqualTo(ghostCount);
        await Assert.That(replay.Node.Chunks.OfType<IHeaderChunk>()).IsEmpty();
        await Assert.That(replay.Node.Challenge!.MapUid).IsEqualTo(map.Node.MapUid);
        await Assert.That(replay.Node.Challenge.GetBlocks().Count()).IsEqualTo(map.Node.GetBlocks().Count());
        await Assert.That(SaveClip(replay.Node.Clip!, packDescVersion)).IsEquivalentTo(SaveClip(clip.Node, packDescVersion), CollectionOrdering.Matching);

        if (replay.PackDescVersion.HasValue)
        {
            await Assert.That((int)replay.PackDescVersion.Value).IsEqualTo(packDescVersion);
        }
    }

    [Test]
    public async Task ThumbnailIsRemovedOnlyFromTheEmbeddedMap()
    {
        // Arrange
        var clip = ParseClip("TMF 001");
        var map = ParseMap("TMF 001.Challenge");
        map.Node.Thumbnail = [1, 2, 3];
        map.Node.Chunks.TryCreate<CGameCtnChallenge.HeaderChunk03043007>(out _);
        var chunkIds = map.Node.Chunks.Select(chunk => chunk.Id).ToArray();
        using var output = new MemoryStream();

        // Act
        clip.Node.SaveToReplay(output, map.Node);
        output.Position = 0;
        var embeddedMap = Gbx.ParseNode<CGameCtnReplayRecord>(output).Challenge!;

        // Assert
        await Assert.That(embeddedMap.Thumbnail).IsNull();
        await Assert.That(embeddedMap.ContainsChunk<CGameCtnChallenge.HeaderChunk03043007>()).IsFalse();
        await Assert.That(map.Node.Thumbnail!.Length).IsEqualTo(3);
        await Assert.That(map.Node.Chunks.Select(chunk => chunk.Id)).IsEquivalentTo(chunkIds, CollectionOrdering.Matching);
    }

    private static Gbx<CGameCtnMediaClip> ParseClip(string name) =>
        Gbx.Parse<CGameCtnMediaClip>(TestFiles.Gbx("CGameCtnMediaClip", $"CGameCtnMediaClip {name}.Clip.Gbx"));

    private static Gbx<CGameCtnChallenge> ParseMap(string name) =>
        Gbx.Parse<CGameCtnChallenge>(TestFiles.Gbx("CGameCtnChallenge", $"CGameCtnChallenge {name}.Gbx"));

    private static byte[] SaveClip(CGameCtnMediaClip clip, int packDescVersion)
    {
        using var ms = new MemoryStream();
        using var writer = new GBX.NET.Serialization.GbxWriter(ms, new GbxWriteSettings { PackDescVersion = (byte)packDescVersion });
        writer.WriteNodeRef(clip);
        return ms.ToArray();
    }
}
