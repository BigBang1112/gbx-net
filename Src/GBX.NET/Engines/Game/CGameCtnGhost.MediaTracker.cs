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
    /// Creates a MediaTracker clip with one track that plays the whole ghost.
    /// </summary>
    /// <returns>A clip with an entity block if the ghost has <see cref="RecordData"/>, otherwise with a ghost block.</returns>
    /// <exception cref="InvalidOperationException">The ghost has nothing to play.</exception>
    /// <exception cref="ZLibNotDefinedException">Zlib is not defined.</exception>
    public CGameCtnMediaClip ToMediaClip()
    {
        var game = GetMediaTrackerGame();

        var track = new CGameCtnMediaTrack
        {
            Name = $"Ghost:{GhostNickname}", // named the same by the game
            Blocks = [RecordData is null ? ToMediaBlockGhost() : ToMediaBlockEntity()]
        };
        track.CreateChunk<CGameCtnMediaTrack.Chunk03078001>();

        var clip = new CGameCtnMediaClip { Tracks = [track] };

        if (game == GameVersion.TMF)
        {
            track.CreateChunk<CGameCtnMediaTrack.Chunk03078004>();

            clip.CreateChunk<CGameCtnMediaClip.Chunk03079004>();
            clip.CreateChunk<CGameCtnMediaClip.Chunk03079005>();
            clip.CreateChunk<CGameCtnMediaClip.Chunk03079007>();

            return clip;
        }

        track.Chunks.Add(new CGameCtnMediaTrack.Chunk03078005(game));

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

    private GameVersion GetMediaTrackerGame()
    {
        if (RecordData is not null)
        {
            return GameVersion.TM2020;
        }

        if (GetChunk<Chunk03092000>() is { } chunk000)
        {
            return chunk000.Version > 2 ? GameVersion.TM2020 : GameVersion.MP4;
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
