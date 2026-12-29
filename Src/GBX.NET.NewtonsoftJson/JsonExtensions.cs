using GBX.NET.Engines.MwFoundations;
using GBX.NET.NewtonsoftJson.Converters;
using Newtonsoft.Json;
using Newtonsoft.Json.Converters;
using System.Runtime.CompilerServices;
using System.Runtime.ExceptionServices;

#if NET6_0_OR_GREATER
using System.Diagnostics.CodeAnalysis;
#endif

namespace GBX.NET.NewtonsoftJson;

public static class JsonExtensions
{
    internal const string JsonSerializationRequiresUnreferencedCodeMessage = "Newtonsoft.Json serialization is not supported with trimming nor AOT.";

    private static readonly JsonSerializerSettings settings = new()
    {
        TypeNameHandling = TypeNameHandling.Auto,
        NullValueHandling = NullValueHandling.Ignore,
        ContractResolver = new GbxContractResolver(CanContinue),
        // Json.NET rethrows on every level of nesting without unwinding the stack, which can overflow it. The exception is thrown at the end instead.
        Error = (_, e) =>
        {
            failure ??= ExceptionDispatchInfo.Capture(e.ErrorContext.Error);
            e.ErrorContext.Handled = true;
        }
    };

    /// <summary>
    /// The first exception of the current serialization. Nothing nested is written after it.
    /// </summary>
    [ThreadStatic]
    private static ExceptionDispatchInfo? failure;

    static JsonExtensions()
    {
        settings.Converters.Add(new TimeInt32JsonConverter());
        settings.Converters.Add(new NullableTimeInt32JsonConverter());
        settings.Converters.Add(new StringEnumConverter());
    }

#if NET6_0_OR_GREATER
    [RequiresUnreferencedCode(JsonSerializationRequiresUnreferencedCodeMessage)]
#endif
    public static string ToJson(this Gbx gbx, bool indented = true)
    {
        var json = string.Empty;
        Run(() => json = JsonConvert.SerializeObject(gbx, indented ? Formatting.Indented : Formatting.None, settings));
        return json;
    }

#if NET6_0_OR_GREATER
	[RequiresUnreferencedCode(JsonSerializationRequiresUnreferencedCodeMessage)]
#endif
	public static string ToJson(this CMwNod node, bool indented = true)
    {
        var json = string.Empty;
        Run(() => json = JsonConvert.SerializeObject(node, indented ? Formatting.Indented : Formatting.None, settings));
        return json;
    }

#if NET6_0_OR_GREATER
	[RequiresUnreferencedCode(JsonSerializationRequiresUnreferencedCodeMessage)]
#endif
	public static void ToJson(this Gbx gbx, TextWriter writer, bool indented = true)
    {
        Run(() => CreateSerializer(indented).Serialize(writer, gbx));
    }

#if NET6_0_OR_GREATER
	[RequiresUnreferencedCode(JsonSerializationRequiresUnreferencedCodeMessage)]
#endif
	public static void ToJson(this CMwNod node, TextWriter writer, bool indented = true)
    {
        Run(() => CreateSerializer(indented).Serialize(writer, node));
    }

#if NET6_0_OR_GREATER
	[RequiresUnreferencedCode(JsonSerializationRequiresUnreferencedCodeMessage)]
#endif
	public static void ToJson(this Gbx gbx, Stream stream, bool indented = true)
    {
        using var writer = new StreamWriter(stream);
        Run(() => CreateSerializer(indented).Serialize(writer, gbx));
    }

#if NET6_0_OR_GREATER
	[RequiresUnreferencedCode(JsonSerializationRequiresUnreferencedCodeMessage)]
#endif
	public static void ToJson(this CMwNod node, Stream stream, bool indented = true)
    {
        using var writer = new StreamWriter(stream);
        Run(() => CreateSerializer(indented).Serialize(writer, node));
    }

	private static JsonSerializer CreateSerializer(bool indented)
    {
        var serializer = JsonSerializer.Create(settings);
        serializer.Formatting = indented ? Formatting.Indented : Formatting.None;
        return serializer;
    }

    private static void Run(Action serialize)
    {
        var outerFailure = failure;
        failure = null;

        try
        {
            serialize();
            failure?.Throw();
        }
        finally
        {
            failure = outerFailure;
        }
    }

    private static bool CanContinue()
    {
        if (failure is not null)
        {
            return false;
        }

        try
        {
            // Nodes can be nested deeper than what the current stack is able to write
            RuntimeHelpers.EnsureSufficientExecutionStack();
            return true;
        }
        catch (InsufficientExecutionStackException ex)
        {
            failure = ExceptionDispatchInfo.Capture(ex);
            return false;
        }
    }
}
