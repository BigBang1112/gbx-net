namespace GBX.NET.Engines.Game;

public partial class CGameCtnGhost
{
    /// <summary>
    /// Creates a MediaTracker ghost block that plays the whole ghost from its samples.
    /// </summary>
    /// <returns>A block that references this ghost, with chunks of the game the ghost is from.</returns>
    /// <remarks>Trackmania (2020) ghosts have no samples. Use <see cref="ToMediaBlockEntity"/> for them.</remarks>
    /// <exception cref="InvalidOperationException">The ghost has no samples.</exception>
    /// <exception cref="ZLibNotDefinedException">Zlib is not defined.</exception>
    public CGameCtnMediaBlockGhost ToMediaBlockGhost()
    {
        var duration = GetDuration();

        if (duration <= TimeInt32.Zero)
        {
            throw new InvalidOperationException(RecordData is null
                ? "The ghost has no samples."
                : $"The ghost has no samples, only record data. Use {nameof(ToMediaBlockEntity)} instead.");
        }

        var end = ToTimeSingle(duration);

        var block = new CGameCtnMediaBlockGhost
        {
            GhostModel = this,
            Start = TimeSingle.Zero,
            End = end
        };

        var game = GetMediaTrackerGame();

        if (game == GameVersion.TMF)
        {
            block.CreateChunk<CGameCtnMediaBlockGhost.Chunk030E5001>();
            return block;
        }

        // Start and End are stored as keys here
        block.Keys =
        [
            new CGameCtnMediaBlockGhost.Key(),
            new CGameCtnMediaBlockGhost.Key { Time = end }
        ];
        block.Chunks.Add(new CGameCtnMediaBlockGhost.Chunk030E5002(game));

        return block;
    }

    /// <summary>
    /// Creates a Trackmania (2020) MediaTracker entity block that plays the whole ghost from its <see cref="RecordData"/>.
    /// </summary>
    /// <returns>A block that references the record data of this ghost.</returns>
    /// <exception cref="InvalidOperationException">The ghost has no record data, or there are no entities in it.</exception>
    /// <exception cref="ZLibNotDefinedException">Zlib is not defined.</exception>
    public CGameCtnMediaBlockEntity ToMediaBlockEntity()
    {
        var recordData = RecordData
            ?? throw new InvalidOperationException($"The ghost has no record data. Use {nameof(ToMediaBlockGhost)} instead.");

        // Record data can also have entities that are not part of the ghost. The game takes all of them if none are listed.
        var entRecords = EntRecords is { Length: > 0 }
            ? EntRecords.ToArray()
            : Enumerable.Range(0, recordData.EntList.Count).ToArray();

        if (entRecords.Length == 0)
        {
            throw new InvalidOperationException("The ghost has no entities in its record data.");
        }

        var start = ToTimeSingle(entRecords.Min(i => recordData.EntList[i].BeginTime));
        var end = ToTimeSingle(entRecords.Max(i => recordData.EntList[i].EndTime));

        var block = new CGameCtnMediaBlockEntity
        {
            RecordData = recordData,
            NoticeRecords = entRecords,
            Start = start,
            End = end,
            StartOffset = start,
            PlayerModel = PlayerModel ?? Ident.Empty,
            AppearanceColor = LightTrailColor,
            SkinNames = SkinPackDescs?.ToList(),
            HasBadges = HasBadges,
            Badge = ToMediaBlockEntityBadge(Badge),
            SkinOptions = SkinCustomization,
            GhostName = GhostNickname,
            RaceTime = RaceTime == TimeInt32.Zero ? null : RaceTime,
            Keys =
            [
                new CGameCtnMediaBlockEntity.Key { Time = start },
                new CGameCtnMediaBlockEntity.Key { Time = end }
            ]
        };

        block.Chunks.Add(new CGameCtnMediaBlockEntity.Chunk0329F000(GameVersion.TM2020));
        block.CreateChunk<CGameCtnMediaBlockEntity.Chunk0329F002>();
        block.CreateChunk<CGameCtnMediaBlockEntity.Chunk0329F003>();

        return block;
    }

    /// <summary>
    /// Creates a MediaTracker clip with a track that plays the whole ghost.
    /// </summary>
    /// <param name="includeCamera">If to add a second track, with a game camera that follows the ghost for its whole duration.</param>
    /// <returns>A clip with an entity block if the ghost has <see cref="RecordData"/>, otherwise with a ghost block.</returns>
    /// <exception cref="InvalidOperationException">The ghost has nothing to play.</exception>
    /// <exception cref="ZLibNotDefinedException">Zlib is not defined.</exception>
    public CGameCtnMediaClip ToMediaClip(bool includeCamera = false)
    {
        var game = GetMediaTrackerGame();

        CGameCtnMediaBlock block;
        TimeSingle start;
        TimeSingle end;

        if (RecordData is null)
        {
            var ghostBlock = ToMediaBlockGhost();
            (block, start, end) = (ghostBlock, ghostBlock.Start, ghostBlock.End);
        }
        else
        {
            var entityBlock = ToMediaBlockEntity();
            (block, start, end) = (entityBlock, entityBlock.Start.GetValueOrDefault(), entityBlock.End.GetValueOrDefault());
        }

        // Tracks are named the same by the game
        var clip = new CGameCtnMediaClip { Tracks = [CreateMediaTrack($"Ghost:{GhostNickname}", block, game)] };

        if (includeCamera)
        {
            clip.Tracks.Add(CreateMediaTrack("Camera", CreateMediaBlockCameraGame(start, end, game), game));
        }

        if (game == GameVersion.TMF)
        {
            clip.CreateChunk<CGameCtnMediaClip.Chunk03079004>();
            clip.CreateChunk<CGameCtnMediaClip.Chunk03079005>();
            clip.CreateChunk<CGameCtnMediaClip.Chunk03079007>();

            return clip;
        }

        if (game == GameVersion.MP3)
        {
            clip.CreateChunk<CGameCtnMediaClip.Chunk03079005>();
            clip.CreateChunk<CGameCtnMediaClip.Chunk03079007>();
            clip.CreateChunk<CGameCtnMediaClip.Chunk03079008>();
            clip.CreateChunk<CGameCtnMediaClip.Chunk03079009>();
            clip.CreateChunk<CGameCtnMediaClip.Chunk0307900A>();
            clip.CreateChunk<CGameCtnMediaClip.Chunk0307900B>();

            return clip;
        }

        clip.Chunks.Add(new CGameCtnMediaClip.Chunk0307900D(game));

        if (game == GameVersion.TM2020)
        {
            clip.Chunks.Add(new CGameCtnMediaClip.Chunk0307900E(game));
        }

        return clip;
    }

    /// <summary>
    /// Saves the ghost together with a map as a replay (<c>Replay.Gbx</c>) that can be opened in MediaTracker.
    /// </summary>
    /// <param name="stream">Stream to write the replay to.</param>
    /// <param name="map">Map to embed into the replay. It also decides if the replay is written for TrackMania Forever or for ManiaPlanet and newer. It is not modified.</param>
    /// <param name="includeCamera">If to add a game camera that follows the ghost for its whole duration.</param>
    /// <param name="settings">Settings used to write the replay and the map in it.</param>
    /// <remarks>The ghost is saved in a clip from <see cref="ToMediaClip"/>, using <see cref="CGameCtnMediaClip.SaveToReplay(Stream, CGameCtnChallenge, GbxWriteSettings)"/>. <see cref="Gbx.LZO"/> has to be set.</remarks>
    /// <exception cref="ArgumentNullException"></exception>
    /// <exception cref="InvalidOperationException">The ghost has nothing to play.</exception>
    /// <exception cref="LzoNotDefinedException"></exception>
    /// <exception cref="ZLibNotDefinedException">Zlib is not defined.</exception>
    public void SaveToReplay(Stream stream, CGameCtnChallenge map, bool includeCamera = false, GbxWriteSettings settings = default)
    {
        ToMediaClip(includeCamera).SaveToReplay(stream, map, settings);
    }

    /// <inheritdoc cref="SaveToReplay(Stream, CGameCtnChallenge, bool, GbxWriteSettings)"/>
    /// <param name="filePath">Path of the replay file to create.</param>
    public void SaveToReplay(string filePath, CGameCtnChallenge map, bool includeCamera = false, GbxWriteSettings settings = default)
    {
        ToMediaClip(includeCamera).SaveToReplay(filePath, map, settings);
    }

    /// <inheritdoc cref="SaveToReplay(Stream, CGameCtnChallenge, bool, GbxWriteSettings)"/>
    /// <param name="filePath">Path of the replay file to create.</param>
    public void SaveToReplay(string filePath, Gbx<CGameCtnChallenge> map, bool includeCamera = false, GbxWriteSettings settings = default)
    {
        ToMediaClip(includeCamera).SaveToReplay(filePath, map, settings);
    }

    /// <inheritdoc cref="SaveToReplay(Stream, CGameCtnChallenge, bool, GbxWriteSettings)"/>
    public void SaveToReplay(Stream stream, Gbx<CGameCtnChallenge> map, bool includeCamera = false, GbxWriteSettings settings = default)
    {
        ToMediaClip(includeCamera).SaveToReplay(stream, map, settings);
    }

    private static CGameCtnMediaTrack CreateMediaTrack(string name, CGameCtnMediaBlock block, GameVersion game)
    {
        var track = new CGameCtnMediaTrack
        {
            Name = name,
            Blocks = [block]
        };
        track.CreateChunk<CGameCtnMediaTrack.Chunk03078001>();

        if (game == GameVersion.TMF)
        {
            track.CreateChunk<CGameCtnMediaTrack.Chunk03078004>();
        }
        else
        {
            track.Chunks.Add(new CGameCtnMediaTrack.Chunk03078005(game));
        }

        return track;
    }

    private static CGameCtnMediaBlockCameraGame CreateMediaBlockCameraGame(TimeSingle start, TimeSingle end, GameVersion game)
    {
        var block = new CGameCtnMediaBlockCameraGame
        {
            Start = start,
            End = end,
            ClipEntId = 1 // 0 is the local player, ghosts in the clip start from 1
        };

        if (game is GameVersion.TMF or GameVersion.MP3)
        {
            block.GameCamId = "<Default>"; // newer games use the GameCam enum
        }

        if (game == GameVersion.TMF)
        {
            block.CreateChunk<CGameCtnMediaBlockCameraGame.Chunk03084003>();
        }
        else
        {
            block.Chunks.Add(new CGameCtnMediaBlockCameraGame.Chunk03084007(game));
        }

        return block;
    }

    private GameVersion GetMediaTrackerGame()
    {
        if (RecordData is not null)
        {
            return GameVersion.TM2020;
        }

        if (GetChunk<Chunk03092000>() is { } chunk000)
        {
            if (chunk000.Version > 2)
            {
                return GameVersion.TM2020;
            }

            // ManiaPlanet 4 can also read the chunk versions of Turbo, but not the other way around
            return GetChunk<Chunk03092028>() is null ? GameVersion.TMT : GameVersion.MP4;
        }

        return Chunks.Any(chunk => chunk.Id is > 0x03092019 and <= 0x03092FFF)
            ? GameVersion.MP3
            : GameVersion.TMF;
    }

    private static TimeSingle ToTimeSingle(TimeInt32 time) => new((float)time.TotalSeconds);

    private static CGameCtnMediaBlockEntity.SBadge? ToMediaBlockEntityBadge(SBadge? badge) => badge is null ? null : new()
    {
        Version = badge.Version,
        Color = badge.Color,
        U01 = badge.U01,
        U02 = badge.U02,
        Stickers = badge.Stickers?.Select(sticker => new CGameCtnMediaBlockEntity.SSticker { Name = sticker.Name, Slot = sticker.Slot }).ToList(),
        Layers = badge.Layers?.ToList()
    };
}
