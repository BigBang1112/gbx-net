using GBX.NET.Engines.Game;
using GBX.NET.Serialization;

namespace GBX.NET.Tests.Integration;

[Category("Integration")]
public class CGameCtnGhostMediaTrackerFixtureTests
{
    [Test]
    [Arguments("TMF 001", GameVersion.TMF)]
    [Arguments("MP3 001", GameVersion.MP3)]
    [Arguments("MP4 001", GameVersion.MP4)]
    [Arguments("TMT 001", GameVersion.TMT)]
    public async Task GhostWithSamples_ClipSurvivesSaving(string name, GameVersion game)
    {
        // Arrange
        var ghost = ParseGhost(name);

        // Act
        var clip = SaveAndParse(ghost.ToMediaClip());

        // Assert
        var track = clip.Tracks.Single();
        var block = (CGameCtnMediaBlockGhost)track.Blocks.Single();
        var end = block.Keys is { Count: > 0 } keys ? keys[^1].Time : block.End;

        await Assert.That(clip.GameVersion.HasFlag(game)).IsTrue();
        await Assert.That(track.GameVersion.HasFlag(game)).IsTrue();
        await Assert.That(block.GameVersion.HasFlag(game)).IsTrue();
        await Assert.That(track.Name).IsEqualTo($"Ghost:{ghost.GhostNickname}");
        await Assert.That(block.GhostModel!.RaceTime).IsEqualTo(ghost.RaceTime);
        await Assert.That(block.GhostModel.SampleData.Samples.Count).IsEqualTo(ghost.SampleData.Samples.Count);
        await Assert.That(end.TotalSeconds).IsGreaterThan(0);

        // Samples go on for a while after the finish
        await Assert.That(end.TotalSeconds).IsBetween(ghost.RaceTime!.Value.TotalSeconds - 0.1f, ghost.RaceTime.Value.TotalSeconds + 10);
    }

    [Test]
    public async Task GhostWithRecordData_ClipSurvivesSaving()
    {
        // Arrange
        var ghost = ParseGhost("TM2020 001");

        // Act
        var clip = SaveAndParse(ghost.ToMediaClip());

        // Assert
        var block = (CGameCtnMediaBlockEntity)clip.Tracks.Single().Blocks.Single();

        await Assert.That(clip.GameVersion).IsEqualTo(GameVersion.TM2020);
        await Assert.That(clip.Tracks[0].Name).IsEqualTo($"Ghost:{ghost.GhostNickname}");
        await Assert.That(block.NoticeRecords!.SequenceEqual([2])).IsTrue();
        await Assert.That(block.RecordData!.EntList.Count).IsEqualTo(ghost.RecordData!.EntList.Count);
        await Assert.That(block.Keys!.Select(key => key.Time.TotalMilliseconds).SequenceEqual([0, 10760])).IsTrue();
        await Assert.That(block.PlayerModel).IsEqualTo(ghost.PlayerModel);
        await Assert.That(block.AppearanceColor).IsEqualTo(ghost.LightTrailColor);
        await Assert.That(block.GhostName).IsEqualTo(ghost.GhostNickname);
        await Assert.That(block.RaceTime).IsEqualTo(ghost.RaceTime);
        await Assert.That(() => ghost.ToMediaBlockGhost()).Throws<InvalidOperationException>();
    }

    [Test]
    [Arguments("TMF 001", GameVersion.TMF, null)]
    [Arguments("MP3 001", GameVersion.MP3, 1)]
    [Arguments("TMT 001", GameVersion.TMT, 2)]
    [Arguments("MP4 001", GameVersion.MP4, 4)]
    [Arguments("TM2020 001", GameVersion.TM2020, 4)]
    public async Task IncludeCamera_CameraFollowsTheWholeGhost(string name, GameVersion game, int? version)
    {
        // Arrange
        var ghost = ParseGhost(name);
        var sourceClip = ghost.ToMediaClip(includeCamera: true);
        var (start, end) = sourceClip.Tracks[0].Blocks.Single() switch
        {
            CGameCtnMediaBlockGhost block => (block.Start, block.End),
            CGameCtnMediaBlockEntity block => (block.Start!.Value, block.End!.Value),
            _ => throw new InvalidOperationException()
        };

        // Act
        var clip = SaveAndParse(sourceClip);

        // Assert
        await Assert.That(clip.Tracks.Count).IsEqualTo(2);
        await Assert.That(clip.Tracks[0].Name).IsEqualTo($"Ghost:{ghost.GhostNickname}");
        await Assert.That(clip.Tracks[1].Name).IsEqualTo("Camera");
        await Assert.That(clip.Tracks[1].GameVersion.HasFlag(game)).IsTrue();

        var camera = (CGameCtnMediaBlockCameraGame)clip.Tracks[1].Blocks.Single();

        await Assert.That(camera.GameVersion.HasFlag(game)).IsTrue();
        await Assert.That(camera.GetChunk<CGameCtnMediaBlockCameraGame.Chunk03084007>()?.Version).IsEqualTo(version);
        await Assert.That(camera.ClipEntId).IsEqualTo(1);
        await Assert.That(camera.GameCamId).IsEqualTo(game is GameVersion.TMF or GameVersion.MP3 ? "<Default>" : null);
        await Assert.That(camera.GameCam).IsEqualTo(CGameCtnMediaBlockCameraGame.EGameCam.Default);
        await Assert.That(camera.Start).IsEqualTo(start);
        await Assert.That(camera.End).IsEqualTo(end);
        await Assert.That(end).IsGreaterThan(start);
    }

    [Test]
    [Arguments("TMF 001", "TMF 001.Challenge", false)]
    [Arguments("TMF 001", "TMF 001.Challenge", true)]
    [Arguments("MP4 001", "MP4 001.Map", true)]
    [Arguments("TM2020 001", "TM2020 001.Map", true)]
    public async Task SaveToReplay_WritesTheClipOfTheGhost(string name, string mapName, bool includeCamera)
    {
        // Arrange
        var ghost = ParseGhost(name);
        var map = Gbx.Parse<CGameCtnChallenge>(TestFiles.Gbx("CGameCtnChallenge", $"CGameCtnChallenge {mapName}.Gbx"));
        using var output = new MemoryStream();

        // Act
        ghost.SaveToReplay(output, map, includeCamera);
        output.Position = 0;
        var replay = Gbx.ParseNode<CGameCtnReplayRecord>(output);

        // Assert
        await Assert.That(replay.Challenge!.MapUid).IsEqualTo(map.Node.MapUid);
        await Assert.That(replay.Clip!.Tracks.Count).IsEqualTo(includeCamera ? 2 : 1);
        await Assert.That(WriteNode(replay.Clip).SequenceEqual(WriteNode(ghost.ToMediaClip(includeCamera)))).IsTrue();
    }

    private static CGameCtnGhost ParseGhost(string name) => name.StartsWith("TMF")
        ? Gbx.ParseNode<CGameCtnReplayRecord>(TestFiles.Gbx("CGameCtnReplayRecord", $"CGameCtnReplayRecord {name}.Replay.Gbx")).Ghosts![0]
        : Gbx.ParseNode<CGameCtnGhost>(TestFiles.Gbx("CGameCtnGhost", $"CGameCtnGhost {name}.Ghost.Gbx"));

    // Saved files have a signature that is different every time, a written node does not
    private static byte[] WriteNode(CGameCtnMediaClip clip)
    {
        using var ms = new MemoryStream();
        using var writer = new GbxWriter(ms, new GbxWriteSettings { PackDescVersion = 3 });
        writer.WriteNodeRef(clip);
        return ms.ToArray();
    }

    private static CGameCtnMediaClip SaveAndParse(CGameCtnMediaClip clip)
    {
        using var ms = new MemoryStream();
        new Gbx<CGameCtnMediaClip>(clip).Save(ms, new GbxWriteSettings { PackDescVersion = 3 });
        ms.Position = 0;
        return Gbx.ParseNode<CGameCtnMediaClip>(ms);
    }
}
