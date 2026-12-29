using GBX.NET.Engines.Game;
using GBX.NET.Engines.Plug;
using GBX.NET.NewtonsoftJson;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace GBX.NET.Tests.Unit.NewtonsoftJson;

public class JsonExtensionsTests
{
    [Test]
    public async Task ToJson_NestedNodes_WritesEachOnce()
    {
        var json = NestedTrees(100).ToJson(indented: false);

        await Assert.That(json.Split("\"Name\":\"Tree").Length - 1).IsEqualTo(100);
    }

    [Test]
    public async Task ToJson_EmbeddedReference_WritesNodeOnlyInProperty()
    {
        var tree = new CPlugTree { Visual = new CPlugVisualSprite(), Children = new List<CPlugTree> { new() } };

        var json = JObject.Parse(tree.ToJson());

        await Assert.That(json["Visual"]).IsNotNull();
        await Assert.That(json["References"]!["Visual"]!["Kind"]!.Value<string>()).IsEqualTo("Embedded");
        await Assert.That(json["References"]!["Visual"]!["Node"]).IsNull();
        await Assert.That(json["References"]!["Children"]![0]!["Kind"]!.Value<string>()).IsEqualTo("Embedded");
        await Assert.That(json["References"]!["Children"]![0]!["Node"]).IsNull();
    }

    [Test]
    public async Task ToJson_ExternalReference_KeepsDescriptor()
    {
        var tree = new CPlugTree();
        tree.References.Shader.SetFile("Test.Material.Gbx");

        var reference = JObject.Parse(tree.ToJson())["References"]!["Shader"]!;

        await Assert.That(reference["Kind"]!.Value<string>()).IsEqualTo("ExternalFile");
        await Assert.That(reference["Descriptor"]!["FilePath"]!.Value<string>()).IsEqualTo("Test.Material.Gbx");
        await Assert.That(reference["File"]!["FilePath"]!.Value<string>()).IsEqualTo("Test.Material.Gbx");
    }

    [Test]
    public async Task ToJson_ReferenceOutsideOfView_KeepsNode()
    {
        var sound = new NodeRef<CPlugSound> { Node = new CPlugSound() };
        var audio = new CGameCtnDecorationAudio { Sounds = new() { ["Wind"] = sound } };

        var json = JObject.Parse(audio.ToJson());

        await Assert.That(json["Sounds"]!["Wind"]!["Node"]).IsNotNull();
    }

    [Test]
    public async Task ToJson_NestedTooDeep_ThrowsCatchableException()
    {
        var exception = RunOnSmallStack(() => NestedTrees(5_000).ToJson(TextWriter.Null));

        await Assert.That(exception).IsTypeOf<InsufficientExecutionStackException>();
    }

    [Test]
    public async Task ToJson_FailureInNestedNode_ThrowsOriginalException()
    {
        // Contains itself through 50 trees
        var tree = NestedTrees(50);
        var last = tree;

        while (last.Children?.Count > 0)
        {
            last = last.Children[0];
        }

        last.Children = new List<CPlugTree> { tree };

        var exception = RunOnSmallStack(() => tree.ToJson(TextWriter.Null));

        await Assert.That(exception).IsTypeOf<JsonSerializationException>();
    }

    [Test]
    public async Task ToJson_AfterFailure_WritesNextNode()
    {
        var tree = new CPlugTree { Name = "Tree" };
        var cyclic = new CPlugTree();
        cyclic.Children = new List<CPlugTree> { cyclic };

        var expected = tree.ToJson();
        Assert.Throws<JsonSerializationException>(() => cyclic.ToJson());

        await Assert.That(tree.ToJson()).IsEqualTo(expected);
    }

    private static CPlugTree NestedTrees(int count)
    {
        var tree = new CPlugTree { Name = "Tree" };

        for (var i = 1; i < count; i++)
        {
            tree = new CPlugTree { Name = "Tree", Children = new List<CPlugTree> { tree } };
        }

        return tree;
    }

    private static Exception? RunOnSmallStack(Action action)
    {
        var exception = default(Exception);
        var thread = new Thread(() =>
        {
            try
            {
                action();
            }
            catch (Exception ex)
            {
                exception = ex;
            }
        }, maxStackSize: 1024 * 1024);
        thread.Start();
        thread.Join();
        return exception;
    }
}
