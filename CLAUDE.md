# CLAUDE.md

## What this repo is

A personal fork of `realm-dotnet` (upstream is no longer maintained), being reshaped into a **MAUI-only** local database library. It may be renamed and republished as `Plugin.Maui.Realm`. The only target that matters is .NET MAUI on Android, iOS and Windows. If something does not serve MAUI, it is a candidate for removal.

Remote: `origin` is the user's own fork (`aminparsa18/realm-dotnet`), branch `main`.

## Direction and decisions already made

- **Tree-shake aggressively.** Removed so far: Unity, UWP/Windows Store, Xamarin, Avalonia, tvOS, netstandard/net6/net8 targets, the legacy IL weaver (`Realm.Fody`, `Realm.Weaver`, `Tests/Weaver`), and the `RealmObject` / `EmbeddedObject` base classes. Model classes use the source generator style only: `partial class X : IRealmObject` / `IEmbeddedObject`.
- **Target frameworks:** `Realm` library is `net10.0` (so apps on 10 and 11 can both use it). Tests, `Tests.Maui`, `QuickJournal` and `Benchmarks.Maui` are `net11.0`. `Realm.SourceGenerator` must stay `netstandard2.0` (Roslyn requirement).
- **Mac Catalyst is dropped** from the MAUI projects for now.
- **Central package management:** all versions live in `Directory.Packages.props`. Project files use `<PackageReference Include="X" />` with no version. Per-project exceptions use `VersionOverride` (the source generator tests pin NUnit 3.14.0 because the Roslyn testing library breaks on NUnit 5).
- **Analyzers: built-in .NET analyzers only, no StyleCop.** `Directory.Build.props` sets `AnalysisLevel=latest-recommended` and `EnforceCodeStyleInBuild=true`; all rule configuration lives in `.editorconfig` (no `.ruleset` files). Public API must have XML docs (CS1591 is on for `Realm`); members that are public only for generated code use `#pragma warning disable CS1591` with a reason. Test projects suppress CS1591 via `NoWarn`.
- **No MongoDB.Bson dependency.** `ObjectId` is the library's own `Realms.ObjectId` (BSON-compatible 12-byte layout). Decimal properties are `decimal` only; `Helpers/Decimal128Bits.cs` converts to/from the IEEE 754 decimal128 bits Realm Core stores. There is no BSON serialization of Realm objects; System.Text.Json is the supported path.
- Prefer deleting dead code over keeping it "just in case". Everything is in git.

## Layout

- `Realm/Realm`: the library (managed C# over a native C++ core via P/Invoke).
- `Realm/Realm.SourceGenerator`: generates the model implementation (`*_generated.cs`).
- `Tests/Realm.Tests`: main NUnit suite (needs native wrappers to run).
- `Tests/SourceGenerators/*`: generator tests (runnable without native code).
- `Tests/Tests.Maui`, `Tests/Benchmarks/Benchmarks.Maui`, `examples/QuickJournal`: MAUI apps.
- `Tests/Benchmarks/PerformanceTests`: BenchmarkDotNet classes shared with `Benchmarks.Maui`.
- `Realm.Native.InSolution.props`: shared native-library wiring for the MAUI heads.
- `wrappers/`: native build scripts. `wrappers/realm-core` is an **uninitialized submodule**, so native binaries are not built here.

## Environment limits (do not "fix" these by guessing)

- No native wrappers, so `Realm.Tests` cannot run and MAUI apps stop at the Android packaging step (`XABAA7023`, missing `.so`). A C# compile pass is the best check available for MAUI code.
- iOS builds need Xcode 27.2 (machine has 26.6). Mac Catalyst and Windows workloads are not installed.
- Only SDKs 9, 10 and 11 are installed. `net8.0` runtimes are absent.
- Validate MAUI projects with `dotnet build <proj> -f net11.0-android` (single TFM). Do not pass `-p:TargetFrameworks=...`: it leaks into referenced projects and breaks restore.

## How to work: long-running tasks (IMPORTANT)

Builds, test runs, restores and anything else that can take more than a few seconds must **never block the conversation**.

1. **Run long tasks in the background and watch them with Monitor.** Use `run_in_background` for the command and the Monitor tool to follow its output. Do not run several long commands in one foreground call, and do not chain a whole matrix of builds and tests into a single `for` loop.
2. **One task at a time.** Start one build or test run, report the result, then start the next. Do not batch.
3. **Report back as you go.** After each task say plainly what ran and what happened (pass/fail, error counts, the first real error), then say what comes next. Short updates between tasks are expected.
4. **Keep foreground calls short.** If a command is likely to exceed ~20 seconds, it belongs in the background with Monitor.
5. If the user interrupts a running command, check the state (`git status`, what changed) and report it before doing anything else. Do not restart the same long work blindly.

## Git and communication

- Commit and push only when asked. Keep commits focused; one concern per commit where the files allow it.
- Commit trailer: `Co-Authored-By: Claude Sonnet 5.5 <noreply@anthropic.com>`.
- Be explicit about what was verified and what was not. State plainly when something could not be run (native code, iOS, Windows).

## Known leftovers / backlog

- CI workflows in `.github/` still reference removed pieces (Unity packages, weaver tests, `TestWeavedClasses`) and are stale.
- `Guides/`, `Docs/`, README, CONTRIBUTING, SUPPORT still describe the old multi-platform / Fody workflow.
- Doc comments in the library still mention the weaver and `RealmObject`.
- Source generator uses the old `ISourceGenerator` API (analyzer `RS1042` is suppressed); migrate to `IIncrementalGenerator`.
- Native packaging still includes Linux, Windows x86 and Mac Catalyst binaries; decide what to keep.
- Android 16 KB page-size alignment needs a native rebuild.
- Xamarin/IL2CPP workaround comments (e.g. `Operator.cs`) are kept until verified obsolete.
- `Realm.Tests` still has former `Decimal128` test cases and model properties (`Decimal128Property`, `Decimal128List`, ...) retyped to `decimal`; many duplicate the existing `decimal` tests. Remove them once the suite can run.
- `Operator.cs` is generated from `Operator.tt` (T4), but T4 is not run here; keep both in sync by hand.
