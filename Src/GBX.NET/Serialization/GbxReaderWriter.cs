using Microsoft.Extensions.Logging;
using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;

namespace GBX.NET.Serialization;

public partial interface IGbxReaderWriter : IDisposable
{
    GbxReader? Reader { get; }
    GbxWriter? Writer { get; }

    void VersionInt32(IVersionable versionable);
    void VersionByte(IVersionable versionable);

    [return: NotNullIfNotNull(nameof(value))]
    string? Id(string? value = default);
    void Id([NotNullIfNotNull(nameof(value))] ref string? value);

    Int3 Byte3(Int3 value = default);
    [return: NotNullIfNotNull(nameof(value))]
    Int3? Byte3(Int3? value, Int3 defaultValue = default);
    void Byte3(ref Int3 value);
    void Byte3([NotNullIfNotNull(nameof(value))] ref Int3? value, Int3 defaultValue = default);

    T EnumInt32<T>(T value) where T : struct, Enum;
    void EnumInt32<T>(ref T value) where T : struct, Enum;
    T EnumInt16<T>(T value) where T : struct, Enum;
    void EnumInt16<T>(ref T value) where T : struct, Enum;
    T EnumByte<T>(T value) where T : struct, Enum;
    void EnumByte<T>(ref T value) where T : struct, Enum;

    void Marker(string value);

    [return: NotNullIfNotNull(nameof(value))]
    CMwNod? NodeRef(CMwNod? value = default);
    void NodeRef([NotNullIfNotNull(nameof(value))] ref CMwNod? value);
    void NodeRef<T>(NodeRef<T> reference) where T : CMwNod?;
    void NodeRef<T>([NotNullIfNotNull(nameof(reference))] ref NodeRef<T>? reference) where T : CMwNod?;

    [return: NotNullIfNotNull(nameof(value))]
    [Obsolete("Use NodeRef<T> or NodeRefList<T> serialization overloads to preserve reference metadata.")]
    External<T>[]? ArrayNodeRef<T>(External<T>[]? value, int length) where T : CMwNod;
    [Obsolete("Use NodeRef<T> or NodeRefList<T> serialization overloads to preserve reference metadata.")]
    void ArrayNodeRef<T>([NotNullIfNotNull(nameof(value))] ref External<T>[]? value, int length) where T : CMwNod;
    [return: NotNullIfNotNull(nameof(value))]
    [Obsolete("Use NodeRef<T> or NodeRefList<T> serialization overloads to preserve reference metadata.")]
    External<T>[]? ArrayNodeRef<T>(External<T>[]? value = default) where T : CMwNod;
    [Obsolete("Use NodeRef<T> or NodeRefList<T> serialization overloads to preserve reference metadata.")]
    void ArrayNodeRef<T>([NotNullIfNotNull(nameof(value))] ref External<T>[]? value) where T : CMwNod;
    [return: NotNullIfNotNull(nameof(value))]
    [Obsolete("Use NodeRef<T> or NodeRefList<T> serialization overloads to preserve reference metadata.")]
    External<T>[]? ArrayNodeRef_deprec<T>(External<T>[]? value = default) where T : CMwNod;
    [Obsolete("Use NodeRef<T> or NodeRefList<T> serialization overloads to preserve reference metadata.")]
    void ArrayNodeRef_deprec<T>([NotNullIfNotNull(nameof(value))] ref External<T>[]? value) where T : CMwNod;
    [return: NotNullIfNotNull(nameof(value))]
    [Obsolete("Use NodeRef<T> or NodeRefList<T> serialization overloads to preserve reference metadata.")]
    List<External<T>>? ListNodeRef<T>(List<External<T>>? value, int length) where T : CMwNod;
    [Obsolete("Use NodeRef<T> or NodeRefList<T> serialization overloads to preserve reference metadata.")]
    void ListNodeRef<T>([NotNullIfNotNull(nameof(value))] ref List<External<T>>? value, int length) where T : CMwNod;
    [return: NotNullIfNotNull(nameof(value))]
    [Obsolete("Use NodeRef<T> or NodeRefList<T> serialization overloads to preserve reference metadata.")]
    List<External<T>>? ListNodeRef<T>(List<External<T>>? value = default) where T : CMwNod;
    [Obsolete("Use NodeRef<T> or NodeRefList<T> serialization overloads to preserve reference metadata.")]
    void ListNodeRef<T>([NotNullIfNotNull(nameof(value))] ref List<External<T>>? value) where T : CMwNod;
    [return: NotNullIfNotNull(nameof(value))]
    [Obsolete("Use NodeRef<T> or NodeRefList<T> serialization overloads to preserve reference metadata.")]
    List<External<T>>? ListNodeRef_deprec<T>(List<External<T>>? value = default) where T : CMwNod;
    [Obsolete("Use NodeRef<T> or NodeRefList<T> serialization overloads to preserve reference metadata.")]
    void ListNodeRef_deprec<T>([NotNullIfNotNull(nameof(value))] ref List<External<T>>? value) where T : CMwNod;

    [return: NotNullIfNotNull(nameof(value))]
    T? ReadableWritable<T>(T? value, int version = 0) where T : IReadableWritable, new();
    void ReadableWritable<T>([NotNullIfNotNull(nameof(value))] ref T? value, int version = 0) where T : IReadableWritable, new();
    T? ReadableWritable<T, TNode>(T? value, TNode node, int version = 0) where T : IReadable<TNode>, IWritable<TNode>, new() where TNode : CMwNod;
    void ReadableWritable<T, TNode>([NotNullIfNotNull(nameof(value))] ref T? value, TNode node, int version = 0) where T : IReadable<TNode>, IWritable<TNode>, new() where TNode : CMwNod;

    [return: NotNullIfNotNull(nameof(value))]
    T[]? ArrayReadableWritable<T>(T[]? value, int length, int version = 0) where T : IReadableWritable, new();
    void ArrayReadableWritable<T>([NotNullIfNotNull(nameof(value))] ref T[]? value, int length, int version = 0) where T : IReadableWritable, new();
    [return: NotNullIfNotNull(nameof(value))]
    T[]? ArrayReadableWritable<T>(T[]? value = default, bool byteLengthPrefix = false, int version = 0) where T : IReadableWritable, new();
    void ArrayReadableWritable<T>([NotNullIfNotNull(nameof(value))] ref T[]? value, bool byteLengthPrefix = false, int version = 0) where T : IReadableWritable, new();
    [return: NotNullIfNotNull(nameof(value))]
    T[]? ArrayReadableWritable<T, TNode>(T[]? value, TNode node, int length, int version = 0) where T : IReadable<TNode>, IWritable<TNode>, new() where TNode : CMwNod;
    void ArrayReadableWritable<T, TNode>([NotNullIfNotNull(nameof(value))] ref T[]? value, TNode node, int length, int version = 0) where T : IReadable<TNode>, IWritable<TNode>, new() where TNode : CMwNod;
    [return: NotNullIfNotNull(nameof(value))]
    T[]? ArrayReadableWritable<T, TNode>(T[]? value, TNode node, bool byteLengthPrefix = false, int version = 0) where T : IReadable<TNode>, IWritable<TNode>, new() where TNode : CMwNod;
    void ArrayReadableWritable<T, TNode>([NotNullIfNotNull(nameof(value))] ref T[]? value, TNode node, bool byteLengthPrefix = false, int version = 0) where T : IReadable<TNode>, IWritable<TNode>, new() where TNode : CMwNod;
    /// <summary>Reads or writes an array of rows. A null length uses an Int32 length prefix for that dimension.</summary>
    T[][]? JaggedArrayReadableWritable<T>(T[][]? value, int? innerLength = null, int? outerLength = null, int version = 0) where T : IReadable, IWritable, new();
    /// <summary>Reads or writes an array of rows. A null length uses an Int32 length prefix for that dimension.</summary>
    void JaggedArrayReadableWritable<T>(ref T[][]? value, int? innerLength = null, int? outerLength = null, int version = 0) where T : IReadable, IWritable, new();
    [return: NotNullIfNotNull(nameof(value))]
    T[]? ArrayReadableWritable_deprec<T>(T[]? value = default, bool byteLengthPrefix = false, int version = 0) where T : IReadableWritable, new();
    void ArrayReadableWritable_deprec<T>([NotNullIfNotNull(nameof(value))] ref T[]? value, bool byteLengthPrefix = false, int version = 0) where T : IReadableWritable, new();
    [return: NotNullIfNotNull(nameof(value))]
    List<T>? ListReadableWritable<T>(List<T>? value, int length, int version = 0) where T : IReadableWritable, new();
    void ListReadableWritable<T>([NotNullIfNotNull(nameof(value))] ref List<T>? value, int length, int version = 0) where T : IReadableWritable, new();
    [return: NotNullIfNotNull(nameof(value))]
    List<T>? ListReadableWritable<T>(List<T>? value = default, bool byteLengthPrefix = false, int version = 0) where T : IReadableWritable, new();
    void ListReadableWritable<T>([NotNullIfNotNull(nameof(value))] ref List<T>? value, bool byteLengthPrefix = false, int version = 0) where T : IReadableWritable, new();
    [return: NotNullIfNotNull(nameof(value))]
    List<T>? ListReadableWritable_deprec<T>(List<T>? value = default, bool byteLengthPrefix = false, int version = 0) where T : IReadableWritable, new();
    void ListReadableWritable_deprec<T>([NotNullIfNotNull(nameof(value))] ref List<T>? value, bool byteLengthPrefix = false, int version = 0) where T : IReadableWritable, new();

    [return: NotNullIfNotNull(nameof(value))]
    int[]? ArrayOptimizedInt(int[]? value, int? determineFrom = default);
    void ArrayOptimizedInt([NotNullIfNotNull(nameof(value))] ref int[]? value, int? determineFrom = default);

    [return: NotNullIfNotNull(nameof(value))]
    Int2[]? ArrayOptimizedInt2(Int2[]? value, int? determineFrom = default);
    void ArrayOptimizedInt2([NotNullIfNotNull(nameof(value))] ref Int2[]? value, int? determineFrom = default);

    [return: NotNullIfNotNull(nameof(value))]
    ZlibData? ZlibData(ZlibData? value, Action<GbxReaderWriter> action, bool lazyLoad);
    void ZlibData([NotNullIfNotNull(nameof(value))] ref ZlibData? value, Action<GbxReaderWriter> action, bool lazyLoad);

    [return: NotNullIfNotNull(nameof(value))]
    ZlibData? ZlibData(ZlibData? value, IReadableWritable readableWritable, bool lazyLoad, int version = 0);
    void ZlibData([NotNullIfNotNull(nameof(value))] ref ZlibData? value, IReadableWritable readableWritable, bool lazyLoad, int version = 0);

    void Encapsulated(Action<GbxReaderWriter> action);

    void Chunk<TNode, TChunk>(TNode node, TChunk? chunk)
        where TNode : IClass
        where TChunk : IReadableWritableChunk<TNode>, new();
    void Chunk<TNode, TChunk>(TNode node, ref TChunk? chunk)
        where TNode : IClass
        where TChunk : IReadableWritableChunk<TNode>, new();
}

public sealed partial class GbxReaderWriter : IGbxReaderWriter
{
    private readonly bool leaveOpen;

    public GbxReader? Reader { get; }
    public GbxWriter? Writer { get; }

    public GbxReaderWriter(GbxReader reader, bool leaveOpen = true)
    {
        Reader = reader;

        this.leaveOpen = leaveOpen;
    }

    public GbxReaderWriter(GbxWriter writer, bool leaveOpen = true)
    {
        Writer = writer;

        this.leaveOpen = leaveOpen;
    }

    public GbxReaderWriter(GbxReader reader, GbxWriter writer, bool leaveOpen = true)
    {
        Reader = reader;
        Writer = writer;

        this.leaveOpen = leaveOpen;
    }

    public int Byte(int value) => Byte((byte)value);
    [return: NotNullIfNotNull(nameof(value))]
    public int? Byte(int? value, int defaultValue = default) => Byte((byte?)value, (byte)defaultValue);

    // The ref overloads assign only when reading, so writing doesn't truncate the stored value.
    public void Byte(ref int value)
    {
        if (Reader is not null) value = Reader.ReadByte();
        Writer?.Write((byte)value);
    }

    public void Byte([NotNullIfNotNull(nameof(value))] ref int? value, int defaultValue = default)
    {
        if (Reader is not null) value = Reader.ReadByte();
        Writer?.Write((byte)value.GetValueOrDefault(defaultValue));
    }

    public void VersionInt32(IVersionable versionable)
    {
        _ = versionable ?? throw new ArgumentNullException(nameof(versionable));
        versionable.Version = Int32(versionable.Version);

        // Should be handled in separate read and write methods with ReadVersion and WriteVersion
        (Reader?.Logger ?? Writer?.Logger)?.LogTrace("Chunk/Archive version: {Version}", versionable.Version);
    }

    public void VersionByte(IVersionable versionable)
    {
        _ = versionable ?? throw new ArgumentNullException(nameof(versionable));
        versionable.Version = Byte(versionable.Version);

        // Should be handled in separate read and write methods with ReadVersion and WriteVersion
        (Reader?.Logger ?? Writer?.Logger)?.LogTrace("Chunk/Archive version: {Version}", versionable.Version);
    }

    public void Dispose()
    {
        if (!leaveOpen && Reader is not null && Reader.Settings.CloseStream)
        {
            Reader.Dispose();
        }

        if (!leaveOpen && Writer is not null && Writer.Settings.CloseStream)
        {
            Writer.Dispose();
        }
    }

    public int Int16(int value) => Int16((short)value);

    [return: NotNullIfNotNull(nameof(value))]
    public int? Int16(int? value, int defaultValue = default) => Int16((short?)value, (short)defaultValue);

    public void Int16(ref int value)
    {
        if (Reader is not null) value = Reader.ReadInt16();
        Writer?.Write((short)value);
    }

    public void Int16([NotNullIfNotNull(nameof(value))] ref int? value, int defaultValue = default)
    {
        if (Reader is not null) value = Reader.ReadInt16();
        Writer?.Write((short)value.GetValueOrDefault(defaultValue));
    }

    public int UInt16(int value) => UInt16((ushort)value);

    [return: NotNullIfNotNull(nameof(value))]
    public int? UInt16(int? value, int defaultValue = default) => UInt16((ushort?)value, (ushort)defaultValue);

    public void UInt16(ref int value)
    {
        if (Reader is not null) value = Reader.ReadUInt16();
        Writer?.Write((ushort)value);
    }

    public void UInt16([NotNullIfNotNull(nameof(value))] ref int? value, int defaultValue = default)
    {
        if (Reader is not null) value = Reader.ReadUInt16();
        Writer?.Write((ushort)value.GetValueOrDefault(defaultValue));
    }

    [return: NotNullIfNotNull(nameof(value))]
    public string? Id(string? value = null) => IdAsString(value);

    public void Id([NotNullIfNotNull(nameof(value))] ref string? value) => value = Id(value);

    public Int3 Byte3(Int3 value) => Byte3((Byte3)value);

    [return: NotNullIfNotNull(nameof(value))]
    public Int3? Byte3(Int3? value, Int3 defaultValue = default) => Byte3((Byte3?)value, (Byte3)defaultValue);

    public void Byte3(ref Int3 value) => value = Byte3(value);

    public void Byte3([NotNullIfNotNull(nameof(value))] ref Int3? value, Int3 defaultValue = default)
        => value = Byte3(value, defaultValue);

    public T EnumInt32<T>(T value) where T : struct, Enum
    {
        if (Reader is not null)
        {
            value = (T)Enum.ToObject(typeof(T), Reader.ReadInt32()); // CastTo<T>.From(Reader.ReadInt32());
        }

        Writer?.Write(Convert.ToInt32(value) /* CastTo<int>.From(value) */);

        return value;
    }

    public void EnumInt32<T>(ref T value) where T : struct, Enum => value = EnumInt32(value);

    public T EnumInt16<T>(T value) where T : struct, Enum
    {
        if (Reader is not null)
        {
            value = (T)Enum.ToObject(typeof(T), Reader.ReadInt16()); // CastTo<T>.From(Reader.ReadInt16());
        }

        Writer?.Write(Convert.ToInt16(value) /* CastTo<int>.From(value) */);

        return value;
    }

    public void EnumInt16<T>(ref T value) where T : struct, Enum => value = EnumInt16(value);

    public T EnumByte<T>(T value) where T : struct, Enum
    {
        if (Reader is not null)
        {
            value = (T)Enum.ToObject(typeof(T), Reader.ReadByte()); // CastTo<T>.From(Reader.ReadByte());
        }

        Writer?.Write((byte)Convert.ToInt32(value));

        return value;
    }

    public void EnumByte<T>(ref T value) where T : struct, Enum => value = EnumByte(value);

    public T? EnumInt32<T>(T? value, T defaultValue = default) where T : struct, Enum
    {
        if (Reader is not null)
        {
            value = (T)Enum.ToObject(typeof(T), Reader.ReadInt32()); // CastTo<T>.From(Reader.ReadInt32());
        }

        Writer?.Write(value.HasValue ? Convert.ToInt32(value) : Convert.ToInt32(defaultValue) /* CastTo<int>.From(value) */);

        return value;
    }

    public void EnumInt32<T>(ref T? value, T defaultValue = default) where T : struct, Enum => value = EnumInt32(value, defaultValue);

    public T? EnumInt16<T>(T? value, T defaultValue = default) where T : struct, Enum
    {
        if (Reader is not null)
        {
            value = (T)Enum.ToObject(typeof(T), Reader.ReadInt16()); // CastTo<T>.From(Reader.ReadInt16());
        }

        Writer?.Write(value.HasValue ? Convert.ToInt16(value) : Convert.ToInt16(defaultValue) /* CastTo<int>.From(value) */);

        return value;
    }

    public void EnumInt16<T>(ref T? value, T defaultValue = default) where T : struct, Enum => value = EnumInt16(value, defaultValue);

    public T? EnumByte<T>(T? value, T defaultValue = default) where T : struct, Enum
    {
        if (Reader is not null)
        {
            value = (T)Enum.ToObject(typeof(T), Reader.ReadByte()); // CastTo<T>.From(Reader.ReadByte());
        }

        Writer?.Write(value.HasValue ? (byte)Convert.ToInt32(value) : (byte)Convert.ToInt32(defaultValue) /* CastTo<byte>.From(value) */);

        return value;
    }

    public void EnumByte<T>(ref T? value, T defaultValue = default) where T : struct, Enum => value = EnumByte(value, defaultValue);

    public void Marker(string value)
    {
        Reader?.ReadMarker(value);
        Writer?.WriteMarker(value);
    }

    [return: NotNullIfNotNull(nameof(value))]
    public CMwNod? NodeRef(CMwNod? value = default)
    {
        if (Reader is not null) value = (CMwNod?)Reader.ReadNodeRef();
        Writer?.WriteNodeRef(value);
        return value;
    }

    public void NodeRef([NotNullIfNotNull(nameof(value))] ref CMwNod? value) => value = NodeRef(value);

    [return: NotNullIfNotNull(nameof(value))]
    [Obsolete("Use NodeRef<T> or NodeRefList<T> serialization overloads to preserve reference metadata.")]
    public External<T>[]? ArrayNodeRef<T>(External<T>[]? value, int length) where T : CMwNod => ArrayExternalNodeRef(value, length);
    [Obsolete("Use NodeRef<T> or NodeRefList<T> serialization overloads to preserve reference metadata.")]
    public void ArrayNodeRef<T>([NotNullIfNotNull(nameof(value))] ref External<T>[]? value, int length) where T : CMwNod => ArrayExternalNodeRef(ref value, length);
    [return: NotNullIfNotNull(nameof(value))]
    [Obsolete("Use NodeRef<T> or NodeRefList<T> serialization overloads to preserve reference metadata.")]
    public External<T>[]? ArrayNodeRef<T>(External<T>[]? value = default) where T : CMwNod => ArrayExternalNodeRef(value);
    [Obsolete("Use NodeRef<T> or NodeRefList<T> serialization overloads to preserve reference metadata.")]
    public void ArrayNodeRef<T>([NotNullIfNotNull(nameof(value))] ref External<T>[]? value) where T : CMwNod => ArrayExternalNodeRef(ref value);
    [return: NotNullIfNotNull(nameof(value))]
    [Obsolete("Use NodeRef<T> or NodeRefList<T> serialization overloads to preserve reference metadata.")]
    public External<T>[]? ArrayNodeRef_deprec<T>(External<T>[]? value = default) where T : CMwNod => ArrayExternalNodeRef_deprec(value);
    [Obsolete("Use NodeRef<T> or NodeRefList<T> serialization overloads to preserve reference metadata.")]
    public void ArrayNodeRef_deprec<T>([NotNullIfNotNull(nameof(value))] ref External<T>[]? value) where T : CMwNod => ArrayExternalNodeRef_deprec(ref value);
    [return: NotNullIfNotNull(nameof(value))]
    [Obsolete("Use NodeRef<T> or NodeRefList<T> serialization overloads to preserve reference metadata.")]
    public List<External<T>>? ListNodeRef<T>(List<External<T>>? value, int length) where T : CMwNod => ListExternalNodeRef(value, length);
    [Obsolete("Use NodeRef<T> or NodeRefList<T> serialization overloads to preserve reference metadata.")]
    public void ListNodeRef<T>([NotNullIfNotNull(nameof(value))] ref List<External<T>>? value, int length) where T : CMwNod => ListExternalNodeRef(ref value, length);
    [return: NotNullIfNotNull(nameof(value))]
    [Obsolete("Use NodeRef<T> or NodeRefList<T> serialization overloads to preserve reference metadata.")]
    public List<External<T>>? ListNodeRef<T>(List<External<T>>? value = default) where T : CMwNod => ListExternalNodeRef(value);
    [Obsolete("Use NodeRef<T> or NodeRefList<T> serialization overloads to preserve reference metadata.")]
    public void ListNodeRef<T>([NotNullIfNotNull(nameof(value))] ref List<External<T>>? value) where T : CMwNod => ListExternalNodeRef(ref value);
    [return: NotNullIfNotNull(nameof(value))]
    [Obsolete("Use NodeRef<T> or NodeRefList<T> serialization overloads to preserve reference metadata.")]
    public List<External<T>>? ListNodeRef_deprec<T>(List<External<T>>? value = default) where T : CMwNod => ListExternalNodeRef_deprec(value);
    [Obsolete("Use NodeRef<T> or NodeRefList<T> serialization overloads to preserve reference metadata.")]
    public void ListNodeRef_deprec<T>([NotNullIfNotNull(nameof(value))] ref List<External<T>>? value) where T : CMwNod => ListExternalNodeRef_deprec(ref value);

    [return: NotNullIfNotNull(nameof(value))]
    public T? ReadableWritable<T>(T? value, int version = 0) where T : IReadableWritable, new()
    {
        // Some structures can contain themselves
        RuntimeHelpers.EnsureSufficientExecutionStack();

        if (Reader is not null)
        {
            value ??= new T();
        }

        (value ?? new T()).ReadWrite(this, version);
        
        return value;
    }

    public void ReadableWritable<T>([NotNullIfNotNull(nameof(value))] ref T? value, int version = 0)
        where T : IReadableWritable, new() => value = ReadableWritable(value, version);

    public T? ReadableWritable<T, TNode>(T? value, TNode node, int version = 0)
        where T : IReadable<TNode>, IWritable<TNode>, new()
        where TNode : CMwNod
    {
        if (Reader is not null)
        {
            value = Reader.ReadReadable<T, TNode>(node, version);
        }

        Writer?.WriteWritable(value ?? new T(), node, version);

        return value;
    }

    public void ReadableWritable<T, TNode>([NotNullIfNotNull(nameof(value))] ref T? value, TNode node, int version = 0)
        where T : IReadable<TNode>, IWritable<TNode>, new()
        where TNode : CMwNod => value = ReadableWritable(value, node, version);

    [return: NotNullIfNotNull(nameof(value))]
    public T[]? ArrayReadableWritable<T>(T[]? value, int length, int version = 0) where T : IReadableWritable, new()
    {
        Reader?.EnsureValidLength(length);
        Writer?.EnsureValidLength(length);

        if (Reader is not null)
        {
            switch (length)
            {
                case 0:
                    value = [];
                    break;
                default:
                    var array = new T[length];

                    for (int i = 0; i < length; i++)
                    {
                        array[i] = ReadableWritable<T>(default, version)!;
                    }

                    value = array;
                    break;
            }
        }

        if (Writer is not null)
        {
            if (value is not null)
            {
                foreach (var item in value)
                {
                    ReadableWritable(item, version);
                }
            }

            if (value is null || length > value.Length)
            {
                for (var i = value?.Length ?? 0; i < length; i++)
                {
                    ReadableWritable<T>(new(), version);
                }
            }
        }

        return value;
    }

    public void ArrayReadableWritable<T>([NotNullIfNotNull(nameof(value))] ref T[]? value, int length, int version = 0)
        where T : IReadableWritable, new() => value = ArrayReadableWritable(value, length, version);

    [return: NotNullIfNotNull(nameof(value))]
    public T[]? ArrayReadableWritable<T>(T[]? value = default, bool byteLengthPrefix = false, int version = 0) where T : IReadableWritable, new()
    {
        if (Reader is not null)
        {
            var length = byteLengthPrefix ? Reader.ReadByte() : Reader.ReadInt32();
            value = ArrayReadableWritable(value, length, version);
        }

        if (Writer is not null)
        {
            var length = value?.Length ?? 0;

            if (byteLengthPrefix)
            {
                Writer.Write((byte)length);
            }
            else
            {
                Writer.Write(length);
            }

            if (length > 0)
            {
                ArrayReadableWritable(value, length, version);
            }
        }

        return value;
    }

    public void ArrayReadableWritable<T>([NotNullIfNotNull(nameof(value))] ref T[]? value, bool byteLengthPrefix = false, int version = 0)
        where T : IReadableWritable, new() => value = ArrayReadableWritable(value, byteLengthPrefix, version);

    [return: NotNullIfNotNull(nameof(value))]
    public T[]? ArrayReadableWritable<T, TNode>(T[]? value, TNode node, int length, int version = 0)
        where T : IReadable<TNode>, IWritable<TNode>, new()
        where TNode : CMwNod
    {
        Reader?.EnsureValidLength(length);
        Writer?.EnsureValidLength(length);

        if (Reader is not null)
        {
            value = new T[length];
            for (var i = 0; i < length; i++)
            {
                value[i] = Reader.ReadReadable<T, TNode>(node, version);
            }
        }

        if (Writer is not null)
        {
            for (var i = 0; i < length; i++)
            {
                Writer.WriteWritable<T, TNode>(i < (value?.Length ?? 0) ? value![i] : new T(), node, version);
            }
        }

        return value;
    }

    public void ArrayReadableWritable<T, TNode>([NotNullIfNotNull(nameof(value))] ref T[]? value, TNode node, int length, int version = 0)
        where T : IReadable<TNode>, IWritable<TNode>, new()
        where TNode : CMwNod => value = ArrayReadableWritable(value, node, length, version);

    [return: NotNullIfNotNull(nameof(value))]
    public T[]? ArrayReadableWritable<T, TNode>(T[]? value, TNode node, bool byteLengthPrefix = false, int version = 0)
        where T : IReadable<TNode>, IWritable<TNode>, new()
        where TNode : CMwNod
    {
        var length = value?.Length ?? 0;
        length = byteLengthPrefix ? Byte((byte)length) : Int32(length);
        return ArrayReadableWritable(value, node, length, version);
    }

    public void ArrayReadableWritable<T, TNode>([NotNullIfNotNull(nameof(value))] ref T[]? value, TNode node, bool byteLengthPrefix = false, int version = 0)
        where T : IReadable<TNode>, IWritable<TNode>, new()
        where TNode : CMwNod => value = ArrayReadableWritable(value, node, byteLengthPrefix, version);

    public T[][]? JaggedArrayReadableWritable<T>(T[][]? value, int? innerLength = null, int? outerLength = null, int version = 0)
        where T : IReadable, IWritable, new()
    {
        if (Reader is not null)
        {
            value = Reader.ReadJaggedArrayReadable<T>(innerLength, outerLength, version);
        }

        Writer?.WriteJaggedArrayWritable(value, innerLength, outerLength, version);
        return value;
    }

    public void JaggedArrayReadableWritable<T>(ref T[][]? value, int? innerLength = null, int? outerLength = null, int version = 0)
        where T : IReadable, IWritable, new()
        => value = JaggedArrayReadableWritable(value, innerLength, outerLength, version);

    [return: NotNullIfNotNull(nameof(value))]
    public T[]? ArrayReadableWritable_deprec<T>(T[]? value = default, bool byteLengthPrefix = false, int version = 0) where T : IReadableWritable, new()
    {
        Reader?.ReadDeprecVersion();
        Writer?.WriteDeprecVersion();
        return ArrayReadableWritable(value, byteLengthPrefix, version);
    }

    public void ArrayReadableWritable_deprec<T>([NotNullIfNotNull(nameof(value))] ref T[]? value, bool byteLengthPrefix = false, int version = 0)
        where T : IReadableWritable, new() => value = ArrayReadableWritable_deprec(value, byteLengthPrefix, version);

    [return: NotNullIfNotNull(nameof(value))]
    public List<T>? ListReadableWritable<T>(List<T>? value, int length, int version = 0) where T : IReadableWritable, new()
    {
        Reader?.EnsureValidLength(length);
        Writer?.EnsureValidLength(length);

        if (Reader is not null)
        {
            var list = new List<T>(length);

            for (int i = 0; i < length; i++)
            {
                list.Add(ReadableWritable<T>(default, version)!);
            }

            value = list;
        }

        if (Writer is not null)
        {
            if (value is not null)
            {
                foreach (var item in value)
                {
                    ReadableWritable(item, version);
                }
            }

            if (value is null || length > value.Count)
            {
                for (var i = value?.Count ?? 0; i < length; i++)
                {
                    ReadableWritable<T>(new(), version);
                }
            }
        }

        return value;
    }

    public void ListReadableWritable<T>([NotNullIfNotNull(nameof(value))] ref List<T>? value, int length, int version = 0)
        where T : IReadableWritable, new() => value = ListReadableWritable(value, length, version);

    [return: NotNullIfNotNull(nameof(value))]
    public List<T>? ListReadableWritable<T>(List<T>? value = default, bool byteLengthPrefix = false, int version = 0) where T : IReadableWritable, new()
    {
        if (Reader is not null)
        {
            var length = byteLengthPrefix ? Reader.ReadByte() : Reader.ReadInt32();
            value = ListReadableWritable(value, length, version);
        }

        if (Writer is not null)
        {
            var length = value?.Count ?? 0;

            if (byteLengthPrefix)
            {
                Writer.Write((byte)length);
            }
            else
            {
                Writer.Write(length);
            }

            if (length > 0)
            {
                ListReadableWritable(value, length, version);
            }
        }

        return value;
    }

    public void ListReadableWritable<T>([NotNullIfNotNull(nameof(value))] ref List<T>? value, bool byteLengthPrefix = false, int version = 0)
        where T : IReadableWritable, new() => value = ListReadableWritable(value, byteLengthPrefix, version);

    [return: NotNullIfNotNull(nameof(value))]
    public List<T>? ListReadableWritable_deprec<T>(List<T>? value = default, bool byteLengthPrefix = false, int version = 0) where T : IReadableWritable, new()
    {
        Reader?.ReadDeprecVersion();
        Writer?.WriteDeprecVersion();
        return ListReadableWritable(value, byteLengthPrefix, version);
    }

    public void ListReadableWritable_deprec<T>([NotNullIfNotNull(nameof(value))] ref List<T>? value, bool byteLengthPrefix = false, int version = 0)
        where T : IReadableWritable, new() => value = ListReadableWritable_deprec(value, byteLengthPrefix, version);

    [return: NotNullIfNotNull(nameof(value))]
    public int[]? ArrayOptimizedInt(int[]? value, int? determineFrom = default)
    {
        if (Reader is not null) value = Reader.ReadArrayOptimizedInt(determineFrom);
        Writer?.WriteArrayOptimizedInt(value, determineFrom);
        return value;
    }

    public void ArrayOptimizedInt([NotNullIfNotNull(nameof(value))] ref int[]? value, int? determineFrom = default) => value = ArrayOptimizedInt(value, determineFrom);

    [return: NotNullIfNotNull(nameof(value))]
    public GBX.NET.Int2[]? ArrayOptimizedInt2(GBX.NET.Int2[]? value, int? determineFrom = default)
    {
        if (Reader is not null) value = Reader.ReadArrayOptimizedInt2(determineFrom);
        Writer?.WriteArrayOptimizedInt2(value, determineFrom);
        return value;
    }

    public void ArrayOptimizedInt2([NotNullIfNotNull(nameof(value))] ref GBX.NET.Int2[]? value, int? determineFrom = default) => value = ArrayOptimizedInt2(value, determineFrom);

    public void Chunk<TNode, TChunk>(TNode node, TChunk? chunk)
        where TNode : IClass
        where TChunk : IReadableWritableChunk<TNode>, new()
    {
        chunk ??= new TChunk();
        chunk.ReadWrite(node, this);
    }

    public void Chunk<TNode, TChunk>(TNode node, ref TChunk? chunk)
        where TNode : IClass
        where TChunk : IReadableWritableChunk<TNode>, new()
    {
        if (Reader is not null)
        {
            chunk ??= new TChunk();
            chunk.ReadWrite(node, this);
        }
        
        if (Writer is not null)
        {
            (chunk ?? new TChunk()).ReadWrite(node, this);
        }
    }

    [return: NotNullIfNotNull(nameof(value))]
    public ZlibData? ZlibData(ZlibData? value, Action<GbxReaderWriter> action, bool lazyLoad)
    {
        if (Reader is not null) value = lazyLoad ? Reader.ReadZlibData() : Reader.ReadZlibData(reader =>
        {
            using var rw = new GbxReaderWriter(reader);
            action(rw);
        });
        Writer?.WriteZlibData(value, reader =>
        {
            using var rw = new GbxReaderWriter(reader);
            action(rw);
        });
        return value;
    }

    public void ZlibData([NotNullIfNotNull(nameof(value))] ref ZlibData? value, Action<GbxReaderWriter> action, bool lazyLoad)
        => value = ZlibData(value, action, lazyLoad);


    [return: NotNullIfNotNull(nameof(value))]
    public ZlibData? ZlibData(ZlibData? value, IReadableWritable readableWritable, bool lazyLoad, int version = 0)
    {
        if (Reader is not null) value = lazyLoad ? Reader.ReadZlibData() : Reader.ReadZlibData(readableWritable, version);
        Writer?.WriteZlibData(value, readableWritable, version);
        return value;
    }

    public void ZlibData([NotNullIfNotNull(nameof(value))] ref ZlibData? value, IReadableWritable readableWritable, bool lazyLoad, int version = 0)
        => value = ZlibData(value, readableWritable, lazyLoad, version);

    public void Encapsulated(Action<GbxReaderWriter> action)
    {
        Reader?.ReadEncapsulated(r =>
        {
            using var rw = new GbxReaderWriter(r);
            action(rw);
        });
        Writer?.WriteEncapsulated(w =>
        {
            using var rw = new GbxReaderWriter(w);
            action(rw);
        });
    }
}
