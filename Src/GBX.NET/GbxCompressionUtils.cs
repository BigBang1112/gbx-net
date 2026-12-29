namespace GBX.NET;

internal static partial class GbxCompressionUtils
{
    /// <exception cref="ArgumentException"></exception>
    /// <exception cref="ArgumentNullException"></exception>
    /// <exception cref="NotAGbxException"></exception>
    /// <exception cref="LzoNotDefinedException"></exception>
    /// <exception cref="VersionNotSupportedException"></exception>
    /// <exception cref="TextFormatNotSupportedException"></exception>
    [Zomp.SyncMethodGenerator.CreateSyncVersion]
    public static async Task CompressAsync(Stream input, Stream output, CancellationToken cancellationToken)
    {
        _ = input ?? throw new ArgumentNullException(nameof(input));
        _ = output ?? throw new ArgumentNullException(nameof(output));

        if (Gbx.LZO is null)
        {
            throw new LzoNotDefinedException();
        }

        using var r = new GbxReader(input);
        using var w = new GbxWriter(output);

        var version = CopyBasicInformation(r, w);

        // Body compression type
        var compressedBody = r.ReadByte();

        var isAlreadyCompressed = compressedBody != 'U';

        w.Write('C');

        await CopyRestOfTheHeaderAsync(version, r, w, cancellationToken);

        byte[] uncompressedData;

        if (isAlreadyCompressed)
        {
            var uncompressedSize = r.ReadUInt32();
            GbxBodyReader.EnsureValidUncompressedSize(uncompressedSize, r.Settings);
            uncompressedData = new byte[uncompressedSize];

            var prevCompressedData = await r.ReadDataAsync(cancellationToken);

            Gbx.LZO.Decompress(prevCompressedData, uncompressedData);
        }
        else
        {
            uncompressedData = await r.ReadToEndAsync(cancellationToken);
        }

        var compressedData = Gbx.LZO.Compress(uncompressedData);

        w.Write(uncompressedData.Length);
        w.Write(compressedData.Length);
        await w.WriteAsync(compressedData, cancellationToken);
    }

    /// <exception cref="ArgumentException"></exception>
    /// <exception cref="ArgumentNullException"></exception>
    /// <exception cref="NotAGbxException"></exception>
    /// <exception cref="LzoNotDefinedException"></exception>
    /// <exception cref="VersionNotSupportedException"></exception>
    /// <exception cref="TextFormatNotSupportedException"></exception>
    [Zomp.SyncMethodGenerator.CreateSyncVersion]
    public static async Task DecompressAsync(Stream input, Stream output, CancellationToken cancellationToken)
    {
        _ = input ?? throw new ArgumentNullException(nameof(input));
        _ = output ?? throw new ArgumentNullException(nameof(output));

        if (Gbx.LZO is null)
        {
            throw new LzoNotDefinedException();
        }

        using var r = new GbxReader(input);
        using var w = new GbxWriter(output);

        var version = CopyBasicInformation(r, w);

        // Body compression type
        var compressedBody = r.ReadByte();

        if (compressedBody != 'C')
        {
            w.Write(compressedBody);
            await input.CopyToAsync(output, bufferSize: 81920, cancellationToken);
            return;
        }

        w.Write('U');

        await CopyRestOfTheHeaderAsync(version, r, w, cancellationToken);

        var uncompressedSize = r.ReadUInt32();
        GbxBodyReader.EnsureValidUncompressedSize(uncompressedSize, r.Settings);
        var compressedData = await r.ReadDataAsync(cancellationToken);

        var buffer = new byte[uncompressedSize];
        Gbx.LZO.Decompress(compressedData, buffer);
        await w.WriteAsync(buffer, cancellationToken);
    }

    /// <exception cref="ArgumentException"></exception>
    /// <exception cref="ArgumentNullException"></exception>
    /// <exception cref="NotAGbxException"></exception>
    /// <exception cref="LzoNotDefinedException"></exception>
    /// <exception cref="VersionNotSupportedException"></exception>
    /// <exception cref="TextFormatNotSupportedException"></exception>
    [Zomp.SyncMethodGenerator.CreateSyncVersion]
    public static async Task<GbxCompression> RecompressAsync(Stream input, Stream output, CancellationToken cancellationToken)
    {
        _ = input ?? throw new ArgumentNullException(nameof(input));
        _ = output ?? throw new ArgumentNullException(nameof(output));

        if (Gbx.LZO is null)
        {
            throw new LzoNotDefinedException();
        }

        using var r = new GbxReader(input);
        using var w = new GbxWriter(output);

        var version = CopyBasicInformation(r, w);

        // Body compression type
        var compressedBody = r.ReadByte();

        switch (compressedBody)
        {
            case (byte)'U':
                w.Write((byte)'C');
                break;
            case (byte)'C':
                w.Write((byte)'U');
                break;
            default:
                throw new InvalidDataException("Invalid compression type.");
        }

        await CopyRestOfTheHeaderAsync(version, r, w, cancellationToken);

        switch (compressedBody)
        {
            case (byte)'U':
                var uncompressedData = await r.ReadToEndAsync(cancellationToken);
                var compressedData = Gbx.LZO.Compress(uncompressedData);

                w.Write(uncompressedData.Length);
                w.Write(compressedData.Length);
                await w.WriteAsync(compressedData, cancellationToken);
                return GbxCompression.Compressed;
            case (byte)'C':
                var uncompressedSize = r.ReadUInt32();
                GbxBodyReader.EnsureValidUncompressedSize(uncompressedSize, r.Settings);
                compressedData = await r.ReadDataAsync(cancellationToken);
                var buffer = new byte[uncompressedSize];
                Gbx.LZO.Decompress(compressedData, buffer);
                await w.WriteAsync(buffer, cancellationToken);
                return GbxCompression.Uncompressed;
        }

        return GbxCompression.Unspecified;
    }

    private static short CopyBasicInformation(GbxReader r, GbxWriter w)
    {
        // Magic
        if (!r.ReadGbxMagic())
        {
            throw new NotAGbxException();
        }

        w.WriteGbxMagic();

        // Version
        var version = r.ReadInt16();

        if (version < 3)
        {
            throw new VersionNotSupportedException(version);
        }

        w.Write(version);

        // Format
        var format = r.ReadByte();

        if (format != 'B')
        {
            throw new TextFormatNotSupportedException();
        }

        w.Write(format);

        w.Write(r.ReadByte()); // Ref table compression

        return version;
    }

    [Zomp.SyncMethodGenerator.CreateSyncVersion]
    private static async Task CopyRestOfTheHeaderAsync(short version, GbxReader r, GbxWriter w, CancellationToken cancellationToken)
    {
        if (version >= 4)
        {
            w.Write(r.ReadByte()); // Unknown byte
        }

        w.Write(r.ReadUInt32()); // Id

        if (version >= 6)
        {
            var userData = await r.ReadDataAsync(cancellationToken);
            await w.WriteDataAsync(userData, cancellationToken); // User data
        }

        w.Write(r.ReadInt32()); // Num nodes

        var numExternalNodes = r.ReadInt32();
        w.Write(numExternalNodes);

        if (numExternalNodes <= 0)
        {
            return;
        }

        w.Write(r.ReadInt32()); // Ancestor level

        CopyFolders(r, w);

        for (var i = 0; i < numExternalNodes; i++)
        {
            var flags = r.ReadInt32();
            w.Write(flags);

            if ((flags & 4) == 0)
            {
                w.Write(r.ReadString()); // File name
            }
            else
            {
                w.Write(r.ReadInt32()); // Resource index
            }

            w.Write(r.ReadInt32()); // Node index

            if (version >= 5)
            {
                w.Write(r.ReadBoolean()); // Use file
            }

            if ((flags & 4) == 0)
            {
                w.Write(r.ReadInt32()); // Folder index
            }
        }

        // Every folder is directly followed by its subfolders, so counting the remaining ones is enough. Recursion could overflow the stack.
        static void CopyFolders(GbxReader r, GbxWriter w)
        {
            var remainingFolders = (long)CopySubFolderCount(r, w);

            while (remainingFolders > 0)
            {
                w.Write(r.ReadString()); // name
                remainingFolders += CopySubFolderCount(r, w) - 1;
            }
        }

        static int CopySubFolderCount(GbxReader r, GbxWriter w)
        {
            var numSubFolders = r.ReadInt32();
            w.Write(numSubFolders);

            return Math.Max(numSubFolders, 0);
        }
    }
}
