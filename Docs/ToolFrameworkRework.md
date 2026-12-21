# GBX.NET.Tool rework plan

This page plans a rework of the GBX.NET tool framework: [GBX.NET.Tool](../Src/GBX.NET.Tool/), [GBX.NET.Tool.CLI](../Src/GBX.NET.Tool.CLI/), [GBX.NET.Tool.Razor](../Src/GBX.NET.Tool.Razor/) and [GBX.NET.Tool.StandardIO](../Src/GBX.NET.Tool.StandardIO/). The goal is a framework that parses each input once, runs tool instances in parallel, avoids runtime reflection, and can be shared by more hosts than the console.

**Status:** proposal. Nothing on this page is implemented yet. No performance numbers have been measured.

- [Background](#background)
- [Current problems](#current-problems)
- [Goals](#goals)
- [Target design](#target-design)
- [Phases](#phases)
- [Decisions](#decisions)

## Background

GBX.NET.Tool is the successor of [Gbx Tool API](https://github.com/bigbang1112-cz/gbx-tool-api) (`GbxToolAPI`), whose README says it will be transformed into GBX.NET.Tool with a fairly similar API. Gbx Tool API was split into these packages:

| Package | Purpose |
| --- | --- |
| `GbxToolAPI` | Tool skeleton (`ITool`, `IHasOutput<T>`, `IConfigurable<T>`) and shared features. Referenced by a tool library that should run both in the browser and in the CLI |
| `GbxToolAPI.Client` | Razor web features on top, for running tools in [Gbx Web Tools](https://gbx.tools). A tool can add a `[YourTool].Client` Razor library for its own web UI |
| `GbxToolAPI.Server` | Database and websocket access for tools. Later also server-side runs of tools, such as a Discord bot or REST API endpoints |
| `GbxToolAPI.CLI` | Console host |

A similar split carries over to this framework. `GBX.NET.Tool.Razor` is the successor of `GbxToolAPI.Client`. A new `GBX.NET.Tool.Server` package takes over the idea of server-side runs: it plugs onto a tool and exposes it as a REST API automatically. Sharing one engine between these hosts is the main reason for making it independent of the console.

## Current problems

The current framework works for simple tools such as [GhostExtract](../Samples/Tool/GhostExtract/GhostExtractTool.cs), but several parts lose inputs, waste work, or fail at runtime.

### Binding loses or repeats inputs

- [ToolInstanceMaker](../Src/GBX.NET.Tool.CLI/ToolInstanceMaker.cs) keeps creating instances only while `unprocessedObjects` has items. That list only collects extra matches for the constructor that was already picked. **With a replay and a clip passed to GhostExtract, the clip is never processed.**
- Objects taken by a constructor that later fails stay in `usedObjects`, so other constructors can't use them.
- `Gbx<T>` and collection elements match by exact runtime type. `IEnumerable<Gbx>` never matches, and subclasses don't either.
- Plain node parameters such as `CGameCtnReplayRecord` are not supported, so the [InputExtract](../Samples/Tool/InputExtract/InputExtractTool.cs) sample can't run.
- Constructors are tried in `GetConstructors()` order, which .NET doesn't guarantee.

### Inputs are parsed more than once

- [DirectoryInputArgument](../Src/GBX.NET.Tool.CLI/InputArguments/DirectoryInputArgument.cs) returns a lazy `Select`. Every constructor attempt and every parameter enumerates it again, which reads and parses every file again and creates new objects that `usedObjects` doesn't recognize.
- Files that are not Gbx are read whole into memory as `byte[]`.
- [FileInputArgument](../Src/GBX.NET.Tool.CLI/InputArguments/FileInputArgument.cs) returns an unawaited `Task<byte[]>` for files that are not Gbx.
- A parse error in a file or URL input stops the whole run, while directory inputs log it and continue.

### Reflection fails at runtime

- [ToolFunctionalityResolver](../Src/GBX.NET.Tool/ToolFunctionalityResolver.cs) calls `GetGenericTypeDefinition()` on every interface. A tool that implements `IToolSetup` or `IDisposable` crashes.
- Two `IProductive<>` interfaces need an explicit implementation, which `GetMethods()` doesn't return, so `Single(...)` throws. The parallel produce branch in [ToolConsole](../Src/GBX.NET.Tool.CLI/ToolConsole.cs) can't be reached.
- The reflection path needs `RequiresDynamicCode` and `RequiresUnreferencedCode`, plus a second "Statically" API for AOT builds.

### Outputs and config

- With `DirectOutput = false`, a mutated Gbx keeps its absolute `FilePath`, and `Path.Combine` ignores the output directory. **The original input file gets overwritten.**
- Outputs with the same name overwrite each other. All outputs without a `FilePath` are saved as `Generated.Gbx`.
- The `IProductive` and `IMutative` docs recommend tuples, but [OutputDistributor](../Src/GBX.NET.Tool.CLI/OutputDistributor.cs) only handles `Gbx` and `IEnumerable<object>`.
- [SettingsManager](../Src/GBX.NET.Tool.CLI/SettingsManager.cs) has about 460 lines covering JSON and YAML, static and reflection serialization, and sync and async variants. The `isYmlStatic` checks are inverted, so the static API throws when a YAML static context is set.
- The config is read and rewritten for every tool instance. `--config:key value` overrides are parsed but never applied.
- `ConsoleSettings.json` is rewritten on every start in the executable's folder, so the tool crashes when that folder isn't writable.

### Console host

- `Ctrl+C` isn't connected to the `CancellationTokenSource`, and the process always exits with code 0.
- Errors are printed twice. Errors thrown during a lazy produce escape the `TargetInvocationException` handler and stop the run.
- The update check throws when offline, waits up to the default 100 s timeout, and never compares versions.
- The animated intro runs on every start, also when output is redirected.

### Unused projects and code

- `GBX.NET.Tool.Razor` and `GBX.NET.Tool.StandardIO` are unchanged `dotnet new` templates, but [GBX.NET.slnx](../GBX.NET.slnx) still builds them. The Razor project has a real purpose (see [Background](#background)) but no code yet.
- `ToolArgs`, `DynamicCodeMessages`, `TextData`, `IToolSetup`, `TryCompareVersionAsync` and `IsTypeOrBaseType` are unused.
- None of the tool projects have tests.

## Goals

- Each input is parsed at most once, and inputs that no tool signature accepts are not parsed at all.
- Memory grows with the number of inputs processed at the same time, not with the total number of inputs.
- Tool instances run in parallel by default, with an opt-out for tools that aren't thread-safe.
- Tools can be asynchronous when creating instances, producing and mutating, so they never have to block on a task.
- Binding is deterministic, and inputs that match nothing are reported.
- Tools compile with NativeAOT and trimming without warnings or a second API.
- Invalid tool definitions fail at compile time.
- The engine doesn't depend on the console, so the CLI, the Razor host in Gbx Web Tools and the server host can share it.
- Tools use the same asset paths in all three hosts. Assets of tens of megabytes can be deployed separately and streamed on demand with bounded framework memory.
- The engine also works without a file system and with a single thread, which is the situation in Blazor WebAssembly.
- Binding, planning and output naming are covered by unit tests.

## Target design

### Project layout

| Project | Contents |
| --- | --- |
| `GBX.NET.Tool` | Tool contracts (`ITool`, `IProductive<T>`, `IProductiveAsync<T>`, `IMutative<T>`, `IMutativeAsync<T>`, `IConfigurable<T>`, attributes), descriptor interfaces, the engine (discovery, binding, execution), and shared asset resolution, providers and MSBuild targets |
| `GBX.NET.Tool.Generators` | Source generator that emits a descriptor for each `[Tool]` class |
| `GBX.NET.Tool.CLI` | Console host: argument parsing, path and URL input sources, folder output sink, Spectre.Console logging and progress |
| `GBX.NET.Tool.Razor` | Browser host for Gbx Web Tools: uploaded or selected files as input sources, downloads as output sinks, tool assets fetched from the web, a config editor, and configs stored in browser local storage. Base components for a tool's own `[YourTool].Razor` library |
| `GBX.NET.Tool.Server` | New. Plugs onto a tool and exposes it as a REST API (see [REST API host](#rest-api-host)) |
| `GBX.NET.Tool.StandardIO` | Removed. Stdin and stdout become an input source and an output sink in the CLI |

### How it works

A run goes through four stages. Only the last one parses Gbx bodies.

1. **Discover.** Input sources turn arguments into a flat list of input items. Directories are expanded lazily. An item holds a path or URL and how to open it, not the parsed content.
2. **Identify.** `Gbx.ParseClassIdAsync` reads only the start of each item to get its class ID. Items are grouped by class ID. Items that are not Gbx are recorded without reading them whole. Tools whose signatures take no Gbx or node types skip class ID parsing completely. Non-seekable inputs (stdin, HTTP URLs, multipart uploads) buffer a small prefix or spool to a temporary file with a memory threshold so the Execute stage can read from byte 0 without downloading or losing data.
3. **Bind.** The binder matches the groups against the tool signatures and produces a plan, such as "instance 1: replay A, instance 2: clip B". An item is removed from the pool only after a whole signature is satisfied. Signatures are tried in a fixed order: an explicit `Order` on the attribute first, then more input parameters first, then exact node types, base node types, `Gbx`, and finally `Stream` or `TextReader`. Ties with no `Order` are reported as generator diagnostics. Zero-input signatures run at most once and never loop. Leftover items are reported as warnings.
4. **Execute.** Planned instances run through `Parallel.ForEachAsync` with a configurable degree of parallelism. Each instance parses its own inputs, gets a per-instance `IOutputSink`, creates the tool, runs produce methods before mutate methods, writes outputs as they are yielded, and then releases its references. If a produce method fails, mutate methods are skipped for that instance. The Razor host in Blazor WebAssembly uses a degree of 1, because the browser runs it on one thread.

Collection parameters such as `IEnumerable<Gbx<CGameCtnGhost>>` bind to a single instance that receives all matching items and require at least one match unless optional or nullable. The binder can do this from class IDs alone. Tools that process large folders as a single collection can take `IAsyncEnumerable<Gbx<T>>` (or `IAsyncEnumerable<T>`) so items are parsed lazily as iterated instead of materialized into memory up front.

Hosts register both `Gbx.LZO` and `Gbx.ZLib` at startup. Because `GBX.NET.LZO` is licensed under `GPL-3.0-or-later`, hosts that bundle it directly (`GBX.NET.Tool.CLI`, and potentially `GBX.NET.Tool.Server` and `GBX.NET.Tool.Razor`) must either share that license or let the consuming app wire `Gbx.LZO` itself. LZO decompression thread-safety must be verified under parallel runs in Phase 1.

### Generated tool descriptors

The tool author marks the class with `[Tool]` and makes it `partial`. Nothing else changes in the tool itself. **This is required.** There is no reflection fallback for tools without the generator, and the current `ToolConsole<T>.RunAsync` API is replaced without a compatibility layer.

```cs
[Tool]
public partial class GhostExtractTool : ITool, IProductive<IEnumerable<Gbx<CGameCtnGhost>>>
{
    public GhostExtractTool(Gbx<CGameCtnReplayRecord> gbxReplay, ILogger logger) { ... }
    public GhostExtractTool(Gbx<CGameCtnMediaClip> gbxClip, ILogger logger) { ... }

    public IEnumerable<Gbx<CGameCtnGhost>> Produce() { ... }
}
```

The generator emits a descriptor with the signatures, a factory, and a run method. This is an illustration of the shape, not final API:

```cs
partial class GhostExtractTool : IToolDescriptor<GhostExtractTool>
{
    public static ToolSignature[] Signatures { get; } =
    [
        new([ToolInput.Gbx(CGameCtnReplayRecord.Id), ToolInput.Logger]),
        new([ToolInput.Gbx(CGameCtnMediaClip.Id), ToolInput.Logger]),
    ];

    public static ValueTask<GhostExtractTool> CreateAsync(int signature, object[] args, IToolServices services, CancellationToken cancellationToken) => signature switch
    {
        0 => ValueTask.FromResult(new GhostExtractTool((Gbx<CGameCtnReplayRecord>)args[0], services.Logger)),
        1 => ValueTask.FromResult(new GhostExtractTool((Gbx<CGameCtnMediaClip>)args[0], services.Logger)),
        _ => throw new UnreachableException()
    };

    public static async ValueTask RunAsync(GhostExtractTool tool, IOutputSink sink, CancellationToken cancellationToken)
    {
        foreach (var item in tool.Produce())
        {
            await sink.WriteAsync(item, cancellationToken);
        }
    }
}
```

Creation and running are always asynchronous in the descriptor, so the engine has one code path for synchronous and asynchronous tools (see [Async tools](#async-tools)). For a synchronous tool, the generated code completes synchronously and doesn't allocate a task. `CreateAsync` takes `object[]` (or `ReadOnlyMemory<object>`) rather than `ReadOnlySpan<object>` so generated code can call async factory methods directly.

The descriptor uses static abstract interface members, which .NET 8 and later support. `GBX.NET.Tool.Generators` targets `netstandard2.0` and is packed under `analyzers/dotnet/cs/` inside the `GBX.NET.Tool` NuGet package, so tool authors only need to reference `GBX.NET.Tool`. With it:

- `ToolFunctionalityResolver`, `MethodInfo.Invoke`, `MakeGenericType` and the `TargetInvocationException` handling go away.
- The `RequiresDynamicCode` and `RequiresUnreferencedCode` annotations and the "Statically" methods go away.
- Supported parameter types grow to plain nodes (`CGameCtnReplayRecord`), base node types (plain `T` and covariant `IGbx<T>`), `Gbx`, exact-match `Gbx<T>`, collections and `IAsyncEnumerable<>` of these, `Stream`, `TextReader`, `ILogger`, tool config types (`TConfig : Config`), `IToolAssets` and `CancellationToken`.
- `Gbx<T>` is invariant in `GBX.NET`, so casting a subclass `Gbx<Derived>` to `Gbx<Base>` would fail at runtime. `Gbx<T>` therefore matches exact class IDs only, while plain `T` and `IGbx<T>` match subclasses through `ClassManager.GetBaseClassId` (made public in `GBX.NET`). Using `IClass.Id` and `ClassManager` at runtime avoids baking compile-time subclass ID lists that go stale when `GBX.NET` is updated. The generator emits a diagnostic if a base or abstract node type is used inside `Gbx<T>`.
- Explicit interface implementations work, so a tool can implement several `IProductive<>`, `IProductiveAsync<>`, `IMutative<>` and `IMutativeAsync<>` interfaces. Multiple produce methods on one instance run in declaration order rather than spawning nested `Task.Run` work beyond the configured parallelism.
- `RunAsync` unrolls tuples, `IEnumerable<T>` and `IAsyncEnumerable<T>` statically and dispatches to typed `IOutputSink.WriteAsync` overloads, avoiding runtime `ITuple` boxing and turning unsupported output types into compile-time errors.
- Unsupported parameters, conflicting or ambiguous signatures, and unsupported output types are reported as generator diagnostics.
- The generator can also emit config metadata (property names, types, defaults) and AOT-safe cloning/override helpers. The Razor config editor can then build its form without reflection, which matters for trimmed WebAssembly builds.

`[ToolSequential]` marks a tool whose instances must not run in parallel. Mutate methods of one instance always run in sequence.

### Async tools

A tool can do asynchronous work in every step: creating the instance, producing and mutating. Synchronous and asynchronous members can be mixed in one tool. This is needed for:

- Tool assets, which every host reads asynchronously (see [Access](#access)).
- Tools that download data, such as a map from an exchange site, or that call other async APIs.
- The Razor host in Blazor WebAssembly, where blocking on an unfinished task fails because the browser runs everything on one thread.

The async contracts mirror the synchronous ones. This is an illustration, not final API:

```cs
public interface IProductiveAsync<T>
{
    ValueTask<T> ProduceAsync(CancellationToken cancellationToken);
}

public interface IMutativeAsync<T>
{
    ValueTask<T?> MutateAsync(CancellationToken cancellationToken);
}
```

A constructor can't be asynchronous, so the generator also accepts static factory methods. A public static method marked `[ToolFactory]` that returns `ValueTask<TSelf>` or `Task<TSelf>` is a signature, with the same parameter rules as a public constructor. This example loads an asset before the instance exists, so its fields can stay `readonly`:

```cs
[Tool]
public partial class ClipInputTool : ITool, IProductiveAsync<Gbx<CGameCtnMediaClip>>
{
    private readonly Gbx<CGameCtnReplayRecord> gbxReplay;
    private readonly KeyLayout layout;

    private ClipInputTool(Gbx<CGameCtnReplayRecord> gbxReplay, KeyLayout layout)
    {
        this.gbxReplay = gbxReplay;
        this.layout = layout;
    }

    [ToolFactory]
    public static async ValueTask<ClipInputTool> CreateAsync(
        Gbx<CGameCtnReplayRecord> gbxReplay,
        IToolAssets assets,
        CancellationToken cancellationToken)
    {
        var layout = await assets.GetAsync<KeyLayout>("layout.yml", cancellationToken);
        return new ClipInputTool(gbxReplay, layout);
    }

    public async ValueTask<Gbx<CGameCtnMediaClip>> ProduceAsync(CancellationToken cancellationToken) { ... }
}
```

The constructor is private, so only the factory is a signature.

- **Streamed outputs.** `IAsyncEnumerable<T>` is an output type like `IEnumerable<T>`, from both `Produce` and `ProduceAsync`. Each output is written as soon as it's yielded.
- **Cancellation.** `ProduceAsync`, `MutateAsync` and factories get the run's token. A constructor can take a `CancellationToken` parameter too, so a long synchronous `Produce` or an async iterator can check it.
- **Disposal.** The engine disposes an instance after its run. `IAsyncDisposable` is preferred when a tool implements both it and `IDisposable`.
- **No duplicates.** A tool that implements `IProductive<T>` and `IProductiveAsync<T>` for the same `T` (or the same pair of mutate interfaces) gets a generator error, because it's unclear which one should run.
- **Responsive browser.** Synchronous work still blocks the page in Blazor WebAssembly while it runs. The Razor host yields to the browser between outputs, so a tool that yields many outputs stays responsive. A long single step is better as an async method that awaits now and then.

### Host interfaces

The engine talks to its host through a few interfaces. Their names here are working names. The Razor and Server columns show the intended use and are not designed in detail yet.

| Interface | Responsibility | CLI | Razor | Server |
| --- | --- | --- | --- | --- |
| `IInputSource` | Yields input items and opens their streams | Files, directories, HTTP(S) URLs, stdin | Uploaded or selected files | Files in the HTTP request |
| `IOutputSink` | Receives outputs and stores them | Output folder, stdout | Browser downloads | HTTP response |
| `IConfigStore` | Loads and saves named configs | Files in the config folder | Browser local storage | Config sent with the request, or named configs on the server |
| `IToolAssets` | Resolves the tool's asset paths and opens read-only streams (see [Tool assets](#tool-assets)) | Bundled files, shared folders or HTTP | Same-origin static files or a configured HTTP origin | Bundled files, shared folders or HTTP |
| `IToolProgress` | Receives progress and the final summary | Spectre.Console progress and summary line | UI component | Logs |
| `ILogger` | Logging | Existing `SpectreConsoleLogger` | Browser console or UI | ASP.NET Core logging |

### Outputs

- Strongly-typed `IOutputSink.WriteAsync` overloads handle `Gbx`, `TextData`, `BinaryData`, `byte[]` and `string`. Generated `RunAsync` methods unroll tuples, `IEnumerable<T>` and `IAsyncEnumerable<T>` at compile time, so unsupported output types fail the build instead of warning at runtime.
- `TextData` adds an optional `FilePath` (`TextData(string Text, string? FilePath = null)`), and `BinaryData` carries `ReadOnlyMemory<byte>` (or a `Stream`) with an optional `FilePath` and media type so non-Gbx tools can name their outputs cleanly without materializing large byte arrays. When an output has no path, the sink derives a default name from the instance's primary input file name (falling back to `Generated.<ext>`).
- `IOutputSink` is scoped per planned instance and created after the instance's inputs are parsed, giving the host access to the parsed `GameVersion` and primary input name.
- Outputs are written as the tool yields them, so a lazy `IEnumerable` or an `IAsyncEnumerable` doesn't need to be collected first.
- Output paths are always relative to the output folder. Absolute paths and `..` segments are reduced to the file name.
- Name collisions get a numeric suffix instead of overwriting. Reservation is synchronized across parallel instances and backed by `FileMode.CreateNew` retries on disk so concurrent writes cannot race.
- A failed save is reported for that output, and the run continues.
- Gbx files are saved through a buffered `FileStream` (about 64 KB) without `useAsync`, because `Gbx.Save` writes synchronously.

### Output folder in the CLI

The CLI saves outputs into the user data folder of the game that matches the input, as `GbxToolAPI.CLI` did. A TM2020 replay passed to GhostExtract gives ghosts in the TM2020 user data folder, where the game can open them. The `Output` folder next to the executable is the fallback.

The folder is chosen per planned instance (after its inputs are parsed), in this order:

1. `-o <folder>` from the command line, for all instances.
2. The user data folder of the game that matches the instance's inputs.
3. `Output/` next to the executable (using `AppContext.BaseDirectory`, or the per-user fallback folder when that directory isn't writable, see [Config](#config)).

How the game is matched:

- The CLI looks at the instance's first node input, or the first element of a collection input, like `GbxToolAPI.CLI`. Inputs that are not Gbx don't take part.
- The game comes from `CMwNod.GameVersion`. A node can match several games (for example `MP4 | TM2020`), so the games are tried in the order `GbxToolAPI.CLI` used: TM2020, Trackmania Turbo, ManiaPlanet (`MP1 | MP2 | MP3 | MP4`), Trackmania Forever (`TMF`, covering both United and Nations Forever).
- Only games with a stored installation count. If the first matching game isn't installed, the next one is tried. `GbxToolAPI.CLI` fell back to `Output/` right away in that case. On Linux and macOS (or when no installation is stored), the CLI falls back cleanly to `Output/`.
- The user data folder is read from the `Nadeo.ini` of the installation, once per run. Installations come from the same detection and stored paths as [Deploying assets into games](#deploying-assets-into-games), so a non-interactive run never prompts and uses `Output/` when nothing is stored.

Output paths stay relative to the chosen folder, with the rules above. A tool picks a game subfolder through its output path, such as `Replays/GhostExtract/<name>.Replay.Gbx`, and the same relative path is used under `Output/` or `-o`. **`DirectOutput` defaults to `false`** (previously `true` in `ConsoleSettings`), so game subfolder paths are preserved instead of being flattened into the root of the user data folder.

The summary line names the folder (or folders) the outputs went to, because they are no longer next to the executable. A `ConsoleSettings` option turns game folders off for users who always want `Output/`.

### Config

- Tools can accept their `TConfig` (where `TConfig : Config`) directly as a constructor or `[ToolFactory]` parameter so config values are available during initialization and deserialization produces a fresh instance directly. `IConfigurable<T>` is either removed or updated to support `init`/`set` rather than mutating an existing getter-only property through reflection.
- One `IConfigSerializer`, chosen when the host starts. **YAML is the default**, and JSON is available as an option. This replaces the method combinations in `SettingsManager`.
- Both formats stay AOT-safe without a reflection path. Because Roslyn source generators cannot chain into `System.Text.Json` or `YamlDotNet` source generators, the tool either declares its own static serializer context (verified by a generator diagnostic) or relies on `GBX.NET.Tool.Generators` emitting AOT-safe config serialization, cloning and `--config:key value` override helpers directly.
- Both formats get converters for common GBX.NET types, as `GbxToolAPI` had for `Vec2`, `Vec3`, `Vec4`, `TimeInt32`, `TimeSingle` and `CultureInfo`.
- `ConsoleSettings` uses the same format as the tool config.
- Where named configs are stored is up to the host's `IConfigStore`, so the CLI, the browser and the server only differ in storage, not in config logic.
- The config is loaded once per run, `--config:key value` overrides are applied (via generated setters or by patching the parsed document before deserializing), and each instance gets its own copy via a generated clone or re-deserialization from the patched buffer.
- The file is written only when it's missing or its contents would change.
- Decide the fate of `IComplexConfig` and `[ExternalFile]` in Phase 3: either remove `IComplexConfig` in favor of `IToolAssets` plus `[ExternalFile]` (with explicit storage mapping for browser local storage and REST requests), or simplify `IComplexConfig` to async AOT-safe reads only.
- `--config <name>` resolves to the `Config/<name>/` folder and fails with a clear message if it doesn't exist.
- Settings and configs stay next to the executable (`AppContext.BaseDirectory`) by default, as today. Most tools are downloaded as a zip and used by dragging files onto the executable, and the `Config` folder next to it is easy to find and edit.
- When the executable's folder isn't writable (Program Files, a `dotnet tool` install, a package manager), the CLI falls back to a per-user folder (`Environment.SpecialFolder.ApplicationData`, for example `%APPDATA%\<ToolName>\` on Windows) and prints one line with the path it uses.
- Settings files are written only when they're missing or would change, which removes most of the startup writes.

### Tool assets

Tool assets are read-only files a tool needs at runtime, such as lookup tables, templates, images or data files of tens of megabytes. The tool opens the same logical path, such as `sub/data.yml`, in the CLI, in Gbx Web Tools and on a server. User-editable config goes through `IConfigStore`.

#### Asset sets and providers

A tool's asset catalog maps its logical paths to an asset set ID, a version and a relative file path within the set. A set is an immutable collection of files at a given version. The tool's `Assets` folder supplies a bundled set by convention, identified by the tool's `PackageId` and version. A tool can also declare external sets in a small manifest. Several tools can reference the same set version, such as `CommonTextures/3`, and use one deployment of the files. Each tool can choose its own logical paths for those files. Duplicate logical paths within a tool are reported during catalog generation.

`GBX.NET.Tool` resolves the catalog and provides shared file and HTTP readers. The host supplies the location of each set. One tool can use files from several sets, and a set can move from a shared folder to HTTP without changing the tool code. The provider opens an asset on demand using its set-relative path. A missing set or file reports the tool, logical path and set version, so the host can report where to install or publish it.

| Host | Bundled assets | External asset sets |
| --- | --- | --- |
| CLI | `Assets/<path>` next to the executable | A configured local root or HTTP base URL |
| Server | `Assets/<ToolId>/<path>` in the app's output folder, outside the web root | A configured local or mounted root, or HTTP base URL |
| Razor | `_content/<ToolId>/Assets/<path>` over HTTP | A configured same-origin path or a static origin or CDN that permits browser requests |

External roots point to a specific set version, for example `<shared-root>/CommonTextures/3/`. Local and HTTP deployments of that set contain the same files at the same relative paths. A deployment can point the CLI and server at a shared directory and serve that directory over HTTP for Razor if the set is intended for browser access. Hosts validate relative paths and keep lookups inside the configured root. Publishing a new version uses a new root or URL so existing tools and caches keep resolving the version they expect.

#### Packaging

Keep small assets needed by most installs in `Assets/`. A target from `GBX.NET.Tool` turns `Assets/**` into `GbxToolAsset` items carrying the tool ID and the relative path. Choose external sets for large or shared data that should have its own deployment. The tool package and app publish carry the declarations for external sets, and the files are installed or published separately. Builds and startup can use the catalog without fetching those files.

The items reach a host in two ways:

- **Project reference.** `GBX.NET.Tool` adds a `GetGbxToolAssets` target to the tool project. The host targets call it on each project reference with the `MSBuild` task, the same way the SDK collects copy-to-output files from referenced projects.
- **Package reference.** On pack, the `GBX.NET.Tool` targets put the files in a `gbxassets/` folder of the package and generate `buildTransitive/<PackageId>.props`, which declares the `GbxToolAsset` items with paths into that folder. The items then exist in every project that references the package, directly or transitively.

The host targets place bundled files using the layouts above:

- The CLI and server share a copy target that adds the items as `None` with `CopyToOutputDirectory` and `CopyToPublishDirectory` set to `PreserveNewest`. The CLI sets `Link` to `Assets/<path>` and fails the build if multiple bundled files map to the same destination. The server sets `Link` to `Assets/<ToolId>/<path>` so it can host several tools with the same asset path.
- The Razor targets add the items as `Content` linked to `wwwroot/_content/<ToolId>/Assets/<path>`, which the web app's static web assets SDK picks up. The `Assets/` segment keeps tool assets apart from assets such as CSS and scripts in the tool's Razor UI library.
- The host targets act only in app projects (`OutputType` is `Exe`). They are in `buildTransitive/`, so a web app gets them through a tool's Razor UI library, while the Razor UI library doesn't take the assets into its own `wwwroot`.
- `GbxToolAssetsEnabled=false` turns the targets off for a project.

#### Why not static web assets in every host

An earlier draft registered `Assets/**` as static web assets in every tool library and imported the static web assets SDK into plain libraries and console apps from the package props. A scratch prototype with .NET SDK 11.0.100 showed that it works, but it brought a web concept into apps that only need files copied:

- The SDK copies static web assets only on publish and only to `wwwroot`. The CLI needed targets that removed those copies through private item names (`_PublishStaticWebAssetsPreserveNewest` and two more) and deleted the generated endpoints manifest.
- A tool package lost its assets unless a target ran before NuGet's private `_LoadPackInputItems` target.
- Razor libraries needed a check of the private `_RazorSdkImportsMicrosoftNetSdkStaticWebAssets` property to avoid MSB4011 duplicate import warnings.
- An `Assets` file and a `wwwroot` file with the same name failed the build unless the `Assets/` segment was kept in the path.

The current design depends only on public MSBuild items and NuGet's `buildTransitive/` folder. NuGet `contentFiles` were not used either, because they copy into every consumer, can't carry the tool ID, and don't land in a web app's `wwwroot`.

#### Prototype checks

The current design needs its own prototype. These checks are open:

- A CLI gets `Assets/<path>` after build and after publish (also single-file), with the tool as a project reference and as a package reference. A CLI build with two bundled files targeting the same path reports a collision.
- The generated `buildTransitive/` props reach a CLI that references the tool package only transitively.
- A Blazor WebAssembly app publishes the linked `Content` items to `wwwroot/_content/<ToolId>/Assets/` and fetches them at runtime.
- A tool library that is also a Razor class library builds without warnings or asset conflicts.
- A server reads bundled files from `Assets/<ToolId>/` during development and after publish. In Server and Razor, two tools with the same bundled asset path resolve their own files.
- Two sample tools share a versioned external set containing a 50 MiB asset. The package and app publish contain the declarations only. Both tools read the same bytes from a shared directory in the CLI and server and from HTTP in Razor. Exercise the HTTP provider on the CLI and server too.
- Verify that the framework starts returning bytes before a throttled HTTP download completes. Compare peak memory for a small asset and the 50 MiB asset at the same concurrency to catch whole-file buffering. Cancel a read, verify disposal of the underlying resources, then reopen the asset. Check browser streaming on the supported WebAssembly targets, including `SetBrowserResponseStreamingEnabled(true)` on `HttpRequestMessage` and `HTTP HEAD` / CORS behavior for `ExistsAsync`.
- Confirm single-file CLI publishes resolve `Assets/` via `AppContext.BaseDirectory` rather than `Assembly.Location`.

A CI test that packs a sample tool and builds and publishes a sample CLI, server and web app against it covers these checks and catches regressions.

#### Access

A tool or its Razor UI reads assets through `IToolAssets`, scoped to that tool. This is an illustration, not final API:

```cs
public interface IToolAssets
{
    ValueTask<Stream> OpenAsync(string path, CancellationToken cancellationToken = default);
    ValueTask<T> GetAsync<T>(string path, CancellationToken cancellationToken = default);
    ValueTask<bool> ExistsAsync(string path, CancellationToken cancellationToken = default);
    string? GetUrl(string path);
}
```

- `OpenAsync` is the primary API and opens a fresh read-only stream per caller. The caller disposes it. Tools must handle forward-only streams because the HTTP provider can open a response before the body is downloaded. The provider streams response bodies in WebAssembly too (via `SetBrowserResponseStreamingEnabled(true)`), and disposes the HTTP response along with its stream. Opening and subsequent reads support cancellation.
- `GetAsync<T>` is a convenience for small structured assets. Its serializer is chosen by the asset's file format (`.yml`/`.yaml` vs `.json`) rather than the host's user-config format, so a host configured for JSON still reads `"layout.yml"` properly. It uses AOT-safe source-generated contexts, materializes the object, and enforces a configurable byte limit during the read, including when the size is unknown up front. Tools that process large assets use `OpenAsync` with incremental reads.
- `ExistsAsync` checks availability through the provider without reading the full payload (with a fallback or clear error if an HTTP origin blocks `HEAD`). `GetUrl` resolves published URLs for Razor components, such as `<img src="...">`, without fetching the asset. It returns `null` when the resolved asset has no browser URL.
- The tool receives `IToolAssets` as a parameter of a constructor or an async factory, like `ILogger`. The generator recognizes the parameter type. A tool's Razor UI gets the same instance from dependency injection.
- Reading needs an `await`, so a tool reads assets in an async factory, `ProduceAsync` or `MutateAsync` (see [Async tools](#async-tools)). The generator warns when a tool takes `IToolAssets` but has none of these, because blocking on the read fails in the browser.
- This replaces the static `AssetsManager<TTool>` from `GbxToolAPI`, which switched between the file system and a web callback with a `RunsViaConsole` flag.

#### Large assets and reuse

- Fetch assets on first use and keep framework buffering bounded per open stream. Local rereads open the existing files. Browser rereads use HTTP caching with immutable URLs for versioned sets and revalidation for bundled URLs that stay the same between releases. Keep large files out of the web app's startup or offline precache lists.
- CLI and server deployments that need repeated or seekable reads can provision the set in a shared directory and use the file provider. An HTTP-only deployment can reopen the stream for another pass. A tool that needs seeking in every host must choose its own format or storage strategy and account for that memory or storage use.

#### Generated asset catalog

The `GBX.NET.Tool` targets pass the bundled asset paths and external set declarations to the generator. The generator reads the declarations and file metadata only, so compilation can run with the external files absent. It emits:

- Constants for the asset paths, so a typo in a path becomes a compile error.
- A catalog in the tool descriptor, with the logical paths, set IDs, versions and relative file paths. Hosts can validate set configuration without opening asset streams, and the REST host can describe the tool's assets.

Generated path constants are optional. Tools can also use string paths to look up declared assets.

#### Deploying assets into games

Some assets are meant to be used by the game itself, so they have to be in the game's user data folder. `GbxToolAPI.CLI` copied them there, and the new CLI keeps that.

How it worked in `GbxToolAPI.CLI`:

- On first start, it looked for Trackmania Forever, ManiaPlanet, Trackmania Turbo and Trackmania (2020) in common installation paths, asked the user to confirm each one, and stored the paths in its console settings.
- It read `Nadeo.ini` in each installation to find the user data folder.
- It copied the tool's assets there, skipping `.webp` files for Trackmania Forever and `.png` files for the other games, and skipping paths marked with `[ToolAssetsIgnoreIngame]`.
- The tool could change the target path per game with a static `RemapAssetRoute(route, isManiaPlanet)` method.
- `-updateassets` copied the assets again.

The new CLI keeps this behavior with these changes:

- **Detection** uses the installation path candidates in [Game installation paths](../.agents/game-installation-paths.md), including Steam and Ubisoft Connect folders, and checks for the game executable. Confirmed paths are stored in `ConsoleSettings`.
- **Prompts only in interactive runs.** With `--no-pause` or redirected input, the CLI never waits for an answer. It uses the stored paths and skips deployment if none are stored.
- **The tool decides what goes where.** The generator wires an optional static method on the tool, such as `static string? GetGameAssetPath(string assetPath, GameInstallation game)`, which returns the target path inside the user data folder, or `null` to skip the asset for that game. This replaces `RemapAssetRoute` and `[ToolAssetsIgnoreIngame]`. Without the method, nothing is deployed, so a tool's assets don't end up in game folders by accident.
- **No silent overwrites of user files.** The CLI keeps a small manifest of the files it deployed (path and hash) in its settings folder. It updates files it deployed before, and asks before replacing a file it didn't create (or skips it in non-interactive runs).
- **When it runs.** On first setup, when the manifest's stored tool/set version or SHA-256 content hash differs from the current asset (more reliable than file timestamps across zip extracts and HTTP sets), and on `--update-assets`.
- **Copy through the same provider.** Open each selected asset through `IToolAssets` and stream it to a temporary file in the destination directory. Verify optional SHA-256 checksums declared in external set manifests while streaming. Replace the destination and update the deployment manifest after a successful copy, cleaning up partial files on failure or cancellation.

### REST API host

`GBX.NET.Tool.Server` plugs onto a tool and exposes it over HTTP without tool-specific server code. REST is the first target. Another protocol can be added later if it suits a use case better.

This illustrates the intended shape, not final API:

```cs
var builder = WebApplication.CreateBuilder(args);
builder.Services.AddGbxTools();

var app = builder.Build();
app.MapTool<GhostExtractTool>("/ghost-extract");
app.Run();
```

- A `POST` request carries the input files as `multipart/form-data`. Uploaded files are spooled safely (for example via `FileBufferingReadStream` with a memory cap and guaranteed temp-file cleanup) and uploaded filenames are sanitized before use. Config can be sent with the request, or a read-only named config on the server can be selected (validated against path traversal).
- The response contains the outputs:
  - **No outputs** return `204 No Content`.
  - **One output** is returned as the file itself, with its name in `Content-Disposition`.
  - **Several outputs** are returned as a zip (`application/zip`). Entry names are the output paths, with the same rules as the CLI: relative only, no `..` segments, and a numeric suffix on name collisions.
  - Errors before streaming starts return a problem details JSON response (`application/problem+json`), including which inputs didn't match the tool.
- Because HTTP headers cannot change once response streaming starts, the sink buffers only the first output until either the run completes (sending `204` or the raw file) or a second output arrives (starting `application/zip`, writing outputs 1 and 2, and serializing subsequent entries onto `ZipArchive` across parallel instances). Callers can also send `Accept: application/zip` to stream a zip from the first output without buffering it. If an error occurs after zip streaming has started, the response is aborted and logged.
- The generated descriptor already lists the accepted inputs, so the endpoint can describe them in OpenAPI without reflection.
- The host enforces limits: upload size, number of inputs, decompressed Gbx / memory limits (protecting against LZO decompression bombs), run time and concurrent runs.

### Console host

- `Ctrl+C` cancels the run. The exit code is 0 for success, nonzero for failures or for inputs that didn't match.
- The intro isn't animated when output is redirected or `--skip-intro` is used. Arguments and the command line respect `HidePath`.
- Per-step messages move to Debug. A run ends with one summary line, for example `12 inputs, 9 instances, 18 outputs, 1 failed, 3.4 s`.
- Unknown flags and paths that don't exist produce a warning.
- `--direct-output` gets an opposite flag, or the setting changes to an option with explicit values.
- Stdin becomes one input item that is identified like a file (a Gbx stream or text), not two arguments reading the same data.
- Stdout output is selected with `-o -` or `--stdout`. When writing to stdout, all logs, intro, progress, summary and update notices go to `stderr` so piped data stays clean. A single output writes directly to stdout, while multiple outputs fail with a clear error unless the caller explicitly requests a zip stream.

### Auto-updater

Tools distributed as standalone downloads should be able to check for and apply updates without external installers, while respecting package-managed installs and scripted runs.

- **Update sources.** `GBX.NET.Tool.CLI` defines a small `IToolUpdateSource` abstraction so tools are not locked into one host.
  - **Immutable GitHub Releases (default).** The typical release channel is an immutable GitHub Release, read through a `System.Text.Json` source-generated provider (replacing `ToolUpdateChecker` and fixing the `prerelease` JSON field and `GitHubJsonContext` namespace). Because immutable releases lock tags and assets after publish and expose native SHA-256 asset digests (`assets[].digest`), the provider can verify downloads directly from release metadata (falling back to a `SHA256SUMS` or manifest asset for non-immutable releases) and optionally warn or require `immutable: true`.
  - **Static HTTP manifest feed.** A built-in JSON manifest provider lets a tool host releases on its own domain (such as `gbx.tools`), object storage, or any static web server without GitHub API rate limits. The manifest lists version, prerelease flag, release notes URL, RID-keyed download URLs, and SHA-256 digests.
  - **Custom sources.** A tool can plug in its own `IToolUpdateSource` in host options for other platforms (GitLab, Codeberg/Forgejo, NuGet feeds, local network shares, or a custom API).
  - All sources share the same SemVer comparison against the tool's informational version, prerelease filtering (skipped unless the current build is a prerelease or `--prerelease` is passed), and RID asset matching (`win-x64`, `linux-x64`, `osx-arm64`, and so on).
- **Distribution awareness.** Just like `GbxCLI`'s `CliDistribution` assembly metadata, a tool can tag its distribution channel (`standalone`, `dotnet-tool`, `winget`, `scoop`, `homebrew`). Only `standalone` builds self-update. Package-managed installs print the appropriate upgrade command instead of overwriting managed files, and unversioned development builds skip updates.
- **Safe verified replacement.** Before replacing anything, the updater verifies the downloaded archive or binary against the SHA-256 digest from the update source (such as GitHub's native immutable asset digest, a JSON manifest entry, or a `SHA256SUMS` file). It extracts into a staging directory next to the executable (same volume for atomic moves), preserves user files (`Config/`, `ConsoleSettings.*`, `Output/`), and replaces only the tool binaries and bundled `Assets/`.
  - On Windows, the running executable is renamed to `<name>.old` before moving the new binary into place, and leftover `*.old` files are cleaned up on the next startup.
  - On Linux and macOS, files are replaced atomically and executable permissions are preserved.
  - If moving any file fails mid-swap, `.old` backups are restored so the install is not left broken. If `AppContext.BaseDirectory` is not writable (for example `Program Files`), self-update is skipped and the release URL is printed instead.
- **UX and triggers.**
  - A normal run starts a background update check with a short timeout (about 3 s), prints a compact notice only if a newer version is ready, and prints one dim line on failure. It never self-updates silently during a normal or non-interactive run, so scripts and CI stay predictable.
  - `--update` downloads, verifies and applies the latest compatible release. `--check-update` checks without applying.
  - In an interactive console, an optional `ConsoleSettings` flag can prompt `Update now? [y/N]` when a newer version is found.
  - After an update, the next startup automatically sees the new tool version and asset hashes and refreshes any game-deployed assets through the existing manifest check.
- **Other hosts.** `GBX.NET.Tool.Razor` updates through normal web deployment and versioned asset caching rather than self-modifying binaries. `GBX.NET.Tool.Server` never self-updates (servers deploy via containers or CI), though it can optionally log an update notice at startup.

## Phases

Each phase leaves the framework working and releasable.

### Phase 0: baseline

1. Add a `GBX.NET.Tool.Tests` project.
2. Write tests that describe current behavior and the bugs listed above, marked as expected failures where needed.
3. Measure a run of GhostExtract over a large replay folder and a mixed folder (replays, clips, and non-Gbx files) for time, peak memory, files opened, and files parsed, and record the numbers on this page.

### Phase 1: engine split and pipeline

1. Move discovery, binding and execution into `GBX.NET.Tool` behind the host interfaces. Keep the temporary reflection signature shim isolated behind `IToolDescriptor` (or an internal signature provider) so Phase 2 is a clean swap.
2. Expose `ClassManager.GetBaseClassId` (or `IsSubclassOf`) in `GBX.NET`, implement the identify stage with `Gbx.ParseClassIdAsync` (including prefix/spool handling for non-seekable inputs and skipping identify for non-Gbx tools), and implement the plan-based binder.
3. Run planned instances in parallel with a configurable limit and `[ToolSequential]`. Register `Gbx.ZLib` alongside `Gbx.LZO` and verify LZO thread-safety under concurrent runs.
4. Port the CLI to `IInputSource` and per-instance `IOutputSink`, including atomic collision naming and safe output paths.
5. Fix cancellation, exit codes, double error output and per-output error handling.

**Done when** the mixed replay and clip case processes both inputs, each file is parsed once, the binder tests pass, and the Phase 0 measurement is repeated.

### Phase 2: source generator

1. Add `GBX.NET.Tool.Generators` (`netstandard2.0`, packed into `GBX.NET.Tool`'s `analyzers/dotnet/cs/`) with `[Tool]` and the descriptor interfaces.
2. Generate signatures (using `IClass.Id` and `ClassManager`), factories and statically dispatched `RunAsync` methods, including plain node, `IGbx<T>` base type, exact `Gbx<T>`, collection and `IAsyncEnumerable<>` parameters.
3. Add the async contracts (see [Async tools](#async-tools)): `IProductiveAsync<T>`, `IMutativeAsync<T>`, `[ToolFactory]` methods, `CancellationToken` parameters, `IAsyncEnumerable<T>` outputs, and disposal through `IAsyncDisposable` and `IDisposable`.
4. Add diagnostics for unsupported parameters, `Gbx<BaseType>` invariance issues, ambiguous/conflicting signatures, unsupported output types, and sync and async interfaces implemented for the same type, backed by Roslyn generator tests.
5. Switch the engine to descriptors and remove `ToolFunctionalityResolver`, the reflection annotations and the Phase 1 reflection shim. No reflection fallback is kept.
6. Publish a sample tool with NativeAOT and check that the build has no trim or AOT warnings.

**Done when** both samples build through the generator, InputExtract runs, a sample with an async factory and `ProduceAsync` runs, the generator tests pass, and the AOT sample publishes cleanly.

### Phase 3: config, outputs and CLI polish

1. Replace `SettingsManager` with `IConfigSerializer` (YAML by default, JSON optional, both AOT-safe), support constructor/factory injection of `TConfig`, add the GBX.NET type converters, AOT-safe overrides and cloning, write-on-change, and resolve `IComplexConfig` / `[ExternalFile]`.
2. Add typed `IOutputSink` writers for `TextData` (with optional `FilePath`), `BinaryData`, `byte[]` and `string`, with primary-input fallback naming, plus the CLI stdout sink (`-o -` / `--stdout`) routing all non-output messages to `stderr`.
3. Implement the CLI auto-updater (see [Auto-updater](#auto-updater)): `IToolUpdateSource`, built-in providers for immutable GitHub Releases (using native asset digests with checksum-file fallback) and static HTTP JSON manifests, RID asset matching, SHA-256 verification, staged replacement with `.old` cleanup and rollback, `ToolDistribution` checks, and `--update` / `--check-update` / `--prerelease` flags, covered by unit tests for version comparison, checksum verification and staging/rollback.
4. Update the intro, logging levels, summary line, `DirectOutput` default (`false`) and argument warnings.
5. Add the per-user fallback for settings and configs when `AppContext.BaseDirectory` isn't writable.

### Phase 4: cleanup

1. Remove `GBX.NET.Tool.StandardIO`.
2. Remove the template code from `GBX.NET.Tool.Razor` (`ExampleJsInterop`, `ToolComponent`, `background.png`) and keep the project out of the build until Phase 5c.
3. Remove the unused types listed above.
4. Update the package READMEs (framework list, usage example with `[Tool]`) and release notes (with follow-up updates as Phases 5 and 6 land).

### Phase 5a: shared tool assets and packaging

1. Prototype the asset catalog, packaging and streaming providers. Run the [prototype checks](#prototype-checks) with a sample ASP.NET Core app for server-side asset access.
2. Ship the bundled asset targets (see [Packaging](#packaging)) and the shared copy targets for CLI and server apps.
3. Generate the asset catalog and path constants from the bundled paths and external set declarations.
4. Add the tool-scoped `IToolAssets` resolver (dispatching `GetAsync<T>` by asset format), shared file and HTTP providers, optional SHA-256 verification for external sets, and CLI configuration for external set locations.
5. Add the CI fixture that packs a sample tool and tests project and package references, both asset delivery modes, and streaming a 50 MiB asset.

**Done when** a sample tool reads bundled and external assets from both project and package references through file and HTTP providers, and the 50 MiB streaming checks pass.

### Phase 5b: CLI game integration

1. Add game installation detection and `Nadeo.ini` parsing to the CLI, with clean fallback on non-Windows platforms.
2. Save CLI outputs into the user data folder of the matching game (see [Output folder in the CLI](#output-folder-in-the-cli)), with tests for the game order (`TM2020`, `TMT`, `MP1-4`, `TMF`) and the fallbacks.
3. Add game asset deployment to the CLI with the generated `GetGameAssetPath` hook, streamed copies, version and SHA-256 manifest checks, and `--update-assets`.

**Done when** GhostExtract writes ghosts into the matching game's user data folder by default and a tool with `GetGameAssetPath` deploys and updates assets safely without overwriting user files.

### Phase 5c: browser host (`GBX.NET.Tool.Razor`)

1. Rebuild `GBX.NET.Tool.Razor` as the browser host for Gbx Web Tools. Link bundled files into `wwwroot/_content/<ToolId>/Assets/`, reuse the HTTP provider with `SetBrowserResponseStreamingEnabled(true)` for bundled and external sets, and expose published URLs to components through `GetUrl`.
2. Extend the Phase 5a CI fixture to build and publish a Blazor WebAssembly app against the packed sample tool.
3. Add input sources for uploaded files, download output sinks, a local storage `IConfigStore`, and a config editor built from the generated config metadata.
4. Add base components that a tool's own `[YourTool].Razor` library can extend.

**Done when** the same sample tool runs in Gbx Web Tools with bundled and external assets, browser streaming passes with the 50 MiB asset, and its config editor renders without reflection.

### Phase 6: REST API host

1. Add `GBX.NET.Tool.Server` with `MapTool<T>` for ASP.NET Core. Wire server configuration into the shared asset resolver and reuse the copy targets, file provider and HTTP provider. Run the CI asset fixture against the server host.
2. Map multipart uploads (spooled with sanitized filenames) to input sources, and outputs to the response (buffering only output 1 so 0 returns `204`, 1 returns the file, and 2+ streams a serialized zip, or streaming immediately when `Accept: application/zip` is sent).
3. Describe the accepted inputs in OpenAPI from the generated descriptor.
4. Add limits for upload size, number of inputs, decompressed Gbx / memory limits, run time, concurrent runs and named config validation, with `WebApplicationFactory` integration tests.

**Done when** GhostExtract can be called over HTTP with a replay and returns its ghosts, and the server passes the same bundled and external asset checks as the other hosts.

## Decisions

These are the design choices for the rework. The revised asset design still needs the checks in [Prototype checks](#prototype-checks).

| Question | Decision |
| --- | --- |
| Breaking changes | Allowed. Tools must be `partial` with `[Tool]`, and `ToolConsole<T>.RunAsync` can change without keeping the old API |
| Reflection fallback | Not kept. The generator is required |
| Config format | A choice of format, with YAML as the default and JSON as an option |
| Razor scope | Tool assets come first. The web app can use its bundled files and externally hosted sets through the shared asset resolver |
| Server scope | `GBX.NET.Tool.Server` plugs onto a tool and exposes it as an automatic REST API (or another protocol that suits better). It is not related to [GbxDiscordBot](../Tools/GbxDiscordBot/) |
| Settings location | Next to the executable by default, as today. Per-user folder only as a fallback when the executable's folder isn't writable, with the used path printed |
| Asset packaging | The tool's `Assets` folder is bundled by convention. Versioned external sets can be deployed once and shared across tools and hosts. Razor publishes bundled files as static web assets (see [Packaging](#packaging)) |
| Asset reads | All hosts use `IToolAssets` and shared providers. Large assets use on-demand streams. Hosts reuse local files and browser HTTP caching (see [Large assets and reuse](#large-assets-and-reuse)) |
| Async support | Tools can be asynchronous when creating instances, producing and mutating (see [Async tools](#async-tools)) |
| Asset deployment into games | Kept. The CLI copies tool assets into the game's user data folder, as `GbxToolAPI.CLI` did (see [Deploying assets into games](#deploying-assets-into-games)) |
| REST outputs | Several outputs are returned as a zip. A single output is returned as the file itself |
| Default output folder | The CLI saves outputs into the user data folder of the game that matches the input, as `GbxToolAPI.CLI` did. `-o` overrides it, and `Output/` next to the executable is the fallback (see [Output folder in the CLI](#output-folder-in-the-cli)) |
| Standard I/O | `GBX.NET.Tool.StandardIO` is removed. Stdin and stdout (`-o -` / `--stdout`, with logs routed to `stderr`) live in `GBX.NET.Tool.CLI` |
| Auto-updater | Built into `GBX.NET.Tool.CLI` for `standalone` builds behind `IToolUpdateSource`, with immutable GitHub Releases as the default provider, a built-in static HTTP JSON manifest provider, and custom provider support. Downloads use SHA-256 verification, staged replacement and rollback (`--update`). Package-managed installs print the manager's upgrade command instead, and non-interactive runs never self-update silently (see [Auto-updater](#auto-updater)) |
