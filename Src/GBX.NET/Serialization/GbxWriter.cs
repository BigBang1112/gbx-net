using System.Numerics;
using System.Text;
using System.Net;
using System.Net.Sockets;
using System.Xml;
using GBX.NET.Managers;
using System.Runtime.InteropServices;
using System.Runtime.CompilerServices;
using GBX.NET.Components;
using System.Collections.Immutable;
using Microsoft.Extensions.Logging;

#if NET6_0_OR_GREATER
using System.Buffers;
#endif

namespace GBX.NET.Serialization;

/// <summary>
/// A binary/text writer specialized for Gbx.
/// </summary>
public partial interface IGbxWriter : IDisposable
{
    Stream BaseStream { get; }
    SerializationMode Mode { get; }
    GbxFormat Format { get; }

    void Write(byte value);
    void Write(sbyte value);
    void Write(short value);
    void Write(ushort value);
    void Write(int value);
    void Write(uint value);
    void Write(long value);
    void Write(ulong value);
    void Write(float value);
    void Close();

    void WriteFormat(GbxFormat format);
    void WriteHexInt32(int value);
    void WriteHexUInt32(uint value);
    void WriteDataInt32(int value);
    void WriteDataUInt32(uint value);
    void WriteDataInt64(long value);
    void WriteDataUInt64(ulong value);
    void Write(bool value);
    void Write(bool value, bool asByte);
    void Write(bool value, BoolType type);
    void Write(string? value);
    void Write(string? value, StringLengthPrefix lengthPrefix);
    void WriteGbxMagic();
    void WriteBigInt(BigInteger value, int byteLength);
    void WriteInt128(Int128 value);
    void WriteUInt128(UInt128 value);
    void WriteUInt256(UInt256 value);
    void WriteChecksum128(Checksum128 value);
    void WriteChecksum256(Checksum256 value);
    void Write(Int2 value);
    void Write(Int3 value);
    void Write(Int4 value);
    void Write(Byte3 value);
    void Write(Vec2 value);
    void Write(Vec3 value);
    void WriteVec3Unit2(Vec3 value);
    void WriteVec3_4(Vec3 value);
    void WriteVec3_6(Vec3 value);
    void WriteVec3_9(Vec3 value);
    void WriteVec3_10b(Vec3 value);
    void WriteVec3Unit4(Vec3 value);
    void WriteQuat6(Quat value);
    void Write(Vec4 value);
    void Write(BoxAligned value);
    void Write(BoxInt3 value);
    void Write(Color value);
    void Write(Iso3 value);
    void Write(Iso4 value);
    void Write(Mat3 value);
    void Write(Mat4 value);
    void Write(Quat value);
    void Write(Rect value);
    void Write(TransQuat value);
    void Write(Id value);
    void WriteIdAsString(string? value);
    void Write(Ident? value);
    void Write(PackDesc? value);
    void WriteNodeRef<T>(T? value) where T : IClass;
    [IgnoreForCodeGeneration] void WriteNodeRef(IClass? value);
    [IgnoreForCodeGeneration] void WriteNodeRef(NodeRef? nodeRef);
    void WriteNode<T>(T? value) where T : IClass;
    void WriteMetaRef<T>(T? value) where T : IClass;
    void Write(TimeInt32 value);
    void WriteTimeInt32Nullable(TimeInt32? value);
    void Write(TimeSingle value);
    void WriteTimeSingleNullable(TimeSingle? value);
    void WriteTimeOfDay(TimeSpan? value);
    void WriteFileTime(DateTime? value);
    void WriteSystemTime(DateTime? value);
    void WriteUnixTime(DateTimeOffset? value);
    /// <summary>Writes an IPv4 address as a UInt32, with the first address octet in the most significant byte. Null writes 0.0.0.0.</summary>
    void WriteIPv4(IPAddress? value);
    void WriteSmallLen(int value);
    void WriteSmallString(string? value);
    void WriteMarker(string value);
    void WriteZlibData(ZlibData? value, IReadableWritable? readableWritable, int version = 0);
    void WriteZlibData(ZlibData? value, IWritable? writable, int version = 0);
    void WriteZlibData(ZlibData? value, Action<GbxWriter> action);
    void WriteOptimizedInt(int value, int determineFrom);
    void WriteVarNat15(short value);
    void WriteWritable<T>(T? value, int version = 0) where T : IWritable?, new();
    void WriteWritable<TWritable, TNode>(TWritable? value, TNode node, int version = 0)
        where TNode : IClass
        where TWritable : IWritable<TNode>, new();
    void WriteDeprecVersion();

    void Write(byte[]? value);
    Task WriteAsync(byte[]? value, CancellationToken cancellationToken = default);
    void WriteData(byte[]? value);
    Task WriteDataAsync(byte[]? value, CancellationToken cancellationToken = default);
    void WriteData(byte[]? value, int length);

    void WriteArrayOptimizedInt(int[]? value, int? determineFrom = null, bool hasLengthPrefix = true);
    void WriteArrayOptimizedInt2(Int2[]? value, int? determineFrom = null, bool hasLengthPrefix = true);
    void WriteArrayVec3_10b(Vec3[]? value);
    void WriteArrayVec3_10b(Vec3[]? value, int length);

    void WriteArray<T>(T[]? value, bool lengthInBytes = false) where T : struct;
    void WriteArray<T>(T[]? value, int length, bool lengthInBytes = false) where T : struct;
    void WriteArray_deprec<T>(T[]? value, bool lengthInBytes = false) where T : struct;
    void WriteArray_deprec<T>(T[]? value, int length, bool lengthInBytes = false) where T : struct;
    void WriteJaggedArray<T>(T[][]? value, int? innerLength = null, int? outerLength = null) where T : struct;
    void WriteList<T>(List<T>? value, bool lengthInBytes = false) where T : struct;
    void WriteList<T>(List<T>? value, int length, bool lengthInBytes = false) where T : struct;
    void WriteList_deprec<T>(List<T>? value, bool lengthInBytes = false) where T : struct;
    void WriteList_deprec<T>(List<T>? value, int length, bool lengthInBytes = false) where T : struct;
    void WriteArrayNode<T>(T?[]? value) where T : IClass;
    void WriteArrayNodeRef<T>(T?[]? value) where T : IClass;
    void WriteArrayNodeRef<T>(T?[]? value, int length) where T : IClass;
    void WriteArrayNodeRef_deprec<T>(T?[]? value) where T : IClass;
    void WriteJaggedArrayNodeRef<T>(T?[][]? value, int? innerLength = null, int? outerLength = null) where T : IClass;
    void WriteListNodeRef<T>(List<T?>? value) where T : IClass;
    void WriteListNodeRef<T>(List<T?>? value, int length) where T : IClass;
    void WriteListNodeRef_deprec<T>(List<T?>? value) where T : IClass;
    [Obsolete("Use NodeRef<T> or NodeRefList<T> serialization overloads to preserve reference metadata.")]
    void WriteArrayExternalNodeRef<T>(External<T>[]? value) where T : CMwNod;
    [Obsolete("Use NodeRef<T> or NodeRefList<T> serialization overloads to preserve reference metadata.")]
    void WriteArrayExternalNodeRef<T>(External<T>[]? value, int length) where T : CMwNod;
    [Obsolete("Use NodeRef<T> or NodeRefList<T> serialization overloads to preserve reference metadata.")]
    void WriteArrayExternalNodeRef_deprec<T>(External<T>[]? value) where T : CMwNod;
    [Obsolete("Use NodeRef<T> or NodeRefList<T> serialization overloads to preserve reference metadata.")]
    void WriteJaggedArrayExternalNodeRef<T>(External<T>[][]? value, int? innerLength = null, int? outerLength = null) where T : CMwNod;
    [Obsolete("Use NodeRef<T> or NodeRefList<T> serialization overloads to preserve reference metadata.")]
    void WriteListExternalNodeRef<T>(List<External<T>>? value) where T : CMwNod;
    [Obsolete("Use NodeRef<T> or NodeRefList<T> serialization overloads to preserve reference metadata.")]
    void WriteListExternalNodeRef<T>(List<External<T>>? value, int length) where T : CMwNod;
    [Obsolete("Use NodeRef<T> or NodeRefList<T> serialization overloads to preserve reference metadata.")]
    void WriteListExternalNodeRef_deprec<T>(List<External<T>>? value) where T : CMwNod;

    void WriteArrayWritable<T>(T[]? value, bool byteLengthPrefix = false, int version = 0) where T : IWritable, new();
    void WriteArrayWritable<T, TNode>(T[]? value, TNode node, int length, int version = 0) where T : IWritable<TNode>, new() where TNode : IClass;
    void WriteArrayWritable<T, TNode>(T[]? value, TNode node, bool byteLengthPrefix = false, int version = 0) where T : IWritable<TNode>, new() where TNode : IClass;
    void WriteArrayWritable_deprec<T>(T[]? value, bool byteLengthPrefix = false, int version = 0) where T : IWritable, new();
    /// <summary>Writes an array of rows. A null length writes an Int32 length prefix for that dimension.</summary>
    void WriteJaggedArrayWritable<T>(T[][]? value, int? innerLength = null, int? outerLength = null, int version = 0) where T : IWritable, new();
    void WriteListWritable<T>(List<T>? value, bool byteLengthPrefix = false, int version = 0) where T : IWritable?, new();
    void WriteListWritable_deprec<T>(List<T>? value, bool byteLengthPrefix = false, int version = 0) where T : IWritable?, new();

    void WriteArrayId(string[]? value);
    void WriteArrayId(string[]? value, int length);
    void WriteArrayId_deprec(string[]? value);
    void WriteJaggedArrayId(string[][]? value, int? innerLength = null, int? outerLength = null);
    void WriteJaggedArrayString(string[][]? value, int? innerLength = null, int? outerLength = null);
    void WriteJaggedArrayIdent(Ident[][]? value, int? innerLength = null, int? outerLength = null);
    void WriteJaggedArrayPackDesc(PackDesc[][]? value, int? innerLength = null, int? outerLength = null);
    void WriteListId(List<string>? value);
    void WriteListId(List<string>? value, int length);
    void WriteListId_deprec(List<string>? value);
    [IgnoreForCodeGeneration] void WriteListId(IList<string>? value);
    [IgnoreForCodeGeneration] void WriteListId(IList<string>? value, int length);
    [IgnoreForCodeGeneration] void WriteListId_deprec(IList<string>? value);

    void WriteEncapsulated(RawData value);
    void WriteEncapsulated(Action<GbxWriter> action);
    void WriteEncapsulated(RawData? value, Action<GbxWriter> action);

    void ResetIdState();
}

/// <summary>
/// A binary/text writer specialized for Gbx.
/// </summary>
public sealed partial class GbxWriter : BinaryWriter, IGbxWriter
{
    internal const int MaxDataSize = 0x20000000; // 512 MB

    private static readonly Encoding encoding = Encoding.UTF8;

    private readonly XmlWriter? xmlWriter;
    private const int IdVersionToWrite = 3;
    private const byte DefaultPackDescVersion = 3;

    private int? idVersion;
    private Dictionary<string, int>? idDict;
    private Dictionary<object, int>? nodeDict;
    private int nextNodeIndex = 1;
    private Encapsulation? encapsulation;
    private GbxReaderWriter? rw;

    internal int? IdVersion
    {
        get => encapsulation is null ? idVersion : encapsulation.IdVersion;
        set
        {
            if (encapsulation is null)
            {
                idVersion = value;
            }
            else
            {
                encapsulation.IdVersion = value;
            }
        }
    }

    internal Dictionary<string, int> IdDict => encapsulation is null
        ? idDict ??= []
        : encapsulation.IdWriteDict;

    internal Dictionary<object, int> NodeDict => nodeDict ??= new(ExpectedNodeCount ?? 0, DeepCloneContext.ReferenceComparer.Instance);

    internal Encapsulation? Encapsulation { get => encapsulation; set => encapsulation = value; }

    internal byte PackDescVersion { get; set; } = DefaultPackDescVersion;
    internal int DeprecVersion { get; set; } = 10;

    internal int? ExpectedNodeCount { get; set; }

    public SerializationMode Mode { get; }
    public GbxFormat Format { get; private set; } = GbxFormat.Binary;

    internal bool IsRelease { get; set; } = true;

    internal GbxWriteSettings Settings { get; }
    internal ILogger? Logger => Settings.Logger;
    internal GbxRefTable? ReferenceTable { get; set; }
    private Dictionary<GbxRefTableNode, GbxRefTableNode>? importedRefs;

    public ClassIdRemapMode ClassIdRemapMode { get; set; }

    public GbxWriter(Stream output, GbxWriteSettings settings = default) : base(output, encoding, !settings.CloseStream)
    {
        Settings = settings;
        PackDescVersion = settings.PackDescVersion ?? DefaultPackDescVersion;
        ClassIdRemapMode = settings.ClassIdRemapMode ?? ClassIdRemapMode.Latest;
    }

    public GbxWriter(XmlWriter output) : base(Stream.Null, encoding)
    {
        xmlWriter = output;
        Mode = SerializationMode.Xml;
    }

    internal GbxWriter CreateBufferWriter(Stream output) => new(output, Settings with
    {
        CloseStream = false,
        PackDescVersion = PackDescVersion,
        ClassIdRemapMode = ClassIdRemapMode
    });

    internal void LoadFrom(IGbxWriter writer)
    {
        Format = writer.Format;

        if (writer is GbxWriter w)
        {
            IsRelease = w.IsRelease;
            idVersion = w.idVersion;
            idDict = w.idDict;
            nodeDict = w.nodeDict;
            nextNodeIndex = w.nextNodeIndex;
            encapsulation = w.encapsulation;
            PackDescVersion = w.PackDescVersion;
            DeprecVersion = w.DeprecVersion;
            ClassIdRemapMode = w.ClassIdRemapMode;

            ExpectedNodeCount = w.ExpectedNodeCount;
            ReferenceTable = w.ReferenceTable;
            importedRefs = w.importedRefs;
        }
    }

    public void WriteGbxMagic()
    {
        switch (Mode)
        {
            case SerializationMode.Gbx:
                Write((byte)'G');
                Write((byte)'B');
                Write((byte)'X');
                break;
            case SerializationMode.Xml:
                xmlWriter?.WriteElementString("Magic", "GBX");
                break;
            default:
                throw new SerializationModeNotSupportedException(Mode);
        }
    }

    public void WriteFormat(GbxFormat format)
    {
        Write((byte)format);
        Format = format;
    }

    /// <summary>
    /// Writes a boolean to this stream. An integer is written to the stream with the value 0 representing false or the value 1 representing true.
    /// </summary>
    /// <param name="value"></param>
    public override void Write(bool value)
    {
        Write(value, asByte: false);
    }

    public void Write(bool value, bool asByte)
    {
        if (asByte)
        {
            base.Write(value);
        }
        else
        {
            Write(Convert.ToInt32(value));
        }
    }

    public void Write(bool value, BoolType type)
    {
        switch (type)
        {
            case BoolType.Int32:
                Write(value);
                return;
            case BoolType.Byte:
                Write(value, asByte: true);
                return;
            case BoolType.Text:
                Write(value ? "True\r\n" : "False\r\n");
                return;
            default:
                throw new ArgumentException("Invalid boolean type.", nameof(type));
        }
    }

    public void Write(string? value, StringLengthPrefix lengthPrefix)
    {
        switch (lengthPrefix)
        {
            case StringLengthPrefix.Byte:

                if (value is null || value == string.Empty)
                {
                    Write((byte)0);
                    return;
                }

                if (value.Length > 255)
                {
                    throw new LengthLimitException(value.Length);
                }

#if NET6_0_OR_GREATER
                Span<byte> buffer = stackalloc byte[1024];

                var actualByteCount = encoding.GetBytes(value, buffer.Slice(1));

                if (actualByteCount > 255)
                {
                    throw new LengthLimitException(actualByteCount);
                }

                buffer[0] = (byte)actualByteCount;

                OutStream.Write(buffer.Slice(0, actualByteCount + 1));
#else
                var bytes = encoding.GetBytes(value);

                if (bytes.Length > 255)
                {
                    throw new LengthLimitException(bytes.Length);
                }

                Write((byte)bytes.Length);
                Write(bytes);
#endif

                return;
            case StringLengthPrefix.Int32:

                if (string.IsNullOrEmpty(value))
                {
                    Write(0);
                    return;
                }

                var length = encoding.GetByteCount(value);

                EnsureValidLength(length);

                Write(length);

                if (length == 0)
                {
                    return;
                }

#if NET6_0_OR_GREATER
                if (length < 128)
                {
                    buffer = stackalloc byte[127];
                    actualByteCount = encoding.GetBytes(value, buffer);
                    OutStream.Write(buffer[..actualByteCount]);
                    return;
                }

                if (length < ushort.MaxValue)
                {
                    var rented = ArrayPool<byte>.Shared.Rent(value.Length * 3); // max expansion: each char -> 3 bytes
                    actualByteCount = encoding.GetBytes(value, rented);
                    OutStream.Write(rented, 0, actualByteCount);
                    ArrayPool<byte>.Shared.Return(rented);
                    return;
                }
#endif

                Write(encoding.GetBytes(value));

                return;
            case StringLengthPrefix.None:
                if (value is null)
                {
                    return;
                }

                // TODO: Optimize
                Write(encoding.GetBytes(value));

                return;
            default:
                throw new ArgumentException("Invalid length prefix.", nameof(lengthPrefix));
        }
    }

    public override void Write(string? value)
    {
        Write(value, StringLengthPrefix.Int32);
    }

    public void WriteHexInt32(int value)
    {
        switch (Mode)
        {
            case SerializationMode.Gbx:
                Write(value);
                break;
            default:
                throw new SerializationModeNotSupportedException(Mode);
        }
    }

    public void WriteHexUInt32(uint value)
    {
        switch (Mode)
        {
            case SerializationMode.Gbx:
                Write(value);
                break;
            default:
                throw new SerializationModeNotSupportedException(Mode);
        }
    }

    public void WriteDataInt32(int value)
    {
        switch (Mode)
        {
            case SerializationMode.Gbx:
                Write(value);
                break;
            default:
                throw new SerializationModeNotSupportedException(Mode);
        }
    }

    public void WriteDataUInt32(uint value)
    {
        switch (Mode)
        {
            case SerializationMode.Gbx:
                Write(value);
                break;
            default:
                throw new SerializationModeNotSupportedException(Mode);
        }
    }

    public void WriteDataInt64(long value)
    {
        switch (Mode)
        {
            case SerializationMode.Gbx:
                Write(value);
                break;
            default:
                throw new SerializationModeNotSupportedException(Mode);
        }
    }

    public void WriteDataUInt64(ulong value)
    {
        switch (Mode)
        {
            case SerializationMode.Gbx:
                Write(value);
                break;
            default:
                throw new SerializationModeNotSupportedException(Mode);
        }
    }

    public void WriteBigInt(BigInteger value, int byteLength)
    {
        var bytes = value.ToByteArray();

        if (bytes.Length == byteLength)
        {
            // No padding necessary
            Write(bytes);
            return;
        }

        if (bytes.Length > byteLength)
        {
            throw new ArgumentException($"Value too large to fit in {byteLength} bytes");
        }

        // Pad with leading zeros (edit dec23: wtf why allocate array)
        var paddedBytes = new byte[byteLength];
        Array.Copy(bytes, 0, paddedBytes, byteLength - bytes.Length, bytes.Length);

        Write(paddedBytes);
    }

    public void WriteInt128(Int128 value)
    {
#if NET8_0_OR_GREATER
        Span<byte> dest = stackalloc byte[16];
        _ = ((IBinaryInteger<Int128>)value).TryWriteLittleEndian(dest, out var _);
        Write(dest);
#else
        Write(value.Low);
        Write(value.High);
#endif
    }

    public void WriteUInt128(UInt128 value)
    {
#if NET8_0_OR_GREATER
        Span<byte> dest = stackalloc byte[16];
        _ = ((IBinaryInteger<UInt128>)value).TryWriteLittleEndian(dest, out var _);
        Write(dest);
#else
        Write(value.Low);
        Write(value.High);
#endif
    }

    public void WriteUInt256(UInt256 value)
    {
#if NET5_0_OR_GREATER
        Span<byte> dest = stackalloc byte[32];
        value.WriteLittleEndian(dest);
        Write(dest);
#else
        WriteUInt128(value.Low);
        WriteUInt128(value.High);
#endif
    }

    public void WriteChecksum128(Checksum128 value)
    {
#if NET8_0_OR_GREATER
        Span<byte> dest = stackalloc byte[16];
        value.WriteLittleEndian(dest);
        Write(dest);
#else
        Write(value.Low);
        Write(value.High);
#endif
    }

    public void WriteChecksum256(Checksum256 value)
    {
#if NET5_0_OR_GREATER
        Span<byte> dest = stackalloc byte[32];
        value.WriteLittleEndian(dest);
        Write(dest);
#else
        WriteChecksum128(value.Low);
        WriteChecksum128(value.High);
#endif
    }

    public void Write(Int2 value)
    {
        Write(value.X);
        Write(value.Y);
    }

    public void Write(Int3 value)
    {
        Write(value.X);
        Write(value.Y);
        Write(value.Z);
    }

    public void Write(Int4 value)
    {
        Write(value.X);
        Write(value.Y);
        Write(value.Z);
        Write(value.W);
    }

    public void Write(Byte3 value)
    {
        Write(value.X);
        Write(value.Y);
        Write(value.Z);
    }

    public void Write(Vec2 value)
    {
        Write(value.X);
        Write(value.Y);
    }

    public void Write(Vec3 value)
    {
        Write(value.X);
        Write(value.Y);
        Write(value.Z);
    }

    public void WriteVec3Unit2(Vec3 value)
    {
#if NETSTANDARD2_1_OR_GREATER || NET5_0_OR_GREATER
        // Ensure Z is clamped to [-1, 1] to avoid NaN from Asin
        var pitch = MathF.Asin(Math.Clamp(value.Z, -1f, 1f));
        var heading = MathF.Atan2(value.Y, value.X);

        // Map radians back to the 8-bit scale and clamp to sbyte boundaries.
        var headingEncoded = (sbyte)Math.Clamp(MathF.Round(heading / MathF.PI * sbyte.MaxValue), sbyte.MinValue, sbyte.MaxValue);
        var pitchEncoded = (sbyte)Math.Clamp(MathF.Round(pitch / (MathF.PI / 2) * sbyte.MaxValue), sbyte.MinValue, sbyte.MaxValue);

        // Write as byte to match the ReadByte() signature used in ReadVec3Unit2
        Write(unchecked((byte)headingEncoded));
        Write(unchecked((byte)pitchEncoded));
#else
        var pitch = Math.Asin(Math.Max(-1.0, Math.Min(1.0, value.Z)));
        var heading = Math.Atan2(value.Y, value.X);

        var headingEncoded = (sbyte)Math.Max(sbyte.MinValue, Math.Min(sbyte.MaxValue, Math.Round(heading / Math.PI * sbyte.MaxValue)));
        var pitchEncoded = (sbyte)Math.Max(sbyte.MinValue, Math.Min(sbyte.MaxValue, Math.Round(pitch / (Math.PI / 2) * sbyte.MaxValue)));

        Write(unchecked((byte)headingEncoded));
        Write(unchecked((byte)pitchEncoded));
#endif
    }

    public void WriteVec3_4(Vec3 value)
    {
#if NETSTANDARD2_1_OR_GREATER || NET5_0_OR_GREATER
        var mag = MathF.Sqrt(value.X * value.X + value.Y * value.Y + value.Z * value.Z);

        if (mag < 1e-5f)
        {
            Write(short.MinValue);
            WriteVec3Unit2(new Vec3(1, 0, 0)); // Default unit vector to prevent undefined behavior
        }
        else
        {
            var mag16 = (short)Math.Clamp(MathF.Round(MathF.Log(mag) * 1000f), short.MinValue, short.MaxValue);
            Write(mag16);
            WriteVec3Unit2(new Vec3(value.X / mag, value.Y / mag, value.Z / mag));
        }
#else
        var mag = Math.Sqrt(value.X * value.X + value.Y * value.Y + value.Z * value.Z);

        if (mag < 1e-5)
        {
            Write(short.MinValue);
            WriteVec3Unit2(new Vec3(1, 0, 0)); 
        }
        else
        {
            var mag16 = (short)Math.Max(short.MinValue, Math.Min(short.MaxValue, Math.Round(Math.Log(mag) * 1000.0)));
            Write(mag16);
            WriteVec3Unit2(new Vec3((float)(value.X / mag), (float)(value.Y / mag), (float)(value.Z / mag)));
        }
#endif
    }

    public void WriteVec3_6(Vec3 value)
    {
#if NETSTANDARD2_1_OR_GREATER || NET5_0_OR_GREATER
        Span<byte> buffer = stackalloc byte[6];

        BitConverter.TryWriteBytes(buffer.Slice(0, 2), (Half)value.X);
        BitConverter.TryWriteBytes(buffer.Slice(2, 2), (Half)value.Y);
        BitConverter.TryWriteBytes(buffer.Slice(4, 2), (Half)value.Z);

        BaseStream.Write(buffer);
#else
        var x = HalfUtility.FloatToHalf(value.X);
        var y = HalfUtility.FloatToHalf(value.Y);
        var z = HalfUtility.FloatToHalf(value.Z);

        var buffer = new byte[6];
        buffer[0] = (byte)(x & 0xFF);
        buffer[1] = (byte)(x >> 8);
        buffer[2] = (byte)(y & 0xFF);
        buffer[3] = (byte)(y >> 8);
        buffer[4] = (byte)(z & 0xFF);
        buffer[5] = (byte)(z >> 8);

        BaseStream.Write(buffer, 0, 6);
#endif
    }

    public void WriteVec3_9(Vec3 value)
    {
        // Reverse: val = ((encoded - 0x800000) * 0.002f)
        // encoded = (val / 0.002f) + 0x800000
        static int Encode(float v) => (int)AdditionalMath.Clamp((int)Math.Round(v / 0.002f) + 0x800000, 0, 0xFFFFFF);

        var ix = Encode(value.X);
        var iy = Encode(value.Y);
        var iz = Encode(value.Z);

#if NETSTANDARD2_1_OR_GREATER || NET5_0_OR_GREATER
        Span<byte> buffer = stackalloc byte[9];
#else
        var buffer = new byte[9];
#endif

        // Note: The byte order is specifically unaligned: [16-23], [0-7], [8-15]
        buffer[0] = (byte)(ix >> 16);
        buffer[1] = (byte)(ix);
        buffer[2] = (byte)(ix >> 8);

        buffer[3] = (byte)(iy >> 16);
        buffer[4] = (byte)(iy);
        buffer[5] = (byte)(iy >> 8);

        buffer[6] = (byte)(iz >> 16);
        buffer[7] = (byte)(iz);
        buffer[8] = (byte)(iz >> 8);

#if NETSTANDARD2_1_OR_GREATER || NET5_0_OR_GREATER
        BaseStream.Write(buffer);
#else
        Write(buffer);
#endif
    }

    public void WriteVec3_10b(Vec3 value)
    {
#if NETSTANDARD2_1_OR_GREATER || NET5_0_OR_GREATER
        var x = (int)MathF.Round(MathF.Max(-1f, MathF.Min(1f, value.X)) * 511f);
        var y = (int)MathF.Round(MathF.Max(-1f, MathF.Min(1f, value.Y)) * 511f);
        var z = (int)MathF.Round(MathF.Max(-1f, MathF.Min(1f, value.Z)) * 511f);
#else
        var x = (int)Math.Round(Math.Max(-1f, Math.Min(1f, value.X)) * 511f);
        var y = (int)Math.Round(Math.Max(-1f, Math.Min(1f, value.Y)) * 511f);
        var z = (int)Math.Round(Math.Max(-1f, Math.Min(1f, value.Z)) * 511f);
#endif

        x &= 0x3FF;
        y &= 0x3FF;
        z &= 0x3FF;

        Write((z << 20) | (y << 10) | x);
    }

    public void WriteVec3Unit4(Vec3 value)
    {
#if NETSTANDARD2_1_OR_GREATER || NET5_0_OR_GREATER
        Write((short)(MathF.Atan2(value.Y, value.X) * short.MaxValue / MathF.PI));
        Write((short)(MathF.Asin(value.Z) * short.MaxValue / (MathF.PI / 2)));
#else
        Write((short)(Math.Atan2(value.Y, value.X) * short.MaxValue / Math.PI));
        Write((short)(Math.Asin(value.Z) * short.MaxValue / (Math.PI / 2)));
#endif
    }

    public void WriteQuat6(Quat value)
    {
#if NETSTANDARD2_1_OR_GREATER || NET5_0_OR_GREATER
        var w = Math.Clamp(value.W, -1f, 1f);
        var angle = MathF.Acos(w);
        var sinAngle = MathF.Sin(angle);

        // Avoid division by zero if there is no rotation
        var axis = MathF.Abs(sinAngle) > 1e-5f
            ? new Vec3(value.X / sinAngle, value.Y / sinAngle, value.Z / sinAngle)
            : new Vec3(1, 0, 0);

        Write((ushort)Math.Clamp(MathF.Round(angle / MathF.PI * ushort.MaxValue), 0, ushort.MaxValue));
        WriteVec3Unit4(axis);
#else
        var w = Math.Max(-1.0, Math.Min(1.0, value.W));
        var angle = Math.Acos(w);
        var sinAngle = Math.Sin(angle);

        var axis = Math.Abs(sinAngle) > 1e-5
            ? new Vec3((float)(value.X / sinAngle), (float)(value.Y / sinAngle), (float)(value.Z / sinAngle))
            : new Vec3(1, 0, 0);

        Write((ushort)Math.Max(0, Math.Min(ushort.MaxValue, Math.Round(angle / Math.PI * ushort.MaxValue))));
        WriteVec3Unit4(axis);
#endif
    }

    public void Write(Vec4 value)
    {
        Write(value.X);
        Write(value.Y);
        Write(value.Z);
        Write(value.W);
    }

    public void Write(BoxAligned value)
    {
        Write(value.X);
        Write(value.Y);
        Write(value.Z);
        Write(value.X2);
        Write(value.Y2);
        Write(value.Z2);
    }

    public void Write(BoxInt3 value)
    {
        Write(value.X);
        Write(value.Y);
        Write(value.Z);
        Write(value.X2);
        Write(value.Y2);
        Write(value.Z2);
    }

    public void Write(Color value)
    {
        Write(value.R);
        Write(value.G);
        Write(value.B);
        Write(value.A);
    }

    public void Write(Iso3 value)
    {
        Write(value.XX);
        Write(value.XY);
        Write(value.YX);
        Write(value.YY);
        Write(value.TX);
        Write(value.TY);
    }

    public void Write(Iso4 value)
    {
        Write(value.XX);
        Write(value.XY);
        Write(value.XZ);
        Write(value.YX);
        Write(value.YY);
        Write(value.YZ);
        Write(value.ZX);
        Write(value.ZY);
        Write(value.ZZ);
        Write(value.TX);
        Write(value.TY);
        Write(value.TZ);
    }

    public void Write(Mat3 value)
    {
        Write(value.XX);
        Write(value.XY);
        Write(value.XZ);
        Write(value.YX);
        Write(value.YY);
        Write(value.YZ);
        Write(value.ZX);
        Write(value.ZY);
        Write(value.ZZ);
    }

    public void Write(Mat4 value)
    {
        Write(value.XX);
        Write(value.XY);
        Write(value.XZ);
        Write(value.XW);
        Write(value.YX);
        Write(value.YY);
        Write(value.YZ);
        Write(value.YW);
        Write(value.ZX);
        Write(value.ZY);
        Write(value.ZZ);
        Write(value.ZW);
        Write(value.WX);
        Write(value.WY);
        Write(value.WZ);
        Write(value.WW);
    }

    public void Write(Quat value)
    {
        Write(value.X);
        Write(value.Y);
        Write(value.Z);
        Write(value.W);
    }

    public void Write(Rect value)
    {
        Write(value.X);
        Write(value.Y);
        Write(value.X2);
        Write(value.Y2);
    }

    public void Write(TransQuat value)
    {
        Write(value.TX);
        Write(value.TY);
        Write(value.TZ);
        Write(value.X);
        Write(value.Y);
        Write(value.Z);
        Write(value.W);
    }

    public void Write(Id value)
    {
        WriteIdVersionIfNotWritten();
        WriteIdWithoutVersion(value);
    }

    public void WriteIdAsString(string? value)
    {
        WriteIdVersionIfNotWritten();
        WriteIdAsStringWithoutVersion(value);
    }

    private void WriteIdVersionIfNotWritten()
    {
        if (IdVersion is null)
        {
            IdVersion = IdVersionToWrite;
            Write(IdVersion.Value);
        }
    }

    private void WriteIdWithoutVersion(Id value)
    {
        if (value.Number.HasValue)
        {
            Write(value.Number.Value);
            return;
        }

        WriteIdAsStringWithoutVersion(value.String);
    }

    private void WriteIdAsStringWithoutVersion(string? value)
    {
        if (value is null or "")
        {
            Write(0xFFFFFFFF);
            return;
        }

        if (IdDict.TryGetValue(value, out var index))
        {
            Write(index + 1 + 0x40000000);
            return;
        }

        Write(0x40000000);
        Write(value);

        IdDict.Add(value, IdDict.Count);
    }

    public void Write(Ident? value)
    {
        if (value is null)
        {
            WriteIdVersionIfNotWritten();
            Write(0xFFFFFFFF);
            Write(0xFFFFFFFF);
            Write(0xFFFFFFFF);
            return;
        }

        WriteIdAsString(value.Id);
        WriteIdWithoutVersion(value.Collection);
        WriteIdAsStringWithoutVersion(value.Author);
    }

    public void Write(PackDesc? value)
    {
        Write(PackDescVersion);

        if (PackDescVersion >= 3)
        {
            WriteChecksum256(value?.Checksum ?? default);
        }

        Write(value?.FilePath);

        if ((value?.FilePath.Length > 0 && PackDescVersion >= 1) || PackDescVersion >= 3)
        {
            Write(value?.LocatorUrl);
        }
    }

    public void WriteNodeRef<T>(T? value) where T : IClass
    {
        WriteNodeRef((IClass?)value);
    }

    [IgnoreForCodeGeneration]
    public void WriteNodeRef(IClass? value)
    {
        var reference = new NodeRef<CMwNod>();
        if (value is CMwNod node)
            reference.Node = node;
        else if (value is not null)
            throw new NotSupportedException("Node references require a CMwNod target.");
        WriteNodeRef(reference);
    }

    public void WriteNode<T>(T? value) where T : IClass
    {
        if (value is null)
        {
            Write(-1);
            return;
        }

        WriteNodeContent(value);
    }

    private void WriteNodeContent(IClass node)
    {
        // Nodes can be nested deeper than what the current stack is able to write
        RuntimeHelpers.EnsureSufficientExecutionStack();

        rw ??= new GbxReaderWriter(this);

        using var _ = Logger?.BeginScope("{ClassName}", ClassManager.GetName(node.GetType()));

        node.ReadWrite(rw);
    }

    public void WriteMetaRef<T>(T? value) where T : IClass
    {
        if (value is null)
        {
            WriteHexInt32(-1);
            return;
        }

        if (value is not CMwNod nod) throw new NotSupportedException("Meta references require a CMwNod target.");
        var classId = nod.GetId();

        if (!value.IsWriteSupported)
        {
            throw new ClassWriteNotSupportedException(classId);
        }

        WriteClassId(classId, ClassIdLocation.MetaRef);

        WriteNodeContent(value);
    }

    public void Write(TimeInt32 value)
    {
        Write(value.TotalMilliseconds);
    }

    public void WriteTimeInt32Nullable(TimeInt32? value)
    {
        Write(value.HasValue ? value.Value.TotalMilliseconds : -1);
    }

    public void Write(TimeSingle value)
    {
        Write(value.TotalSeconds);
    }

    public void WriteTimeSingleNullable(TimeSingle? value)
    {
        Write(value.HasValue ? value.Value.TotalSeconds : -1);
    }

    public void WriteTimeOfDay(TimeSpan? value)
    {
        if (value is null)
        {
            Write(-1);
            return;
        }

        var maxTime = TimeSpan.FromDays(1) - TimeSpan.FromSeconds(1);
        var maxSecs = maxTime.TotalSeconds;
        var secs = value.Value.TotalSeconds % maxTime.TotalSeconds;

        Write(Convert.ToInt32(secs / maxSecs * ushort.MaxValue));
    }

    public void WriteFileTime(DateTime? value)
    {
        if (value is null)
        {
            Write(0L);
            return;
        }

        Write(value.Value.ToFileTimeUtc());
    }

    public void WriteSystemTime(DateTime? value)
    {
        if (value is null || value == DateTime.MinValue)
        {
            Write(0UL);
            return;
        }

        var v = value.Value;

        var year = (ulong)v.Year;
        var month = (ulong)v.Month;
        var dayOfWeek = (ulong)v.DayOfWeek;
        var day = (ulong)v.Day;
        var hour = (ulong)v.Hour;
        var minute = (ulong)v.Minute;
        var second = (ulong)v.Second;
        var millisecond = (ulong)v.Millisecond;

        var data = year |
            (month << 16) |
            (dayOfWeek << 20) |
            (day << 23) |
            (hour << 32) |
            (minute << 37) |
            (second << 43) |
            (millisecond << 49);

        Write(data);
    }

    public void WriteUnixTime(DateTimeOffset? value)
    {
        Write(value is null ? uint.MaxValue : (uint)value.Value.ToUnixTimeSeconds());
    }

    /// <inheritdoc cref="IGbxWriter.WriteIPv4"/>
    public void WriteIPv4(IPAddress? value)
    {
        if (value is null)
        {
            Write(0u);
            return;
        }

        if (value.AddressFamily != AddressFamily.InterNetwork)
        {
            throw new ArgumentException("Only IPv4 addresses can be serialized as a UInt32.", nameof(value));
        }

        var bytes = value.GetAddressBytes();
        Write(((uint)bytes[0] << 24) | ((uint)bytes[1] << 16) | ((uint)bytes[2] << 8) | bytes[3]);
    }

    public void WriteSmallLen(int value)
    {
        if (value < 128)
        {
            Write((byte)value);
            return;
        }

        Write((byte)(value | 0x80));
        Write((ushort)(value >> 7));
    }

    public void WriteSmallString(string? value)
    {
        if (value is null)
        {
            WriteSmallLen(0);
            return;
        }

        WriteSmallLen(encoding.GetByteCount(value));
        Write(value, StringLengthPrefix.None);
    }

    public void WriteMarker(string value)
    {
        Write(value, StringLengthPrefix.None);
    }

    internal void WriteTransform(Vec3 pos, Quat rotation, float speed, Vec3 velocity)
    {
        Write(pos);

#if NETSTANDARD2_1_OR_GREATER || NET5_0_OR_GREATER
        // Clamp W to [-1, 1] to prevent NaN from Acos
        var w = Math.Clamp(rotation.W, -1f, 1f);
        var angle = MathF.Acos(w);

        var sinAngle = MathF.Sin(angle);
        var axisPitch = 0f;
        var axisHeading = 0f;

        // Avoid division by zero if there's no rotation (Identity Quat)
        if (MathF.Abs(sinAngle) > 1e-5f)
        {
            var uz = Math.Clamp(rotation.Z / sinAngle, -1f, 1f);
            axisPitch = MathF.Asin(uz);
            axisHeading = MathF.Atan2(rotation.Y / sinAngle, rotation.X / sinAngle);
        }

        Write((ushort)Math.Clamp(MathF.Round(angle / MathF.PI * ushort.MaxValue), 0, ushort.MaxValue));
        Write((short)Math.Clamp(MathF.Round(axisHeading / MathF.PI * short.MaxValue), short.MinValue, short.MaxValue));
        Write((short)Math.Clamp(MathF.Round(axisPitch / (MathF.PI / 2) * short.MaxValue), short.MinValue, short.MaxValue));

        // -- SPEED --
        if (speed <= 0f)
        {
            Write(short.MinValue);
        }
        else
        {
            Write((short)Math.Clamp(MathF.Round(MathF.Log(speed) * 1000f), short.MinValue, short.MaxValue));
        }

        // -- VELOCITY --
        var velPitch = 0f;
        var velHeading = 0f;
        var velLength = MathF.Sqrt(velocity.X * velocity.X + velocity.Y * velocity.Y + velocity.Z * velocity.Z);

        if (velLength > 1e-5f)
        {
            var vz = Math.Clamp(velocity.Z / velLength, -1f, 1f);
            velPitch = MathF.Asin(vz);
            velHeading = MathF.Atan2(velocity.Y / velLength, velocity.X / velLength);
        }

        Write((sbyte)Math.Clamp(MathF.Round(velHeading / MathF.PI * sbyte.MaxValue), sbyte.MinValue, sbyte.MaxValue));
        Write((sbyte)Math.Clamp(MathF.Round(velPitch / (MathF.PI / 2) * sbyte.MaxValue), sbyte.MinValue, sbyte.MaxValue));

#else

        var w = Math.Max(-1.0, Math.Min(1.0, rotation.W));
        var angle = Math.Acos(w);

        var sinAngle = Math.Sin(angle);
        var axisPitch = 0.0;
        var axisHeading = 0.0;

        if (Math.Abs(sinAngle) > 1e-5)
        {
            var uz = Math.Max(-1.0, Math.Min(1.0, rotation.Z / sinAngle));
            axisPitch = Math.Asin(uz);
            axisHeading = Math.Atan2(rotation.Y / sinAngle, rotation.X / sinAngle);
        }

        Write((ushort)Math.Max(0, Math.Min(ushort.MaxValue, Math.Round(angle / Math.PI * ushort.MaxValue))));
        Write((short)Math.Max(short.MinValue, Math.Min(short.MaxValue, Math.Round(axisHeading / Math.PI * short.MaxValue))));
        Write((short)Math.Max(short.MinValue, Math.Min(short.MaxValue, Math.Round(axisPitch / (Math.PI / 2) * short.MaxValue))));

        if (speed <= 0) 
        {
            Write(short.MinValue);
        }
        else 
        {
            Write((short)Math.Max(short.MinValue, Math.Min(short.MaxValue, Math.Round(Math.Log(speed) * 1000.0))));
        }

        var velPitch = 0.0;
        var velHeading = 0.0;
        var velLength = Math.Sqrt(velocity.X * velocity.X + velocity.Y * velocity.Y + velocity.Z * velocity.Z);

        if (velLength > 1e-5)
        {
            var vz = Math.Max(-1.0, Math.Min(1.0, velocity.Z / velLength));
            velPitch = Math.Asin(vz);
            velHeading = Math.Atan2(velocity.Y / velLength, velocity.X / velLength);
        }

        Write((sbyte)Math.Max(sbyte.MinValue, Math.Min(sbyte.MaxValue, Math.Round(velHeading / Math.PI * sbyte.MaxValue))));
        Write((sbyte)Math.Max(sbyte.MinValue, Math.Min(sbyte.MaxValue, Math.Round(velPitch / (Math.PI / 2) * sbyte.MaxValue))));
#endif
    }

    public void WriteZlibData(ZlibData? value, IReadableWritable? readableWritable, int version = 0)
    {
        if (value?.Parsed == false)
        {
            Write(value.UncompressedSize);
            WriteData(value.Data);
            return;
        }

        if (readableWritable is null)
        {
            throw new ArgumentNullException(nameof(readableWritable), "Archive cannot be null if zlib data was parsed.");
        }

        using var uncompressedStream = new MemoryStream();
        using var writer = CreateBufferWriter(uncompressedStream);

        using var rwBuffer = new GbxReaderWriter(writer);
        readableWritable.ReadWrite(rwBuffer, version);
        writer.Flush();

        uncompressedStream.Position = 0;
        using var compressedStream = new MemoryStream();
        Gbx.ZLib.Compress(uncompressedStream, compressedStream);
        Write((int)uncompressedStream.Length);
        Write((int)compressedStream.Length);
        compressedStream.WriteTo(BaseStream);
    }

    public void WriteZlibData(ZlibData? value, IWritable? writable, int version = 0)
    {
        if (value?.Parsed == false)
        {
            Write(value.UncompressedSize);
            WriteData(value.Data);
            return;
        }

        if (writable is null)
        {
            throw new ArgumentNullException(nameof(writable), "Archive cannot be null if zlib data was parsed.");
        }

        using var uncompressedStream = new MemoryStream();
        using var writer = CreateBufferWriter(uncompressedStream);

        writable.Write(writer, version);
        writer.Flush();

        uncompressedStream.Position = 0;
        using var compressedStream = new MemoryStream();
        Gbx.ZLib.Compress(uncompressedStream, compressedStream);
        Write((int)uncompressedStream.Length);
        Write((int)compressedStream.Length);
        compressedStream.WriteTo(BaseStream);
    }

    public void WriteZlibData(ZlibData? value, Action<GbxWriter> action)
    {
        if (value?.Parsed == false)
        {
            Write(value.UncompressedSize);
            WriteData(value.Data);
            return;
        }

        using var uncompressedStream = new MemoryStream();
        using var writer = CreateBufferWriter(uncompressedStream);
        action(writer);
        writer.Flush();

        uncompressedStream.Position = 0;
        using var compressedStream = new MemoryStream();
        Gbx.ZLib.Compress(uncompressedStream, compressedStream);
        Write((int)uncompressedStream.Length);
        Write((int)compressedStream.Length);
        compressedStream.WriteTo(BaseStream);
    }

    public void WriteOptimizedInt(int value, int determineFrom)
    {
        switch ((uint)determineFrom)
        {
            case > ushort.MaxValue:
                Write(value);
                break;
            case > byte.MaxValue:
                Write((ushort)value);
                break;
            default:
                Write((byte)value);
                break;
        };
    }

    public void WriteVarNat15(short value)
    {
        if (value < 0x80)
        {
            // Single byte
            Write((byte)value);
            return;
        }

        // Two bytes
        Write((byte)((value & 0x7F) | 0x80));
        Write((byte)(value >> 7));
    }

#if !NET5_0_OR_GREATER
    // BinaryWriter has this method publicly since .NET 5
    internal void Write7BitEncodedInt64(long value)
    {
        var remaining = (ulong)value;

        while (remaining > 0x7F)
        {
            Write((byte)(remaining | 0x80));
            remaining >>= 7;
        }

        Write((byte)remaining);
    }
#endif

    public void WriteArrayOptimizedInt(int[]? value, int? determineFrom = null, bool hasLengthPrefix = true)
    {
        if (value is null || value.Length == 0)
        {
            if (hasLengthPrefix)
            {
                Write(0);
            }

            return;
        }

        EnsureValidLength(value.Length);

        if (hasLengthPrefix)
        {
            Write(value.Length);
        }

        switch ((uint)determineFrom.GetValueOrDefault(value.Length))
        {
            case >= ushort.MaxValue:
#if NET5_0_OR_GREATER || NETSTANDARD2_1_OR_GREATER
                Write(MemoryMarshal.Cast<int, byte>(value));
#else
                Write(MemoryMarshal.Cast<int, byte>(value).ToArray());
#endif
                break;
            case >= byte.MaxValue:
#if NET5_0_OR_GREATER || NETSTANDARD2_1_OR_GREATER
                Write(MemoryMarshal.Cast<ushort, byte>(Array.ConvertAll(value, x => (ushort)x)));
#else
                Write(MemoryMarshal.Cast<ushort, byte>(Array.ConvertAll(value, x => (ushort)x)).ToArray());
#endif
                break;
            default:
                Write(Array.ConvertAll(value, x => (byte)x));
                break;
        }
    }

    public void WriteArrayOptimizedInt2(Int2[]? value, int? determineFrom = null, bool hasLengthPrefix = true)
    {
        if (value is null || value.Length == 0)
        {
            if (hasLengthPrefix)
            {
                Write(0);
            }

            return;
        }

        EnsureValidLength(value.Length);

        if (hasLengthPrefix)
        {
            Write(value.Length);
        }

        switch ((uint)determineFrom.GetValueOrDefault(value.Length))
        {
            case >= ushort.MaxValue:
                WriteArray(value, value.Length);
                break;
            case >= byte.MaxValue:
                WriteArray(Array.ConvertAll(value, x => x.X & 0xFFFF | x.Y << 16), value.Length);
                break;
            default:
                WriteArray(Array.ConvertAll(value, x => (ushort)(x.X & 0xFF | x.Y << 8)), value.Length);
                break;
        }
    }

    public void WriteArrayVec3_10b(Vec3[]? value, int length)
    {
        EnsureValidLength(length);

        if (value is not null)
        {
            foreach (var item in value)
            {
                WriteVec3_10b(item);
            }
        }

        if (value is null || length > value.Length)
        {
            for (var i = value?.Length ?? 0; i < length; i++)
            {
                Write(0);
            }
        }
    }

    public void WriteArrayVec3_10b(Vec3[]? value)
    {
        if (value is null)
        {
            Write(0);
            return;
        }

        EnsureValidLength(value.Length);

        Write(value.Length);

        foreach (var item in value)
        {
            WriteVec3_10b(item);
        }
    }

    public void WriteWritable<T>(T? value, int version = 0) where T : IWritable?, new()
    {
        // Some structures can contain themselves
        RuntimeHelpers.EnsureSufficientExecutionStack();

        if (value is null)
        {
            new T().Write(this, version);
            return;
        }

        value.Write(this, version);
    }

    public void WriteWritable<TWritable, TNode>(TWritable? value, TNode node, int version = 0)
        where TNode : IClass
        where TWritable : IWritable<TNode>, new()
    {
        // Some structures can contain themselves
        RuntimeHelpers.EnsureSufficientExecutionStack();

        if (value is null)
        {
            new TWritable().Write(this, node, version);
            return;
        }

        value.Write(this, node, version);
    }

    public override void Write(byte[]? value)
    {
        if (value is not null)
        {
            base.Write(value);
        }
    }

    /*internal void WriteArray<T>(T[]? array, bool noPrefix = false) where T : struct
    {
        if (!noPrefix)
        {
            if (array is null)
            {
                Write(0);
                return;
            }

            Write(array.Length);
        }
        else if (array is null)
        {
            return;
        }

        if (array.Length > 0x10000000) // ~268MB
        {
            throw new LengthLimitException(array.Length);
        }

#if NET6_0_OR_GREATER || NETSTANDARD2_1_OR_GREATER
        Write(MemoryMarshal.Cast<T, byte>(array));
#else
        Write(MemoryMarshal.Cast<T, byte>(array).ToArray());
#endif
    }*/

    public void WriteDeprecVersion()
    {
        Write(DeprecVersion);
    }

    /*internal void WriteArray_deprec<T>(T[]? array, bool lengthInBytes = false) where T : struct
    {
        WriteDeprecVersion();
        WriteArray(array, lengthInBytes);
    }*/

    public void ResetIdState()
    {
        IdVersion = null;
        IdDict.Clear();
    }

    public void WriteData(byte[]? value, int length)
    {
        if (value is null)
        {
            WritePadding(length);
            return;
        }

        if (value.Length > length)
        {
            Write(value, 0, length);
            return;
        }

        Write(value);

        if (value.Length == length)
        {
            return;
        }

        WritePadding(length - value.Length);
    }

    private void WritePadding(int length)
    {
#if NET6_0_OR_GREATER
        Span<byte> padding = stackalloc byte[Math.Min(length, 1024)];
#else
        var padding = new byte[Math.Min(length, 1024)];
#endif

        while (length > padding.Length)
        {
            Write(padding);
            length -= padding.Length;
        }

#if NET6_0_OR_GREATER
        Write(padding.Slice(0, length));
#else
        Write(padding, 0, length);
#endif
    }

    [Zomp.SyncMethodGenerator.CreateSyncVersion]
    public async Task WriteDataAsync(byte[]? value, CancellationToken cancellationToken = default)
    {
        if (value is null)
        {
            Write(0);
            return;
        }

        Write(value.Length);
        await WriteAsync(value, cancellationToken);
    }

    public async Task WriteAsync(byte[]? value, CancellationToken cancellationToken = default)
    {
        var buffer = value ?? [];

#if NETSTANDARD2_0
        await BaseStream.WriteAsync(buffer, 0, buffer.Length, cancellationToken);
#else
        await BaseStream.WriteAsync(buffer, cancellationToken);
#endif
    }

    public void WriteArray<T>(T[]? value, bool lengthInBytes = false) where T : struct
    {
        if (value is null || value.Length == 0)
        {
            Write(0);
            return;
        }

        var byteLength = GetCollectionByteLength<T>(value.Length, lengthInBytes: false);

        Write(lengthInBytes ? byteLength : value.Length);
#if NET5_0_OR_GREATER || NETSTANDARD2_1_OR_GREATER
        Write(MemoryMarshal.Cast<T, byte>(value));
#else
        Write(MemoryMarshal.Cast<T, byte>(value).ToArray());
#endif
    }

    public void WriteArray<T>(T[]? value, int length, bool lengthInBytes = false) where T : struct
    {
        WriteCollection<T>(value, length, lengthInBytes);
    }

    public void WriteArray_deprec<T>(T[]? value, bool lengthInBytes = false) where T : struct
    {
        WriteDeprecVersion();
        WriteArray(value, lengthInBytes);
    }

    public void WriteArray_deprec<T>(T[]? value, int length, bool lengthInBytes = false) where T : struct
    {
        WriteDeprecVersion();
        WriteArray(value, length, lengthInBytes);
    }

    public void WriteJaggedArray<T>(T[][]? value, int? innerLength = null, int? outerLength = null) where T : struct
        => WriteJaggedArrayRows(value, innerLength, outerLength, row => WriteArray(row, row.Length));

    public void WriteList<T>(List<T>? value, bool lengthInBytes = false) where T : struct
    {
        if (value is null || value.Count == 0)
        {
            Write(0);
            return;
        }

        var byteLength = GetCollectionByteLength<T>(value.Count, lengthInBytes: false);

        Write(lengthInBytes ? byteLength : value.Count);
#if NET6_0_OR_GREATER
        Write(MemoryMarshal.Cast<T, byte>(CollectionsMarshal.AsSpan(value)));
#else
        Write(MemoryMarshal.Cast<T, byte>(value.ToArray()).ToArray());
#endif
    }

    public void WriteList<T>(List<T>? value, int length, bool lengthInBytes = false) where T : struct
    {
#if NET6_0_OR_GREATER
        WriteCollection<T>(CollectionsMarshal.AsSpan(value), length, lengthInBytes);
#else
        WriteCollection<T>(value?.ToArray(), length, lengthInBytes);
#endif
    }

    private int GetCollectionByteLength<T>(int length, bool lengthInBytes) where T : struct
    {
        EnsureValidLength(length);
        var byteLength = lengthInBytes ? length : checked(length * Unsafe.SizeOf<T>());
        EnsureValidLength(byteLength);
        return byteLength;
    }

    private void WriteCollection<T>(ReadOnlySpan<T> value, int length, bool lengthInBytes) where T : struct
    {
        var byteLength = GetCollectionByteLength<T>(length, lengthInBytes);
        var bytes = MemoryMarshal.Cast<T, byte>(value);
        var count = Math.Min(bytes.Length, byteLength);

#if NET5_0_OR_GREATER || NETSTANDARD2_1_OR_GREATER
        Write(bytes.Slice(0, count));
#else
        Write(bytes.Slice(0, count).ToArray());
#endif

        if (count < byteLength)
        {
            WritePadding(byteLength - count);
        }
    }

    public void WriteList_deprec<T>(List<T>? value, bool lengthInBytes = false) where T : struct
    {
        WriteDeprecVersion();
        WriteList(value, lengthInBytes);
    }

    public void WriteList_deprec<T>(List<T>? value, int length, bool lengthInBytes = false) where T : struct
    {
        WriteDeprecVersion();
        WriteList(value, length, lengthInBytes);
    }

    /// <summary>Writes a count followed by node bodies without reference indices or class IDs. Null entries cannot be represented.</summary>
    public void WriteArrayNode<T>(T?[]? value) where T : IClass
    {
        if (value is not null && value.Any(static item => item is null))
        {
            throw new ArgumentException("Direct node arrays cannot contain null entries.", nameof(value));
        }

        Write(value?.Length ?? 0);

        if (value is null)
        {
            return;
        }

        foreach (var item in value)
        {
            WriteNode(item);
        }
    }

    public void WriteArrayNodeRef<T>(T?[]? value) where T : IClass
    {
        if (value is null)
        {
            Write(0);
            return;
        }

        Write(value.Length);

        foreach (var item in value)
        {
            WriteNodeRef(item);
        }
    }

    public void WriteArrayNodeRef<T>(T?[]? value, int length) where T : IClass
    {
        EnsureValidLength(length);

        for (var i = 0; i < length; i++)
        {
            WriteNodeRef(value is not null && i < value.Length ? value[i] : default);
        }
    }

    public void WriteArrayNodeRef_deprec<T>(T?[]? value) where T : IClass
    {
        WriteDeprecVersion();
        WriteArrayNodeRef(value);
    }

    public void WriteJaggedArrayNodeRef<T>(T?[][]? value, int? innerLength = null, int? outerLength = null) where T : IClass
        => WriteJaggedArrayRows(value, innerLength, outerLength, row =>
        {
            foreach (var item in row)
            {
                WriteNodeRef(item);
            }
        });

    public void WriteListNodeRef<T>(List<T?>? value) where T : IClass
    {
        if (value is null)
        {
            Write(0);
            return;
        }

        Write(value.Count);

        foreach (var item in value)
        {
            WriteNodeRef(item);
        }
    }

    public void WriteListNodeRef<T>(List<T?>? value, int length) where T : IClass
    {
        EnsureValidLength(length);

        for (var i = 0; i < length; i++)
        {
            WriteNodeRef(value is not null && i < value.Count ? value[i] : default);
        }
    }

    public void WriteListNodeRef_deprec<T>(List<T?>? value) where T : IClass
    {
        WriteDeprecVersion();
        WriteListNodeRef(value);
    }

    [Obsolete("Use NodeRef<T> or NodeRefList<T> serialization overloads to preserve reference metadata.")]
    public void WriteArrayExternalNodeRef<T>(External<T>[]? value) where T : CMwNod
    {
        if (value is null)
        {
            Write(0);
            return;
        }

        Write(value.Length);

        foreach (var item in value)
        {
            WriteNodeRef(item?.ToNodeRef());
        }
    }

    [Obsolete("Use NodeRef<T> or NodeRefList<T> serialization overloads to preserve reference metadata.")]
    public void WriteArrayExternalNodeRef<T>(External<T>[]? value, int length) where T : CMwNod
    {
        EnsureValidLength(length);

        for (var i = 0; i < length; i++)
        {
            var item = value is not null && i < value.Length ? value[i] : null;
            WriteNodeRef(item?.ToNodeRef());
        }
    }

    [Obsolete("Use NodeRef<T> or NodeRefList<T> serialization overloads to preserve reference metadata.")]
    public void WriteArrayExternalNodeRef_deprec<T>(External<T>[]? value) where T : CMwNod
    {
        WriteDeprecVersion();
        WriteArrayExternalNodeRef(value);
    }

    [Obsolete("Use NodeRef<T> or NodeRefList<T> serialization overloads to preserve reference metadata.")]
    public void WriteJaggedArrayExternalNodeRef<T>(External<T>[][]? value, int? innerLength = null, int? outerLength = null) where T : CMwNod
        => WriteJaggedArrayRows(value, innerLength, outerLength, row =>
        {
            foreach (var item in row)
            {
                WriteNodeRef(item?.ToNodeRef());
            }
        });

    [Obsolete("Use NodeRef<T> or NodeRefList<T> serialization overloads to preserve reference metadata.")]
    public void WriteListExternalNodeRef<T>(List<External<T>>? value) where T : CMwNod
    {
        if (value is null)
        {
            Write(0);
            return;
        }

        Write(value.Count);

        foreach (var item in value)
        {
            WriteNodeRef(item.ToNodeRef());
        }
    }

    [Obsolete("Use NodeRef<T> or NodeRefList<T> serialization overloads to preserve reference metadata.")]
    public void WriteListExternalNodeRef<T>(List<External<T>>? value, int length) where T : CMwNod
    {
        EnsureValidLength(length);

        for (var i = 0; i < length; i++)
        {
            var item = value is not null && i < value.Count ? value[i] : null;
            WriteNodeRef(item?.ToNodeRef());
        }
    }

    [Obsolete("Use NodeRef<T> or NodeRefList<T> serialization overloads to preserve reference metadata.")]
    public void WriteListExternalNodeRef_deprec<T>(List<External<T>>? value) where T : CMwNod
    {
        WriteDeprecVersion();
        WriteListExternalNodeRef(value);
    }


    public void WriteArrayWritable<T, TNode>(T[]? value, TNode node, int length, int version = 0)
        where T : IWritable<TNode>, new() where TNode : IClass
    {
        EnsureValidLength(length);
        for (var i = 0; i < length; i++)
        {
            WriteWritable<T, TNode>(value is not null && i < value.Length ? value[i] : new T(), node, version);
        }
    }

    public void WriteArrayWritable<T, TNode>(T[]? value, TNode node, bool byteLengthPrefix = false, int version = 0)
        where T : IWritable<TNode>, new() where TNode : IClass
    {
        var length = value?.Length ?? 0;
        if (byteLengthPrefix)
        {
            if (length > byte.MaxValue) throw new ArgumentOutOfRangeException(nameof(value));
            Write((byte)length);
        }
        else
        {
            Write(length);
        }
        WriteArrayWritable(value, node, length, version);
    }

    public void WriteArrayWritable<T>(T[]? value, bool byteLengthPrefix = false, int version = 0) where T : IWritable, new()
    {
        if (value is null)
        {
            if (byteLengthPrefix)
            {
                Write((byte)0);
                return;
            }

            Write(0);
            return;
        }

        if (byteLengthPrefix)
        {
            Write((byte)value.Length);
        }
        else
        {
            Write(value.Length);
        }

        foreach (var item in value)
        {
            WriteWritable(item, version);
        }
    }

    public void WriteJaggedArrayWritable<T>(T[][]? value, int? innerLength = null, int? outerLength = null, int version = 0) where T : IWritable, new()
        => WriteJaggedArrayRows(value, innerLength, outerLength, row =>
        {
            foreach (var item in row)
            {
                WriteWritable(item, version);
            }
        });

    private void WriteJaggedArrayRows<T>(T[][]? value, int? innerLength, int? outerLength, Action<T[]> writeRow)
    {
        if (innerLength is < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(innerLength));
        }

        if (outerLength is < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(outerLength));
        }

        var count = value?.Length ?? 0;
        EnsureValidLength(count);

        if (innerLength.HasValue)
        {
            EnsureValidLength(innerLength.Value);
        }

        if (outerLength.HasValue && count != outerLength.Value)
        {
            throw new InvalidOperationException("Invalid outer array length.");
        }

        if (value is not null)
        {
            foreach (var row in value)
            {
                if (innerLength.HasValue && row?.Length != innerLength.Value)
                {
                    throw new InvalidOperationException("Invalid inner array length.");
                }

                if (row is not null)
                {
                    EnsureValidLength(row.Length);
                }
            }
        }

        if (!outerLength.HasValue)
        {
            Write(count);
        }

        if (value is not null)
        {
            foreach (var row in value)
            {
                if (!innerLength.HasValue)
                {
                    Write(row?.Length ?? 0);
                }

                if (row is null)
                {
                    continue;
                }

                writeRow(row);
            }
        }
    }

    public void WriteArrayWritable_deprec<T>(T[]? value, bool byteLengthPrefix = false, int version = 0) where T : IWritable, new()
    {
        WriteDeprecVersion();
        WriteArrayWritable(value, byteLengthPrefix, version);
    }

    public void WriteListWritable<T>(List<T>? value, bool byteLengthPrefix = false, int version = 0) where T : IWritable?, new()
    {
        if (value is null)
        {
            if (byteLengthPrefix)
            {
                Write((byte)0);
                return;
            }

            Write(0);
            return;
        }

        if (byteLengthPrefix)
        {
            Write((byte)value.Count);
        }
        else
        {
            Write(value.Count);
        }

        foreach (var item in value)
        {
            WriteWritable(item, version);
        }
    }

    public void WriteListWritable_deprec<T>(List<T>? value, bool byteLengthPrefix = false, int version = 0) where T : IWritable?, new()
    {
        WriteDeprecVersion();
        WriteListWritable(value, byteLengthPrefix, version);
    }

    internal void EnsureValidLength(int length)
    {
        if (length < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(length), "Length cannot be negative.");
        }

        if (length > (Settings.MaxDataSize ?? MaxDataSize))
        {
            throw new LengthLimitException(length);
        }
    }

    public void WriteArrayId(string[]? value)
    {
        if (value is null)
        {
            Write(0);
            return;
        }

        Write(value.Length);

        foreach (var item in value)
        {
            WriteIdAsString(item);
        }
    }

    public void WriteArrayId(string[]? value, int length)
    {
        if (value is not null)
        {
            foreach (var item in value)
            {
                WriteIdAsString(item);
            }
        }

        if (value is null || length > value.Length)
        {
            for (var i = value?.Length ?? 0; i < length; i++)
            {
                WriteIdAsString(default);
            }
        }
    }

    public void WriteArrayId_deprec(string[]? value)
    {
        WriteDeprecVersion();
        WriteArrayId(value);
    }

    public void WriteJaggedArrayId(string[][]? value, int? innerLength = null, int? outerLength = null)
        => WriteJaggedArrayRows(value, innerLength, outerLength, row => WriteArrayId(row, row.Length));

    public void WriteJaggedArrayString(string[][]? value, int? innerLength = null, int? outerLength = null)
        => WriteJaggedArrayRows(value, innerLength, outerLength, row => WriteArray(row, row.Length));

    public void WriteJaggedArrayIdent(Ident[][]? value, int? innerLength = null, int? outerLength = null)
        => WriteJaggedArrayRows(value, innerLength, outerLength, row => WriteArray(row, row.Length));

    public void WriteJaggedArrayPackDesc(PackDesc[][]? value, int? innerLength = null, int? outerLength = null)
        => WriteJaggedArrayRows(value, innerLength, outerLength, row => WriteArray(row, row.Length));

    public void WriteListId(List<string>? value)
    {
        if (value is null)
        {
            Write(0);
            return;
        }

        Write(value.Count);

        // TODO: optimize
        foreach (var item in value)
        {
            WriteIdAsString(item);
        }
    }

    public void WriteListId(List<string>? value, int length)
    {
        if (value is not null)
        {
            // TODO: optimize
            foreach (var item in value)
            {
                Write(item);
            }
        }

        if (value is null || length > value.Count)
        {
            for (var i = value?.Count ?? 0; i < length; i++)
            {
                WriteIdAsString(default);
            }
        }
    }

    public void WriteListId_deprec(List<string>? value)
    {
        WriteDeprecVersion();
        WriteListId(value);
    }

    public void WriteListId(IList<string>? value)
    {
        if (value is null)
        {
            Write(0);
            return;
        }

        Write(value.Count);

        foreach (var item in value)
        {
            WriteIdAsString(item);
        }
    }

    public void WriteListId(IList<string>? value, int length)
    {
        if (value is not null)
        {
            foreach (var item in value)
            {
                Write(item);
            }
        }

        if (value is null || length > value.Count)
        {
            for (var i = value?.Count ?? 0; i < length; i++)
            {
                WriteIdAsString(default);
            }
        }
    }

    public void WriteListId_deprec(IList<string>? value)
    {
        WriteDeprecVersion();
        WriteListId(value);
    }

    public void WriteEncapsulated(Action<GbxWriter> action)
    {
        Write(0);

        using var ms = new MemoryStream();
        using var wBuffer = CreateBufferWriter(ms);
        using var _ = new Encapsulation(wBuffer);

        action(wBuffer);

        Write((int)ms.Length);
        ms.WriteTo(BaseStream);
    }

    public void WriteEncapsulated(RawData? value, Action<GbxWriter> action)
    {
        if (value?.Parsed == false)
        {
            WriteEncapsulated(value);
            return;
        }

        WriteEncapsulated(action);
    }

    public void WriteEncapsulated(RawData value)
    {
        Write(0);
        WriteData(value.Data);
    }

    /// <returns>The raw chunk ID that was written.</returns>
    internal uint WriteChunkId(uint chunkId, ClassIdLocation location = ClassIdLocation.BodyChunk)
    {
        var rawChunkId = ClassIdRemapping.ToWireId(ClassIdRemapMode, location, chunkId);
        WriteHexUInt32(rawChunkId);
        return rawChunkId;
    }

    /// <returns>The raw class ID that was written.</returns>
    internal uint WriteClassId(uint classId, ClassIdLocation location = ClassIdLocation.NodeRef)
    {
        var rawClassId = ClassIdRemapping.ToWireId(ClassIdRemapMode, location, classId);
        WriteHexUInt32(rawClassId);
        return rawClassId;
    }
}
