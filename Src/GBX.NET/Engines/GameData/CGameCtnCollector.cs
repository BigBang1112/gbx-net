using GBX.NET.Components;

namespace GBX.NET.Engines.GameData;

public partial class CGameCtnCollector
{
    private Ident ident = Ident.Empty;
    private string? name;

    public partial Ident Ident
    {
        get => string.IsNullOrEmpty(ident.Id) && !string.IsNullOrEmpty(name)
            ? ident with { Id = name! }
            : ident;
        // The getter shows Name in place of an empty Id. Changing the ident through 'with' must not store it,
        // as the game only replaces the Id with the file path when it's empty.
        set => ident = !ReferenceEquals(ident, Ident.Empty) && string.IsNullOrEmpty(ident.Id) && value?.Id == name
            ? value! with { Id = ident.Id }
            : value!;
    }

    public partial string? Name
    {
        get => !string.IsNullOrEmpty(name) || string.IsNullOrEmpty(ident.Id)
            ? name
            : ident.Id;
        set => name = value;
    }

    private int catalogPosition = 1;
    public partial int CatalogPosition { get => catalogPosition; set => catalogPosition = value; }

    private int nbAvailableMin;
    public partial int NbAvailableMin { get => nbAvailableMin; set => nbAvailableMin = value; }

    private int nbAvailableMax = 10;
    public partial int NbAvailableMax { get => nbAvailableMax; set => nbAvailableMax = value; }

    /// <summary>
    /// Icon of the collector in 2D pixel array format from all versions except icons created after April 2022 in TM2020.
    /// </summary>
    /// <remarks>Applied with: 0x004 header chunk</remarks>
    [AppliedWithChunk<HeaderChunk2E001004>]
    public Color[,]? Icon { get; set; }

    /// <summary>
    /// Icon of the collector in WebP format from TM2020 icons since April 2022 update.
    /// </summary>
    /// <remarks>Applied with: 0x004 header chunk</remarks>
    [WebpData]
    [AppliedWithChunk<HeaderChunk2E001004>]
    public byte[]? IconWebP { get; set; }

    public partial CMwNod? IconFid { get => iconFidRef?.Resolve(); set => NodeRef.SetEmbedded(ref iconFidRef, value); }

    public partial class HeaderChunk2E001004
    {
        public short U01 = 1;

        internal override void DeepCloneFields(Chunk clone, DeepCloneContext context)
        {
            base.DeepCloneFields(clone, context);
            ((HeaderChunk2E001004)clone).U01 = context.Clone(U01)!;
        }

        public override void Read(CGameCtnCollector n, GbxReader r)
        {
            var width = r.ReadInt16();
            var height = r.ReadInt16();

            var flags1 = width & 0x8000;
            var flags2 = width & 0x8000;

            var isWebP = flags1 >> 15 != 0 && flags2 >> 15 != 0;

            if (isWebP)
            {
                // width &= 255;
                // height &= 255;
                // both seem to be unused so this operation is not useful

                U01 = r.ReadInt16();
                n.IconWebP = r.ReadData();

                return;
            }

            var iconData = r.ReadArray<int>(width * height);

            n.Icon = new Color[width, height];

            for (var y = 0; y < height; y++)
            {
                for (var x = 0; x < width; x++)
            {
                    n.Icon[x, height - 1 - y] = new Color(iconData[y * width + x]);
                }
            }
        }

        public override void Write(CGameCtnCollector n, GbxWriter w)
        {
            var width = (ushort)(n.Icon?.GetLength(0) ?? 64);
            var height = (ushort)(n.Icon?.GetLength(1) ?? 64);

            if (n.IconWebP is not null)
            {
                width |= 0x8000;
                height |= 0x8000;
            }

            w.Write(width);
            w.Write(height);

            if (n.IconWebP is not null)
            {
                w.Write(U01);
                w.Write(n.IconWebP.Length);
                w.Write(n.IconWebP);

                return;
            }

            if (n.Icon is null)
            {
                for (var y = 0; y < height; y++)
                {
                    for (var x = 0; x < width; x++)
                    {
                        w.Write(int.MaxValue);
                    }
                }

                return;
            }

            for (var y = 0; y < height; y++)
            {
                for (var x = 0; x < width; x++)
                {
                    w.Write(n.Icon[x, height - 1 - y].ToArgb());
                }
            }
        }
    }
}
