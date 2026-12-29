using System.Buffers;

namespace GBX.NET;

public sealed class ZlibData(int uncompressedSize, byte[] data, Exception? exception) : IDeepCloneable
{
    /// <summary>
    /// Deflate cannot compress data more than about 1032 times.
    /// </summary>
    private const long MaxCompressionRatio = 1032;

    /// <summary>
    /// Limit from the settings of the reader, because the data can be decompressed later without it.
    /// </summary>
    internal int? MaxDataSize { get; init; }

    public int UncompressedSize { get; } = uncompressedSize;
    public byte[] Data { get; } = data;
    public Exception? Exception { get; set; } = exception;

    public bool Parsed { get; set; }

    object IDeepCloneable.DeepClone(DeepCloneContext context)
    {
        var clone = new ZlibData(UncompressedSize, context.CloneArray(Data)!, Exception) { Parsed = Parsed, MaxDataSize = MaxDataSize };
        context.Register(this, clone);
        return clone;
    }

    internal static GbxReader OpenDecompressedReader(int uncompressedSize, byte[] data, int? maxDataSize, GbxReader? referenceReader = null)
    {
        var maxSize = maxDataSize ?? GbxReader.MaxDataSize;

        if (uncompressedSize > maxSize)
        {
            throw new LengthLimitException(uncompressedSize);
        }

        using var compressedStream = new MemoryStream(data);
        var uncompressedStream = new MemoryStream((int)Math.Min(uncompressedSize, data.Length * MaxCompressionRatio));

        Decompress(compressedStream, uncompressedStream, maxSize);

        var rBuffer = new GbxReader(uncompressedStream, new GbxReadSettings
        {
            MaxDataSize = maxDataSize,
            MaxDepth = referenceReader?.Settings.MaxDepth
        });

        if (referenceReader is not null)
        {
            rBuffer.LoadFrom(referenceReader);
        }

        uncompressedStream.Position = 0;
        return rBuffer;
    }

    private static void Decompress(Stream input, MemoryStream output, int maxSize)
    {
        using var zlib = Gbx.ZLib.Decompress(input);
        var buffer = ArrayPool<byte>.Shared.Rent(81920);

        try
        {
            int read;
            while ((read = zlib.Read(buffer, 0, buffer.Length)) > 0)
            {
                // The real size can differ from the stored one
                if (output.Length + read > maxSize)
                {
                    throw new LengthLimitException($"Decompressed zlib data exceeds maximum allowed size {maxSize}.");
                }

                output.Write(buffer, 0, read);
            }
        }
        finally
        {
            ArrayPool<byte>.Shared.Return(buffer);
        }
    }

    public GbxReader OpenDecompressedReader()
    {
        return OpenDecompressedReader(UncompressedSize, Data, MaxDataSize);
    }

    public override string ToString()
    {
        return $"ZlibData ({ByteHelper.ToByteSize(Data.Length)} / {ByteHelper.ToByteSize(UncompressedSize)}, ratio: {(double)Data.Length / UncompressedSize:P2}, parsed: {Parsed})";
    }
}
