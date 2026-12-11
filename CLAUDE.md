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
- **Native core is forked and patched.** `wrappers/realm-core` points at `aminparsa18/realm-core`, branch `maui`, on top of upstream `v20.1.2` (`3aba889b`). Patches stay small and never touch the file format or transaction logic without a confirmed bug. Applied so far: OpenSSL replaced by vendored Mbed TLS (AES only) for encryption on Android and Linux. Details and size numbers are in `wrappers/README.md`. Android arm64 went from 10.4 MB to 3.9 MB.
- Prefer deleting dead code over keeping it "just in case". Everything is in git.

## Layout

- `Realm/Realm`: the library (managed C# over a native C++ core via P/Invoke).
- `Realm/Realm.SourceGenerator`: generates the model implementation (`*_generated.cs`).
- `Tests/Realm.Tests`: main xUnit v3 suite (needs native wrappers; run it on a device through `Tests.Maui`, see below).
- `Tests/SourceGenerators/*`: generator tests (runnable without native code).
- `Tests/Tests.Maui`, `Tests/Benchmarks/Benchmarks.Maui`, `examples/QuickJournal`: MAUI apps.
- `Tests/Benchmarks/PerformanceTests`: BenchmarkDotNet classes shared with `Benchmarks.Maui`.
- `Realm.Native.InSolution.props`: shared native-library wiring for the MAUI heads.
- `wrappers/`: native wrapper sources and build scripts. `wrappers/realm-core` is an initialized submodule. Built Android wrappers live in `wrappers/build/Android/Release-arm64-v8a/` and `wrappers/build/Android/Release-x86_64/` (Release only).

## Environment limits (do not "fix" these by guessing)

- Native wrappers exist for **Android arm64 and x86_64 Release only**. `Realm.Native.InSolution.props` picks them up by `$(Configuration)`, so Android builds that need native code must use `-c Release`; a Debug build packages no `.so` and fails at the first native call. No iOS or Windows wrappers are built.
- The native interop surface (all 175 `DllImport`s and marshalled structs) is unchanged from upstream 20.1.0 (`a4133ff5`), so the official Realm 20.1.0 package's `librealm-wrappers.so` is binary-compatible if a rebuild is ever impractical.
- iOS builds need Xcode 27.2 (machine has 26.6). Mac Catalyst and Windows workloads are not installed.
- Only SDKs 9, 10 and 11 are installed. `net8.0` runtimes are absent.
- Validate MAUI projects with `dotnet build <proj> -f net11.0-android` (single TFM). Do not pass `-p:TargetFrameworks=...`: it leaks into referenced projects and breaks restore.

## Running the tests on an Android device

A Samsung S23 Ultra (arm64) is usually connected over USB. `adb` is at `/usr/local/share/android-commandlinetools/platform-tools/adb`.

1. Build and install (background): `dotnet build Tests/Tests.Maui/Tests.Maui.csproj -f net11.0-android -c Release -t:Install`
2. Run headless through the instrumentation (background): `adb shell am instrument -w io.realm.mauitests/.TestRunner`. It prints the xUnit summary and `exit code: N` when the run ends.
3. Filter with xUnit v3 runner arguments: `adb shell am instrument -w -e args "'-class Realms.Tests.Database.AccessTests'" io.realm.mauitests/.TestRunner` (repeat `-class`, or use `-method`).
4. Per-test output (`[FAIL]` lines, assertion messages, stack traces) goes to logcat under the `DOTNET` tag. Capture it to a file during long runs: `adb logcat -c` before the run, then `adb logcat -v brief DOTNET:I AndroidRuntime:E libc:F DEBUG:F '*:S' > run.log`.

The full suite is about 5,160 tests and takes about 3 minutes on the device, plus the build.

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

- Native packaging still includes Linux, Windows x86 and Mac Catalyst binaries; decide what to keep.
- Xamarin/IL2CPP workaround comments (e.g. `Operator.cs`) are kept until verified obsolete.
- `Operator.cs` is generated from `Operator.tt` (T4), but T4 is not run here; keep both in sync by hand.
- Validate the .NET 10 iOS native-library resolver fix from [realm-dotnet#3711](https://github.com/realm/realm-dotnet/issues/3711) **on a physical iOS device** (not just a green CI build; CI only compiles the simulator build and never launches the app). The fix is in `NativeCommon.Initialize` (`DllImportSearchPath.ApplicationDirectory` for the `realm-wrappers` framework) and is committed and pushed but **unverified**. Needs the supported Xcode toolchain and iOS wrappers; check that the first native call succeeds and run the Realm tests on the device.
- Reproduce the Windows Release MAUI collection notification failure in [realm-dotnet#3703](https://github.com/realm/realm-dotnet/issues/3703) and determine whether Realm notifications or MAUI CollectionView handling is responsible.
- Verify trimming and NativeAOT on **iOS** (and Windows when the workload is available) for [realm-dotnet#3417](https://github.com/realm/realm-dotnet/issues/3417). Android is done: `Realm` is `IsTrimmable`/`IsAotCompatible` with zero IL warnings, and a source-generated-model app passes on device with partial trim, full trim and NativeAOT (commits `c92f7e07`, `52d5271a`, `aef958ed`). On iOS, run a Release app with default trimming, `TrimMode=full` and `PublishAot=true` that opens a default-schema Realm and does Add/Find/LINQ; Windows matters too because its trimmer ignores `[Preserve]`. String-path MAUI bindings (`IReflectableType`) in a trimmed app are also unverified.
- Consider iOS device CI for Realm tests from [realm-dotnet#3427](https://github.com/realm/realm-dotnet/issues/3427) once iOS wrappers and a supported Apple toolchain are available.
- Consider adding Windows MAUI CI coverage for the supported target, as proposed in [realm-dotnet#2969](https://github.com/realm/realm-dotnet/issues/2969), when the Windows workload is available.
- Use future Windows MAUI CI to investigate the local-versus-CI crash discrepancy in [realm-dotnet#2683](https://github.com/realm/realm-dotnet/issues/2683) if it reproduces on supported builds.
- Rework the README around the MAUI-only value proposition and basic usage as proposed in [realm-dotnet#2811](https://github.com/realm/realm-dotnet/issues/2811).
- Verify on iOS and Windows that notification-handler exceptions surface as normal unhandled exceptions ([realm-dotnet#2626](https://github.com/realm/realm-dotnet/issues/2626); fixed and verified on Android arm64 in `e8fac9bf`, see `Helpers/CallbackExceptions.cs`).
- Create a MAUI-focused upgrade guide based on [realm-dotnet#3377](https://github.com/realm/realm-dotnet/issues/3377), covering this fork's breaking changes and supported setup.