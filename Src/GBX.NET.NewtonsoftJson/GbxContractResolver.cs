using GBX.NET.Components;
using Newtonsoft.Json;
using Newtonsoft.Json.Serialization;
using System.Reflection;

namespace GBX.NET.NewtonsoftJson;

/// <summary>
/// Writes nodes in <c>References</c> without their content, as the properties of their owner already contain it.
/// </summary>
internal sealed class GbxContractResolver(Func<bool> canContinue) : DefaultContractResolver
{
    protected override JsonProperty CreateProperty(MemberInfo member, MemberSerialization memberSerialization)
    {
        var property = base.CreateProperty(member, memberSerialization);

        // Views are generated for every class with node references, without a common type
        if (member.DeclaringType?.Name == "NodeRefView" && property.PropertyType is { } type && property.ValueProvider is { } provider)
        {
            if (typeof(NodeRef).IsAssignableFrom(type))
            {
                property.PropertyType = typeof(StoredReference);
                property.ValueProvider = new StoredReferenceProvider(provider);
            }
            else if (typeof(IEnumerable<NodeRef>).IsAssignableFrom(type))
            {
                property.PropertyType = typeof(StoredReference[]);
                property.ValueProvider = new StoredReferenceProvider(provider);
            }
        }

        // Values without anything nested do not have to be checked
        if (property.PropertyType is { IsValueType: false } && property.PropertyType != typeof(string))
        {
            var shouldSerialize = property.ShouldSerialize;
            property.ShouldSerialize = shouldSerialize is null
                ? _ => canContinue()
                : instance => canContinue() && shouldSerialize(instance);
        }

        return property;
    }

    /// <summary>
    /// The members of <see cref="NodeRef"/> except the node.
    /// </summary>
    private sealed class StoredReference(NodeRef reference)
    {
        public NodeRefKind Kind => reference.Kind;
        public NodeRefState State => reference.State;
        public GbxRefTableNode? Descriptor => reference.Descriptor;
        public GbxRefTableFile? File => reference.File;
        public GbxRefTableResource? Resource => reference.Resource;
        public Exception? Exception => reference.Exception;
    }

    private sealed class StoredReferenceProvider(IValueProvider provider) : IValueProvider
    {
        public object? GetValue(object target) => provider.GetValue(target) switch
        {
            NodeRef reference => new StoredReference(reference),
            IEnumerable<NodeRef> references => references.Select(x => new StoredReference(x)).ToArray(),
            _ => null
        };

        public void SetValue(object target, object? value) => throw new NotSupportedException();
    }
}
