using ChunkL.Syntax;
using Microsoft.CodeAnalysis.Text;

namespace GBX.NET.Generators.Parsing;

/// <summary>A successfully parsed layout with its engine and original source.</summary>
/// <remarks>
/// Everything else is parsed from the path and the source, so comparing those keeps the generation plan
/// cached when a layout is saved without a change.
/// </remarks>
internal sealed class ParsedChunkLFile(string path, string engine, SourceText source, ChunkLFile syntax) : IEquatable<ParsedChunkLFile>
{
    public string Path { get; } = path;
    public string Engine { get; } = engine;
    public string Namespace => "GBX.NET.Engines." + Engine;
    public string TypeKey => Namespace + "." + Syntax.Header.ClassName;
    public SourceText Source { get; } = source;
    public ChunkLFile Syntax { get; } = syntax;

    public bool Equals(ParsedChunkLFile? other) => other is not null && Path == other.Path && Source.ContentEquals(other.Source);

    public override bool Equals(object? obj) => Equals(obj as ParsedChunkLFile);

    public override int GetHashCode() => Path.GetHashCode();
}
