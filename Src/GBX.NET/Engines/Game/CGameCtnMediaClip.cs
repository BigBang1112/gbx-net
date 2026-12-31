using GBX.NET.Components;

namespace GBX.NET.Engines.Game;

public partial class CGameCtnMediaClip
{
    private string? name;
    public partial string? Name { get => name; set => name = value; }

    private NodeRefList<CGameCtnMediaTrack>? tracks;
    public partial NodeRefList<CGameCtnMediaTrack> Tracks
    {
        get => tracks ??= [];
        set => tracks = value;
    }

    public TMUnlimiter? TMUnlimiterData { get; set; }

    /// <remarks>Applied with: 0x00E body chunk</remarks>
    [AppliedWithChunk<Chunk0307900E>]
    public bool TriggersBeforeRaceStart
    {
        get => (Flags & 1) != 0;
        set => Flags = value ? Flags | 1 : Flags & ~1;
    }

    public override string ToString()
    {
        return $"{nameof(CGameCtnMediaClip)}: {(string.IsNullOrEmpty(Name) ? "(unnamed)" : Name)}";
    }

    /// <summary>
    /// This does not include Shootmania and TM2020 ghosts.
    /// </summary>
    /// <returns></returns>
    public IEnumerable<CGameCtnGhost> GetGhosts() => Tracks
        .SelectMany(track => track.Blocks)
        .OfType<CGameCtnMediaBlockGhost>()
        .Select(blockGhost => blockGhost.GhostModel)
        .OfType<CGameCtnGhost>();

    /// <summary>
    /// Saves the clip together with a map as a replay (<c>Replay.Gbx</c>) that can be opened in MediaTracker.
    /// </summary>
    /// <param name="stream">Stream to write the replay to.</param>
    /// <param name="map">Map to embed into the replay. It also decides if the replay is written for TrackMania Forever or for ManiaPlanet and newer. It is not modified.</param>
    /// <param name="settings">Settings used to write the replay and the map in it.</param>
    /// <remarks>The replay has no header chunks, and the embedded map is saved without its thumbnail and comments. A TrackMania Forever replay also has two empty placeholder ghosts. <see cref="Gbx.LZO"/> has to be set.</remarks>
    /// <exception cref="ArgumentNullException"></exception>
    /// <exception cref="LzoNotDefinedException"></exception>
    public void SaveToReplay(Stream stream, CGameCtnChallenge map, GbxWriteSettings settings = default)
    {
        _ = map ?? throw new ArgumentNullException(nameof(map));

        SaveToReplay(stream, new Gbx<CGameCtnChallenge>(map), settings);
    }

    /// <inheritdoc cref="SaveToReplay(Stream, CGameCtnChallenge, GbxWriteSettings)"/>
    /// <param name="filePath">Path of the replay file to create.</param>
    public void SaveToReplay(string filePath, CGameCtnChallenge map, GbxWriteSettings settings = default)
    {
        _ = map ?? throw new ArgumentNullException(nameof(map));

        SaveToReplay(filePath, new Gbx<CGameCtnChallenge>(map), settings);
    }

    /// <inheritdoc cref="SaveToReplay(Stream, CGameCtnChallenge, GbxWriteSettings)"/>
    /// <param name="filePath">Path of the replay file to create.</param>
    public void SaveToReplay(string filePath, Gbx<CGameCtnChallenge> map, GbxWriteSettings settings = default)
    {
        _ = map ?? throw new ArgumentNullException(nameof(map));

        using var fs = File.Create(filePath);
        SaveToReplay(fs, map, settings);
    }

    /// <inheritdoc cref="SaveToReplay(Stream, CGameCtnChallenge, GbxWriteSettings)"/>
    public void SaveToReplay(Stream stream, Gbx<CGameCtnChallenge> map, GbxWriteSettings settings = default)
    {
        _ = stream ?? throw new ArgumentNullException(nameof(stream));
        _ = map ?? throw new ArgumentNullException(nameof(map));

        var isManiaPlanet = IsManiaPlanetMap(map.Node);
        var packDescVersion = settings.PackDescVersion ?? (isManiaPlanet ? (byte)3 : (byte)2);

        var mapData = GetReplayMapData(map, settings with
        {
            PackDescVersion = settings.PackDescVersion ?? map.PackDescVersion ?? packDescVersion,
            CloseStream = false
        });

        // CGameCtnReplayRecord is read-only, so just the chunks needed for the clip are written by hand
        settings = settings with { PackDescVersion = packDescVersion };

        var header = new GbxHeader<CGameCtnReplayRecord>(GbxHeaderBasic.Default);
        var refTable = new GbxRefTable
        {
            InferAncestorLevelOnWrite = true,
            FileSystemPath = stream is FileStream outputFile ? Path.GetDirectoryName(outputFile.Name) : null
        };

        using var bodyMs = new MemoryStream();
        using var bodyWriter = new GbxWriter(bodyMs, settings with { CloseStream = false })
        {
            ReferenceTable = refTable
        };

        bodyWriter.NodeDict[new CGameCtnReplayRecord()] = 0; // the replay itself is a node too

        bodyWriter.WriteChunkId(0x03093002);
        bodyWriter.WriteData(mapData);

        if (!isManiaPlanet)
        {
            WritePlaceholderGhosts(bodyWriter);
        }

        bodyWriter.WriteChunkId(0x03093015);
        bodyWriter.WriteNodeRef(this);
        bodyWriter.WriteHexUInt32(0xFACADE01);

        GbxSignatureChunk.Write(bodyWriter);
        bodyMs.Position = 0;

        using var writer = new GbxWriter(stream, settings);

        header.Basic.Write(writer);
        writer.WriteClassId(header.ClassId, ClassIdLocation.Root);
        writer.Write(0); // no header chunks
        writer.Write(bodyWriter.NodeDict.Count);
        writer.LoadFrom(bodyWriter); // external nodes are written from the node dictionary
        refTable.Write(writer, header, rawBody: false);
        new GbxBody().Write(writer, bodyMs, header.Basic.CompressionOfBody);
    }

    /// <summary>
    /// Forever needs ghosts in the replay itself, the ones in the clip do not count.
    /// Two are written, because a replay with exactly one is a validation replay, see <see cref="CGameCtnReplayRecord.GetValidationGhost"/>.
    /// </summary>
    private static void WritePlaceholderGhosts(GbxWriter writer)
    {
        var ghosts = new NodeRefList<CGameCtnGhost>();

        for (var i = 0; i < 2; i++)
        {
            var ghost = new CGameCtnGhost { PlayerModel = new Ident("StadiumCar", "Vehicles", "Nadeo") };
            ghost.CreateChunk<CGameCtnGhost.Chunk03092018>();
            ghosts.Add(ghost);
        }

        writer.WriteChunkId(0x03093014);
        writer.WriteListNodeRef_deprec(ghosts);
        writer.Write(0); // record duration
        writer.Write(0); // number of old show times
    }

    private static byte[] GetReplayMapData(Gbx<CGameCtnChallenge> map, GbxWriteSettings settings)
    {
        // The thumbnail only makes the replay larger
        if (map.Node.ContainsChunk<CGameCtnChallenge.HeaderChunk03043007>())
        {
            map = (Gbx<CGameCtnChallenge>)map.DeepClone();
            map.Node.RemoveChunk<CGameCtnChallenge.HeaderChunk03043007>();
        }

        using var ms = new MemoryStream();
        map.Save(ms, settings);
        return ms.ToArray();
    }

    private static bool IsManiaPlanetMap(CGameCtnChallenge map) => map.Chunks.Any(chunk => chunk switch
    {
        CGameCtnChallenge.HeaderChunk03043008 => true,
        CGameCtnChallenge.Chunk03043055 { TMUnlimiterChunk: not null } => false, // Forever map from TMUnlimiter
        _ => chunk.Id is > 0x0304302A and <= 0x03043FFF
    });
}
