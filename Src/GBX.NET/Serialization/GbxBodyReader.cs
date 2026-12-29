using GBX.NET.Components;
using GBX.NET.Managers;
using Microsoft.Extensions.Logging;
using System.Buffers;
using System.Collections.Immutable;

namespace GBX.NET.Serialization;

internal sealed partial class GbxBodyReader(GbxReaderWriter readerWriter, GbxCompression compression)
{
#if NET5_0_OR_GREATER
    /// <summary>
    /// Largest compressed body to read into a pooled array. It is not read onto the stack, because the size comes from the file and the remaining stack can be smaller. Larger arrays are rare and would stay in the pool, so they are allocated.
    /// </summary>
    /// <remarks>A pooled array can be longer and contain old data, so only the part that was read can be used.</remarks>
    private const int MaxPooledSize = 1_000_000;
#endif

    private readonly GbxReader reader = readerWriter.Reader ?? throw new ArgumentException("Reader is required but not available.", nameof(readerWriter));
    private readonly ILogger? logger = readerWriter.Reader?.Settings.Logger;

    private GbxReadSettings Settings => reader.Settings;

    [Zomp.SyncMethodGenerator.CreateSyncVersion]
    public static async ValueTask<GbxBody> ParseAsync(
        GbxReader reader,
        GbxCompression compression,
        CancellationToken cancellationToken = default)
    {
        var settings = reader.Settings;
        var logger = settings.Logger;

        switch (compression)
        {
            case GbxCompression.Compressed:

                var uncompressedSize = reader.ReadUInt32();

                if (logger is not null)
                {
                    logger.LogInformation("Uncompressed body size: {UncompressedSize}", uncompressedSize);
                }

                EnsureValidUncompressedSize(uncompressedSize, settings);

                var compressedSize = reader.ReadUInt32();

                if (logger is not null)
                {
                    logger.LogInformation("Compressed body size: {CompressedSize}", compressedSize);

                    if (settings.ReadRawBody)
                    {
                        logger.LogInformation("RawBody mode: reading {CompressedSize} bytes directly...", compressedSize);
                    }
                }

                EnsureValidCompressedSize(compressedSize, settings);

                var rawData = settings.ReadRawBody
                    ? ImmutableArray.Create(await reader.ReadBytesAsync((int)compressedSize, cancellationToken))
                    : ImmutableArray<byte>.Empty;

                return new GbxBody
                {
                    UncompressedSize = (int)uncompressedSize,
                    CompressedSize = (int)compressedSize,
                    RawData = rawData
                };

            case GbxCompression.Uncompressed:

                if (logger is not null)
                {
                    logger.LogInformation("Uncompressed body.");

                    if (settings.ReadRawBody)
                    {
                        logger.LogInformation("RawBody mode: reading all upcoming bytes directly...");
                    }
                }

                return new GbxBody
                {
                    RawData = settings.ReadRawBody
                        ? ImmutableArray.Create(await reader.ReadToEndAsync(cancellationToken))
                        : ImmutableArray<byte>.Empty
                };

            default:
                throw new ArgumentException("Unknown compression type.", nameof(compression));
        }
    }

    internal static void EnsureValidUncompressedSize(uint uncompressedSize, GbxReadSettings settings)
    {
        var maxUncompressedSize = settings.MaxUncompressedBodySize ?? GbxReader.MaxDataSize;
        if (uncompressedSize > maxUncompressedSize)
        {
            throw new LengthLimitException($"Uncompressed body size {uncompressedSize} exceeds maximum allowed size {maxUncompressedSize}.");
        }
    }

    private static void EnsureValidCompressedSize(uint compressedSize, GbxReadSettings settings)
    {
        var maxCompressedSize = settings.MaxCompressedBodySize ?? GbxReader.MaxDataSize;

        if (compressedSize > maxCompressedSize)
        {
            throw new LengthLimitException($"Compressed body size {compressedSize} exceeds maximum allowed size {maxCompressedSize}.");
        }
    }

    [Zomp.SyncMethodGenerator.CreateSyncVersion]
    public async Task<GbxBody> ParseAsync(IClass node, CancellationToken cancellationToken = default)
    {
        reader.NodeDict[0] = node;
        if (Settings.ReadRawBody)
        {
            throw new NotSupportedException("Reading raw body is not supported when parsing body to a node.");
        }

        var body = await ParseAsync(reader, compression, cancellationToken);

        if (body.CompressedSize is null)
        {
            if (logger is not null) LoggerExtensions.LogInformation(logger, "Reading main node directly...");
            ReadMainNode(node, body, readerWriter);
            body.Signature = reader.Signature;
            return body;
        }

        if (logger is not null) LoggerExtensions.LogInformation(logger, "Decompressing body...");

        var decompressedData = await DecompressDataAsync(body.CompressedSize.Value, body.UncompressedSize, cancellationToken);

        using var ms = new MemoryStream(decompressedData);
        using var decompressedReader = new GbxReader(ms, Settings);
        decompressedReader.LoadFrom(reader);
        using var decompressedReaderWriter = new GbxReaderWriter(decompressedReader);

        if (logger is not null) LoggerExtensions.LogInformation(logger, "Reading main node...");

        ReadMainNode(node, body, decompressedReaderWriter);
        body.Signature = decompressedReader.Signature;

        if (logger is not null) LoggerExtensions.LogInformation(logger, "Main node complete.");

        reader.LoadFrom(decompressedReader);

        return body;
    }

    private async Task<byte[]> DecompressDataAsync(int compressedSize, int uncompressedSize, CancellationToken cancellationToken)
    {
#if NET5_0_OR_GREATER
        if (compressedSize <= MaxPooledSize)
        {
            reader.EnsureValidLength(compressedSize);

            var pooledData = ArrayPool<byte>.Shared.Rent(compressedSize);

            // Not returned to the pool if this fails, because a canceled read could still write into the array
            await reader.BaseStream.ReadExactlyAsync(pooledData.AsMemory(0, compressedSize), cancellationToken);

            try
            {
                return DecompressData(pooledData.AsSpan(0, compressedSize), uncompressedSize);
            }
            finally
            {
                ArrayPool<byte>.Shared.Return(pooledData);
            }
        }
#endif
        var compressedData = await reader.ReadBytesAsync(compressedSize, cancellationToken);

        return DecompressData(compressedData, uncompressedSize);
    }

    private byte[] DecompressData(int compressedSize, int uncompressedSize)
    {
#if NET5_0_OR_GREATER
        var pooledData = compressedSize <= MaxPooledSize ? ArrayPool<byte>.Shared.Rent(compressedSize) : null;

        try
        {
            var compressedData = pooledData is null ? new byte[compressedSize] : pooledData.AsSpan(0, compressedSize);
            reader.BaseStream.ReadExactly(compressedData);

            return DecompressData(in compressedData, uncompressedSize);
        }
        finally
        {
            if (pooledData is not null)
            {
                ArrayPool<byte>.Shared.Return(pooledData);
            }
        }
#else
        return DecompressData(reader.ReadBytes(compressedSize), uncompressedSize);
#endif
    }

    private static byte[] DecompressData(in Span<byte> compressedData, int uncompressedSize)
    {
        if (Gbx.LZO is null)
        {
            throw new LzoNotDefinedException();
        }

        var decompressedData = new byte[uncompressedSize];
        Gbx.LZO.Decompress(in compressedData, decompressedData);

        return decompressedData;
    }

    private void ReadMainNode(IClass node, GbxBody body, GbxReaderWriter rw)
    {
        using var _ = logger?.BeginScope("{ClassName} (main)", ClassManager.GetName(node.GetType()));

        try
        {
            node.ReadWrite(rw);
        }
        catch (Exception ex)
        {
            body.Exception = ex;

            if (!Settings.IgnoreExceptionsInBody)
            {
                throw;
            }

            logger?.LogError(ex, "Failed to read main node (IMPLICIT). Exception was internally ignored and the node returns with partial data.");
        }
    }
}
