using GBX.NET.Components;
using GBX.NET.Engines.Game;

namespace GBX.NET.Tests.Unit.Engines.Game;

[Category("Unit")]
public class CGameCtnMediaClipTests
{
    [Test]
    public async Task GetGhosts_MixedTrackModels_ReturnsOnlyGhostsInTrackOrder()
    {
        var first = new CGameCtnGhost();
        var second = new CGameCtnGhost();
        var clip = new CGameCtnMediaClip
        {
            Tracks =
            [
                new CGameCtnMediaTrack
                {
                    Blocks =
                    [
                        new CGameCtnMediaBlockText(),
                        new CGameCtnMediaBlockGhost { GhostModel = first },
                        new CGameCtnMediaBlockGhost()
                    ]
                },
                new CGameCtnMediaTrack
                {
                    Blocks = [new CGameCtnMediaBlockGhost { GhostModel = second }]
                }
            ]
        };

        var ghosts = clip.GetGhosts().ToArray();

        await Assert.That(ghosts.Length).IsEqualTo(2);
        await Assert.That(ghosts[0]).IsSameReferenceAs(first);
        await Assert.That(ghosts[1]).IsSameReferenceAs(second);
    }

    [Test]
    public async Task GetGhosts_EmptyClip_ReturnsNoGhosts()
    {
        var clip = new CGameCtnMediaClip();

        await Assert.That(clip.GetGhosts()).IsEmpty();
    }

    [Test]
    [Arguments(null, "CGameCtnMediaClip: (unnamed)")]
    [Arguments("Intro", "CGameCtnMediaClip: Intro")]
    public async Task ToString_WithOptionalName_ReturnsClipLabel(string? name, string expected)
    {
        var clip = new CGameCtnMediaClip { Name = name };

        var label = clip.ToString();

        await Assert.That(label).IsEqualTo(expected);
    }

    [Test]
    public async Task SaveToReplay_GhostInClip_WritesPlaceholderGhostsAndRealNodeCount()
    {
        var skin = new PackDesc(@"Skins\Vehicles\StadiumCar\Test.zip", null, "https://example.test/Test.zip");
        var ghost = new CGameCtnGhost { SkinPackDescs = [skin] };
        ghost.CreateChunk<CGameCtnGhost.Chunk03092017>();
        var clip = CreateGhostClip(ghost);
        using var output = new MemoryStream();

        clip.SaveToReplay(output, new CGameCtnChallenge());
        output.Position = 0;
        var replay = Gbx.Parse<CGameCtnReplayRecord>(output);

        var block = (CGameCtnMediaBlockGhost)replay.Node.Clip!.Tracks[0].Blocks[0];
        await Assert.That(block.GhostModel!.SkinPackDescs![0].LocatorUrl).IsEqualTo(skin.LocatorUrl);
        await Assert.That(replay.PackDescVersion).IsEqualTo((byte)2);
        await Assert.That(replay.Node.Ghosts!.Count).IsEqualTo(2);
        await Assert.That(replay.Node.Ghosts.All(x => x.PlayerModel?.Id == "StadiumCar" && !ReferenceEquals(x, block.GhostModel))).IsTrue();
        await Assert.That(replay.Header.NumNodes).IsEqualTo(7); // replay, 2 placeholders, clip, track, block, ghost
    }

    [Test]
    public async Task SaveToReplay_ExternalReference_WritesReferenceTable()
    {
        var clip = CreateGhostClip(new CGameCtnGhost());
        var block = (CGameCtnMediaBlockGhost)clip.Tracks[0].Blocks[0];
        block.GhostModel = null;
        block.References.GhostModel.Descriptor = new GbxRefTable { AncestorLevel = 1 }.CreateFile("Ghosts/Test.Ghost.Gbx");
        using var output = new MemoryStream();

        clip.SaveToReplay(output, new CGameCtnChallenge());
        output.Position = 0;
        var replay = Gbx.Parse<CGameCtnReplayRecord>(output);

        await Assert.That(replay.RefTable!.AncestorLevel).IsEqualTo(1);
        await Assert.That(replay.RefTable.Files.Count).IsEqualTo(1);
    }

    [Test]
    public async Task SaveToReplay_NullMap_ThrowsArgumentNullException()
    {
        var clip = new CGameCtnMediaClip();

        await Assert.That(() => clip.SaveToReplay(new MemoryStream(), (CGameCtnChallenge)null!)).Throws<ArgumentNullException>();
    }

    private static CGameCtnMediaClip CreateGhostClip(CGameCtnGhost ghost)
    {
        var block = new CGameCtnMediaBlockGhost { GhostModel = ghost };
        block.CreateChunk<CGameCtnMediaBlockGhost.Chunk030E5001>();

        var track = new CGameCtnMediaTrack { Name = "Ghost", Blocks = [block] };
        track.CreateChunk<CGameCtnMediaTrack.Chunk03078001>();

        var clip = new CGameCtnMediaClip { Name = "Test", Tracks = [track] };
        clip.CreateChunk<CGameCtnMediaClip.Chunk03079005>();
        return clip;
    }
}
