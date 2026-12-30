using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace GBX.NET.Generators.Tests;

public partial class GenerationTests
{
    [Test]
    public async Task Generate_GameInterfaces_MemberBodyEditKeepsGeneratedSources()
    {
        var (result, compilation) = RunEdit(
            """
            namespace GBX.NET.Engines.Game
            {
                public partial class Example
                {
                    public int Custom { get => 2; }
                    public int Twice()
                    {
                        return Value * 2;
                    }
                }
            }
            """,
            """
            namespace GBX.NET.Engines.Game
            {
                public partial class Example
                {
                    public int Custom { get => 3; }
                    public int Twice()
                    {
                        // Changed body.
                        return Value + Value;
                    }
                }
            }
            """);

        // The plan keeps syntax from the first compilation. Game symbols must still
        // read the declarations of the edited one.
        await Assert.That(result.Exception).IsNull();
        await Assert.That(result.TrackedSteps["PlannedEngineTypes"].SelectMany(static s => s.Outputs)
            .All(static o => o.Reason == IncrementalStepRunReason.Cached)).IsTrue();
        await Assert.That(result.TrackedSteps["GameSymbols"].SelectMany(static s => s.Outputs)
            .All(static o => o.Reason == IncrementalStepRunReason.Unchanged)).IsTrue();
        await Assert.That(result.TrackedOutputSteps["SourceOutput"].SelectMany(static s => s.Outputs)
            .All(static o => o.Reason is IncrementalStepRunReason.Cached or IncrementalStepRunReason.Unchanged)).IsTrue();
        await AssertSameAsFreshRun(result, compilation);
    }

    [Test]
    public async Task Generate_GameInterfaces_MemberSignatureEditRegenerates()
    {
        var (result, compilation) = RunEdit(
            """
            namespace GBX.NET.Engines.Game
            {
                public partial class Example { }
            }
            """,
            """
            namespace GBX.NET.Engines.Game
            {
                public partial class Example
                {
                    public int Value { get; set; }
                }
            }
            """);

        await Assert.That(result.Exception).IsNull();
        await Assert.That(result.TrackedSteps["PlannedEngineTypes"].SelectMany(static s => s.Outputs)
            .All(static o => o.Reason == IncrementalStepRunReason.Modified)).IsTrue();
        await Assert.That(result.GeneratedSources.Single(static s => s.HintName == "Engines/Game/Example.g.cs").SourceText.ToString())
            .DoesNotContain("public int Value");
        await AssertSameAsFreshRun(result, compilation);
    }

    [Test]
    public async Task Generate_LayoutSavedWithoutChange_KeepsGenerationPlan()
    {
        GeneratorDriver driver = CSharpGeneratorDriver.Create([new GbxGenerator().AsSourceGenerator()], additionalTexts: [incrementalLayout],
            parseOptions: incrementalOptions, driverOptions: new GeneratorDriverOptions(IncrementalGeneratorOutputKind.None, trackIncrementalGeneratorSteps: true));
        var compilation = CreateIncrementalCompilation(CSharpSyntaxTree.ParseText(Support + GameSupport, incrementalOptions));
        driver = driver.RunGenerators(compilation);

        var source = incrementalLayout.GetText().ToString();
        var saved = new Text(incrementalLayout.Path, source);
        driver = driver.ReplaceAdditionalText(incrementalLayout, saved).RunGenerators(compilation);
        await Assert.That(driver.GetRunResult().Results.Single().TrackedSteps["PlannedEngineTypes"].SelectMany(static s => s.Outputs)
            .All(static o => o.Reason == IncrementalStepRunReason.Cached)).IsTrue();

        var changed = new Text(incrementalLayout.Path, source.Replace("int Value", "int Renamed"));
        driver = driver.ReplaceAdditionalText(saved, changed).RunGenerators(compilation);
        var result = driver.GetRunResult().Results.Single();
        await Assert.That(result.TrackedSteps["PlannedEngineTypes"].SelectMany(static s => s.Outputs)
            .All(static o => o.Reason == IncrementalStepRunReason.Modified)).IsTrue();
        await Assert.That(result.GeneratedSources.Single(static s => s.HintName == "Engines/Game/Example.g.cs").SourceText.ToString()).Contains("Renamed");
    }

    [Test]
    public async Task Generate_SymbolGenerators_UnrelatedEditKeepsSources()
    {
        const string source = """
            namespace GBX.NET.Serialization
            {
                public partial interface IGbxReader { string ReadString(); }
                public partial interface IGbxWriter { void Write(string value); }
            }
            namespace GBX.NET.Inputs
            {
                public interface IInput { }
                public readonly partial record struct Accelerate(int Time, bool Pressed) : IInput;
            }
            namespace GBX.NET.Engines.Script
            {
                public partial class CScriptTraitsMetadata { public enum EScriptType { Void, Boolean } }
            }
            """;
        var unrelated = CSharpSyntaxTree.ParseText("class Unrelated { }", incrementalOptions);
        var library = CSharpSyntaxTree.ParseText(source, incrementalOptions);
        var compilation = CreateIncrementalCompilation(library, unrelated);
        GeneratorDriver driver = CSharpGeneratorDriver.Create([new GbxReaderWriterGenerator().AsSourceGenerator(), new GbxReaderAndWriterArrayGenerator().AsSourceGenerator(),
            new InputWithTimeGenerator().AsSourceGenerator(), new CScriptTraitsMetadataMethodGenerator().AsSourceGenerator()],
            parseOptions: incrementalOptions, driverOptions: new GeneratorDriverOptions(IncrementalGeneratorOutputKind.None, trackIncrementalGeneratorSteps: true));
        driver = driver.RunGenerators(compilation);
        await Assert.That(driver.GetRunResult().Results.All(static r => r.Exception is null && r.GeneratedSources.Length > 0)).IsTrue();

        var edited = compilation.ReplaceSyntaxTree(unrelated, CSharpSyntaxTree.ParseText("class Unrelated { int value; }", incrementalOptions));
        driver = driver.RunGenerators(edited);
        foreach (var result in driver.GetRunResult().Results)
        {
            await Assert.That(result.TrackedOutputSteps.SelectMany(static s => s.Value).SelectMany(static s => s.Outputs)
                .All(static o => o.Reason == IncrementalStepRunReason.Cached)).IsTrue();
        }

        driver = driver.RunGenerators(edited.ReplaceSyntaxTree(library, CSharpSyntaxTree.ParseText(source.Replace("Pressed", "Held"), incrementalOptions)));
        await Assert.That(driver.GetRunResult().GeneratedTrees.Any(static t => t.ToString().Contains("new Accelerate(time, Held)"))).IsTrue();
    }

    private static readonly CSharpParseOptions incrementalOptions = new(LanguageVersion.Preview);

    private static readonly Text incrementalLayout = new("Engines/Game/Example.chunkl", "Example 0x03043000\n0x001 [TM10]\n  int Value\n");

    // Runs the generator, replaces the handwritten partial and runs it again on the same driver.
    private static (GeneratorRunResult Result, Compilation Compilation) RunEdit(string before, string after)
    {
        var partial = CSharpSyntaxTree.ParseText(before, incrementalOptions);
        var compilation = CreateIncrementalCompilation(CSharpSyntaxTree.ParseText(Support + GameSupport, incrementalOptions), partial);
        GeneratorDriver driver = CSharpGeneratorDriver.Create([new GbxGenerator().AsSourceGenerator()], additionalTexts: [incrementalLayout],
            parseOptions: incrementalOptions, driverOptions: new GeneratorDriverOptions(IncrementalGeneratorOutputKind.None, trackIncrementalGeneratorSteps: true));
        driver = driver.RunGenerators(compilation);

        var edited = compilation.ReplaceSyntaxTree(partial, CSharpSyntaxTree.ParseText(after, incrementalOptions));
        driver = driver.RunGenerators(edited);
        return (driver.GetRunResult().Results.Single(), edited);
    }

    private static CSharpCompilation CreateIncrementalCompilation(params SyntaxTree[] trees)
    {
        var references = ((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!).Split(Path.PathSeparator)
            .Select(static x => MetadataReference.CreateFromFile(x));

        return CSharpCompilation.Create("Fixture", trees, references, new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));
    }

    private static async Task AssertSameAsFreshRun(GeneratorRunResult result, Compilation compilation)
    {
        var fresh = CSharpGeneratorDriver.Create([new GbxGenerator().AsSourceGenerator()], additionalTexts: [incrementalLayout], parseOptions: incrementalOptions)
            .RunGenerators(compilation).GetRunResult().Results.Single();
        await Assert.That(result.GeneratedSources.Select(static s => s.HintName + "\n" + s.SourceText))
            .IsEquivalentTo(fresh.GeneratedSources.Select(static s => s.HintName + "\n" + s.SourceText));
        await Assert.That(result.Diagnostics.Select(static d => d.ToString()))
            .IsEquivalentTo(fresh.Diagnostics.Select(static d => d.ToString()));
    }
}
