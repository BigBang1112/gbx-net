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

    private static CGameCtnGhost ParseGhost(string name) => name.StartsWith("TMF")
        ? Gbx.ParseNode<CGameCtnReplayRecord>(TestFiles.Gbx("CGameCtnReplayRecord", $"CGameCtnReplayRecord {name}.Replay.Gbx")).Ghosts![0]
        : Gbx.ParseNode<CGameCtnGhost>(TestFiles.Gbx("CGameCtnGhost", $"CGameCtnGhost {name}.Ghost.Gbx"));

    private static CGameCtnMediaClip SaveAndParse(CGameCtnMediaClip clip)
    {
        using var ms = new MemoryStream();
        new Gbx<CGameCtnMediaClip>(clip).Save(ms, new GbxWriteSettings { PackDescVersion = 3 });
        ms.Position = 0;
        return Gbx.ParseNode<CGameCtnMediaClip>(ms);
    }
}
