using System.Runtime.CompilerServices;
using System.Collections.Immutable;
using System.Net;
using System.Net.Sockets;
using GBX.NET.Serialization.Chunking;

namespace GBX.NET.Serialization;

internal interface IDeepCloneable
{
    object DeepClone(DeepCloneContext context);
}

internal sealed class DeepCloneContext
{
    private readonly Dictionary<object, object> clones = new(ReferenceComparer.Instance);

    public void Register(object source, object clone) => clones.Add(source, clone);

    public T? Clone<T>(T? source)
    {
        if (source is null)
        {
            return default;
        }

        if (source is string || source is Ident || source is PackDesc || source is ImmutableList<Ident> ||
            source is Delegate || source is Stream || source is Exception)
        {
            return source;
        }

        if (clones.TryGetValue(source, out var existing))
        {
            return (T)existing;
        }

        if (source is CMwNod node)
        {
            return (T)(object)CloneNode(node);
        }

        if (source is IChunk chunk)
        {
            return (T)CloneChunk(chunk);
        }

        if (source is IDeepCloneable cloneable)
        {
            RuntimeHelpers.EnsureSufficientExecutionStack();

            return (T)cloneable.DeepClone(this);
        }

        if (source is IPAddress address)
        {
            var clone = address.AddressFamily == AddressFamily.InterNetworkV6
                ? new IPAddress(address.GetAddressBytes(), address.ScopeId)
                : new IPAddress(address.GetAddressBytes());
            Register(source, clone);
            return (T)(object)clone;
        }

        if (source is Array array)
        {
            return (T)(object)CloneArrayCore(array);
        }

        if (source is CScriptTraitsMetadata.ScriptArrayType arrayType)
        {
            return (T)(object)new CScriptTraitsMetadata.ScriptArrayType(
                Clone(arrayType.KeyType)!, Clone(arrayType.ValueType)!);
        }

        if (source is ValueType || source is Uri || source is Type || source is System.Threading.Tasks.Task)
        {
            return source;
        }

        throw new NotSupportedException("Deep cloning this value is not supported. Supply an explicit clone implementation.");
    }

    public ImmutableList<T>? Clone<T>(ImmutableList<T>? source)
    {
        if (source is null) return null;
        if (clones.TryGetValue(source, out var existing)) return (ImmutableList<T>)existing;

        var clone = source.Select(item => Clone(item)!).ToImmutableList();
        // An element's back-reference may already have cloned the immutable list.
        if (clones.TryGetValue(source, out existing)) return (ImmutableList<T>)existing;
        Register(source, clone);
        return clone;
    }

    public CMwNod CloneNode(CMwNod source)
    {
        if (clones.TryGetValue(source, out var existing))
        {
            return (CMwNod)existing;
        }

        // Nodes can be nested deeper than what the current stack is able to clone
        RuntimeHelpers.EnsureSufficientExecutionStack();

        var clone = source.CreateCloneShell();
        Register(source, clone);
        source.DeepCloneFields(clone, this);
        return clone;
    }

    public IChunk CloneChunk(IChunk source)
    {
        if (clones.TryGetValue(source, out var existing))
        {
            return (IChunk)existing;
        }

        var clone = source.DeepClone();
        Register(source, clone);

        if (source is Chunk chunk)
        {
            chunk.DeepCloneFields((Chunk)clone, this);
        }

        return clone;
    }

    public T[]? CloneArray<T>(T[]? source)
        => CloneArray(source, item => Clone(item)!);

    public T[]? CloneArray<T>(T[]? source, Func<T, T> cloneElement)
    {
        if (source is null)
        {
            return null;
        }

        if (clones.TryGetValue(source, out var existing)) return (T[])existing;
        var clone = new T[source.Length];
        Register(source, clone);
        for (var i = 0; i < source.Length; i++) clone[i] = cloneElement(source[i]);
        return clone;
    }

    private Array CloneArrayCore(Array source)
    {
        if (clones.TryGetValue(source, out var existing))
        {
            return (Array)existing;
        }

        var clone = (Array)source.Clone();
        Register(source, clone);

        CloneArrayElements(source, clone, 0, new int[source.Rank]);

        return clone;
    }

    private void CloneArrayElements(Array source, Array clone, int dimension, int[] indices)
    {
        var end = source.GetLowerBound(dimension) + source.GetLength(dimension);

        for (var i = source.GetLowerBound(dimension); i < end; i++)
        {
            indices[dimension] = i;

            if (dimension + 1 < source.Rank)
            {
                CloneArrayElements(source, clone, dimension + 1, indices);
            }
            else
            {
                clone.SetValue(Clone(source.GetValue(indices)), indices);
            }
        }
    }

    public List<T>? CloneList<T>(IEnumerable<T>? source)
    {
        if (source is null)
        {
            return null;
        }

        if (clones.TryGetValue(source, out var existing))
        {
            return (List<T>)existing;
        }

        var clone = new List<T>();
        Register(source, clone);

        foreach (var item in source)
        {
            clone.Add(Clone(item)!);
        }

        return clone;
    }

    public Dictionary<TKey, TValue>? CloneDictionary<TKey, TValue>(IEnumerable<KeyValuePair<TKey, TValue>>? source) where TKey : notnull
    {
        if (source is null)
        {
            return null;
        }

        if (clones.TryGetValue(source, out var existing))
        {
            return (Dictionary<TKey, TValue>)existing;
        }

        var clone = source is Dictionary<TKey, TValue> dictionary
            ? new Dictionary<TKey, TValue>(dictionary.Comparer)
            : new Dictionary<TKey, TValue>();
        Register(source, clone);

        foreach (var pair in source)
        {
            clone.Add(Clone(pair.Key)!, Clone(pair.Value)!);
        }

        return clone;
    }

    public SortedDictionary<TKey, TValue>? CloneSortedDictionary<TKey, TValue>(SortedDictionary<TKey, TValue>? source) where TKey : notnull
    {
        if (source is null) return null;

        if (clones.TryGetValue(source, out var existing))
        {
            return (SortedDictionary<TKey, TValue>)existing;
        }

        var clone = new SortedDictionary<TKey, TValue>(source.Comparer);
        Register(source, clone);

        foreach (var pair in source)
        {
            clone.Add(Clone(pair.Key)!, Clone(pair.Value)!);
        }

        return clone;
    }

    public HashSet<T>? CloneHashSet<T>(ISet<T>? source)
    {
        if (source is null)
        {
            return null;
        }

        if (clones.TryGetValue(source, out var existing))
        {
            return (HashSet<T>)existing;
        }

        var clone = source is HashSet<T> set ? new HashSet<T>(set.Comparer) : new HashSet<T>();
        Register(source, clone);

        foreach (var item in source)
        {
            clone.Add(Clone(item)!);
        }

        return clone;
    }

    internal sealed class ReferenceComparer : IEqualityComparer<object>
    {
        public static readonly ReferenceComparer Instance = new();

        public new bool Equals(object? x, object? y) => ReferenceEquals(x, y);

        public int GetHashCode(object obj) => RuntimeHelpers.GetHashCode(obj);
    }
}
