using GBX.NET.Exceptions;

namespace GBX.NET.Engines.Plug;

public partial class CPlugCurveSimpleNod
{
    private PlugCurve curve = new();
    /// <remarks>Applied with: 0x000 body chunk</remarks>
    [AppliedWithChunk<Chunk09185000>]
    public PlugCurve Curve { get => curve; set => curve = value; }

    [Obsolete("Use Curve.Version instead.")]
    public int Version2
    {
        get => Curve.Version;
        set => Curve.Version = value;
    }

    [Obsolete("Use Curve.Count instead.")]
    public int Count
    {
        get => Curve.Count;
        set => Curve.Count = value;
    }

    public partial class Chunk09185000
    {
        public override void ReadWrite(CPlugCurveSimpleNod n, GbxReaderWriter rw)
        {
            rw.VersionInt32(this);

            if (Version > 0)
            {
                throw new ChunkVersionNotSupportedException(Version);
            }

            if (rw.Reader is not null)
            {
                n.curve ??= new();
            }

            // Default values of CPlugSoundSurface include this chunk, so it is also kept in trimmed apps that only read headers.
            // Anything that can serialize a node, including GbxReaderWriter.ReadableWritable, would keep every body chunk there.
            (n.curve ?? new()).ReadWriteInline(rw);
        }
    }
}
