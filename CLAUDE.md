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
- Investigate the native crash in [realm-dotnet#3701](https://github.com/realm/realm-dotnet/issues/3701) (realm-core `array.cpp` assertion during `RemoveAll<T>()`) if it can be reproduced on supported MAUI targets. [realm-dotnet#3726](https://github.com/realm/realm-dotnet/issues/3726) does not reproduce on Android arm64 Release; a regression test is in `InstanceTests`.
- Reproduce the Windows Release MAUI collection notification failure in [realm-dotnet#3703](https://github.com/realm/realm-dotnet/issues/3703) and determine whether Realm notifications or MAUI CollectionView handling is responsible.
- Diagnose the Android `GetInstanceAsync` hang in [realm-dotnet#3690](https://github.com/realm/realm-dotnet/issues/3690) if it can be reproduced outside Unity, ideally with a thread dump.
- Evaluate whether an already-open Realm should support runtime schema updates from [realm-dotnet#2651](https://github.com/realm/realm-dotnet/issues/2651), accounting for migration and transaction semantics.
- Evaluate an API for merging collection contents instead of replacing them, as proposed in [realm-dotnet#3559](https://github.com/realm/realm-dotnet/issues/3559), and decide whether it fits the local-database use case.
- Evaluate an object-level `SubscribeForNotifications` API with key-path support from [realm-dotnet#3496](https://github.com/realm/realm-dotnet/issues/3496), considering how it complements generated `INotifyPropertyChanged` support for MAUI.
- Audit trimming and NativeAOT support for source-generated Realm models based on [realm-dotnet#3417](https://github.com/realm/realm-dotnet/issues/3417); the report concerns local database use and may affect trimmed/AOT MAUI deployments.
- Consider iOS device CI for Realm tests from [realm-dotnet#3427](https://github.com/realm/realm-dotnet/issues/3427) once iOS wrappers and a supported Apple toolchain are available.
- Consider lightweight UI smoke tests for the MAUI examples based on [realm-dotnet#2596](https://github.com/realm/realm-dotnet/issues/2596), adapting the request from its Unity/Xamarin context.
- Consider adding Windows MAUI CI coverage for the supported target, as proposed in [realm-dotnet#2969](https://github.com/realm/realm-dotnet/issues/2969), when the Windows workload is available.
- Use future Windows MAUI CI to investigate the local-versus-CI crash discrepancy in [realm-dotnet#2683](https://github.com/realm/realm-dotnet/issues/2683) if it reproduces on supported builds.
- Evaluate a Realm-specific analyzer for common model and API misuse based on [realm-dotnet#2818](https://github.com/realm/realm-dotnet/issues/2818), complementing existing source-generator diagnostics.
- Reassess the LINQ provider architecture and its dependency choices from [realm-dotnet#2470](https://github.com/realm/realm-dotnet/issues/2470) and [realm-dotnet#2469](https://github.com/realm/realm-dotnet/issues/2469) when concrete MAUI query gaps or performance data justify the larger work.
- Rework the README around the MAUI-only value proposition and basic usage as proposed in [realm-dotnet#2811](https://github.com/realm/realm-dotnet/issues/2811).
- Evaluate source-generator support for using C# property names in queries when `[MapTo]` is applied, based on [realm-dotnet#2966](https://github.com/realm/realm-dotnet/issues/2966).
- Evaluate two-way binding support for Realm models in compiled MAUI bindings from [realm-dotnet#2960](https://github.com/realm/realm-dotnet/issues/2960).
- Reproduce rapid two-way binding updates that can loop or hang with managed Realm properties, based on [realm-dotnet#2957](https://github.com/realm/realm-dotnet/issues/2957), and verify behavior on MAUI.
- Audit the lifetime and cleanup of weak GCHandles used by notification callbacks, as reported in [realm-dotnet#2867](https://github.com/realm/realm-dotnet/issues/2867).
- Profile notification subscription overhead for large collections and linked objects based on [realm-dotnet#2917](https://github.com/realm/realm-dotnet/issues/2917); prior improvements may not cover `SubscribeForNotifications`.
- Consider optional memoized properties from [realm-dotnet#2713](https://github.com/realm/realm-dotnet/issues/2713) only if MAUI workload benchmarks show meaningful getter overhead; preserve zero-copy as the default.
- Evaluate lifecycle validation hooks for generated Realm models based on [realm-dotnet#2705](https://github.com/realm/realm-dotnet/issues/2705), requiring a concrete MAUI use case before designing this broad API.
- Ensure LINQ queries involving unsupported `[Backlink]` properties fail clearly rather than silently ignoring the predicate, based on [realm-dotnet#2659](https://github.com/realm/realm-dotnet/issues/2659).
- Define safe propagation and reporting for exceptions thrown by managed callbacks invoked from native code, based on [realm-dotnet#2626](https://github.com/realm/realm-dotnet/issues/2626).
- Add migration tests and guidance for converting linked Realm objects to embedded objects, including orphaned or multiply linked data, based on [realm-dotnet#2394](https://github.com/realm/realm-dotnet/issues/2394).
- Evaluate backlinks to object values stored in `RealmValue` from [realm-dotnet#2505](https://github.com/realm/realm-dotnet/issues/2505).
- Audit many-to-many relationship tests and MAUI documentation across list, set, and dictionary links based on [realm-dotnet#2504](https://github.com/realm/realm-dotnet/issues/2504).
- Consolidate list, set, and dictionary test fixtures as proposed in [realm-dotnet#2468](https://github.com/realm/realm-dotnet/issues/2468) when collection tests are next reorganized.
- Preserve Android native debug symbols for wrapper crash symbolication, based on [realm-dotnet#2250](https://github.com/realm/realm-dotnet/issues/2250), when rebuilding or publishing wrappers.
- Benchmark Android LTO and optimization settings from [realm-dotnet#2223](https://github.com/realm/realm-dotnet/issues/2223) with controlled, equivalent flags before changing release builds.
- Benchmark schema metadata initialization and consider batching native calls as proposed in [realm-dotnet#2219](https://github.com/realm/realm-dotnet/issues/2219) if startup measurements justify it.
- Investigate support for C# `required` properties in generated Realm models as proposed in [realm-dotnet#3395](https://github.com/realm/realm-dotnet/issues/3395).
- Evaluate wrapper/computed properties for generated models from [realm-dotnet#3197](https://github.com/realm/realm-dotnet/issues/3197), including dependent-property notifications and safe writes from MAUI bindings.
- Evaluate source-generator-assisted mocking for Realm models and Realm APIs from [realm-dotnet#3173](https://github.com/realm/realm-dotnet/issues/3173), especially for application-level unit testing.
- Create a MAUI-focused upgrade guide based on [realm-dotnet#3377](https://github.com/realm/realm-dotnet/issues/3377), covering this fork's breaking changes and supported setup.
- Verify SourceLink and source-symbol availability in the MAUI-target NuGet package from [realm-dotnet#3320](https://github.com/realm/realm-dotnet/issues/3320); project SourceLink settings already exist.
- Defer Unity Windows ARM64 support from [realm-dotnet#3312](https://github.com/realm/realm-dotnet/issues/3312); Unity is outside this fork's MAUI-only scope.
- Defer Linux musl native builds from [realm-dotnet#2847](https://github.com/realm/realm-dotnet/issues/2847); Linux containers are outside this fork's MAUI target platforms.
- Defer WPF Windows App Packaging support from [realm-dotnet#2506](https://github.com/realm/realm-dotnet/issues/2506); it is distinct from the MAUI Windows target.
- Defer `custom_user_data` from [realm-dotnet#2557](https://github.com/realm/realm-dotnet/issues/2557); it is a Device Sync API.
- Do not pursue Unity test CI work from [realm-dotnet#2406](https://github.com/realm/realm-dotnet/issues/2406); Unity is outside this fork's scope.
- Defer non-embedded links in asymmetric objects from [realm-dotnet#3443](https://github.com/realm/realm-dotnet/issues/3443); asymmetric objects are tied to Device Sync.
- Defer user-auth change notifications from [realm-dotnet#3429](https://github.com/realm/realm-dotnet/issues/3429); this is a Device Sync feature.
- Defer `deleteRealmIfMigrationRequired` for Sync from [realm-dotnet#3345](https://github.com/realm/realm-dotnet/issues/3345); it has no use without Device Sync.
- Defer the public client-reset API proposal in [realm-dotnet#3519](https://github.com/realm/realm-dotnet/issues/3519) unless a local-database use case remains after Device Sync removal.
- Defer the logout-without-user-deletion API proposal in [realm-dotnet#3516](https://github.com/realm/realm-dotnet/issues/3516); it is tied to Device Sync user lifecycle.
- Do not pursue the Sync-only geo-query tests from [realm-dotnet#3457](https://github.com/realm/realm-dotnet/issues/3457) unless Device Sync support is reintroduced.
- Review ignored-property notification semantics in the source generator based on [realm-dotnet#3695](https://github.com/realm/realm-dotnet/issues/3695), confirming whether the old weaver behavior is expected for generated MAUI models.
- Review and fix initial collection notification coalescing from [realm-dotnet#3641](https://github.com/realm/realm-dotnet/issues/3641); the report was confirmed as an SDK bug and may affect UI collection updates.
- Investigate notification caching when both `CollectionChanged` and `SubscribeForNotifications` are used, as reproduced in [realm-dotnet#3613](https://github.com/realm/realm-dotnet/issues/3613); this may affect MAUI views that also subscribe directly.
- Check whether collection mutations incorrectly raise the parent object's `PropertyChanged` event in generated models, based on [realm-dotnet#3115](https://github.com/realm/realm-dotnet/issues/3115); avoid unnecessary MAUI view redraws if confirmed.
- Evaluate generating deterministic property indices instead of building name-to-index mappings at runtime, as proposed in [realm-dotnet#3116](https://github.com/realm/realm-dotnet/issues/3116).
- Reassess whether generated models still need the `WovenAttribute` marker from [realm-dotnet#2949](https://github.com/realm/realm-dotnet/issues/2949), preserving helper discovery and trimming behavior if it is replaced.
- Ensure Android test automation reports instrumentation failures through its process exit status, as raised in [realm-dotnet#3057](https://github.com/realm/realm-dotnet/issues/3057).
- Ensure notification documentation explains that callers must retain the token (and collection as needed) to keep observing, based on [realm-dotnet#2837](https://github.com/realm/realm-dotnet/issues/2837); this appears intentional rather than a runtime bug.
- Improve diagnostics or transitive packaging for native-wrapper load failures in MAUI app projects, based on [realm-dotnet#3013](https://github.com/realm/realm-dotnet/issues/3013).
- Evaluate inheritance support for source-generated Realm models from [realm-dotnet#2972](https://github.com/realm/realm-dotnet/issues/2972), including constraints on Realm and non-Realm base classes.
- Add notification tests for collections of mixed values from [realm-dotnet#3576](https://github.com/realm/realm-dotnet/issues/3576) if this case is not already covered elsewhere.
- Defer disconnected-sync configuration from [realm-dotnet#3110](https://github.com/realm/realm-dotnet/issues/3110); it is not applicable without Device Sync.
- Evaluate a more concise way to create nested embedded objects through the dynamic API, as proposed in [realm-dotnet#2024](https://github.com/realm/realm-dotnet/issues/2024), if dynamic models remain a MAUI use case.
- Evaluate automated memory/leak tests for native callbacks and notification tokens based on [realm-dotnet#2196](https://github.com/realm/realm-dotnet/issues/2196).
- Add automated link validation for documentation and XML API references based on [realm-dotnet#2075](https://github.com/realm/realm-dotnet/issues/2075).
- Defer WebAssembly/WebGL support from [realm-dotnet#2199](https://github.com/realm/realm-dotnet/issues/2199); browser targets are outside the MAUI-only platform scope.
- Do not pursue collection notification behavior during Sync client resets from [realm-dotnet#2970](https://github.com/realm/realm-dotnet/issues/2970) unless Sync support is reintroduced.
- Verify LINQ query support and documentation for primitive collections, including string-filter alternatives, based on [realm-dotnet#1979](https://github.com/realm/realm-dotnet/issues/1979).
- Evaluate exposing detailed change information on Realm-level change events, as proposed in [realm-dotnet#1925](https://github.com/realm/realm-dotnet/issues/1925), if MAUI consumers need it beyond object and collection notifications.
- Define clearer collection notification behavior when the owning object is deleted, based on [realm-dotnet#1748](https://github.com/realm/realm-dotnet/issues/1748).
- Evaluate whether MAUI bindings need pre-commit `PropertyChanged` notifications and rollback notifications, as proposed in [realm-dotnet#1726](https://github.com/realm/realm-dotnet/issues/1726), without breaking committed-change semantics.
- Evaluate nested write ergonomics from [realm-dotnet#1649](https://github.com/realm/realm-dotnet/issues/1649), distinguishing joining an existing transaction from true nested rollback support.
- Prioritize missing LINQ operators and query-result caching from [realm-dotnet#1639](https://github.com/realm/realm-dotnet/issues/1639) and [realm-dotnet#1640](https://github.com/realm/realm-dotnet/issues/1640) based on MAUI consumer needs and benchmarks.
- Expand tests for primitive lists on dynamic objects from [realm-dotnet#1632](https://github.com/realm/realm-dotnet/issues/1632) if this dynamic API remains supported.
- Evaluate whether collection change notifications should expose deleted-item data or a prior-version view, based on [realm-dotnet#1600](https://github.com/realm/realm-dotnet/issues/1600), without implying deleted objects remain valid.
- Audit migration callback Realm-handle cleanup and file-lock behavior on supported MAUI platforms, based on [realm-dotnet#1357](https://github.com/realm/realm-dotnet/issues/1357).
- Assess MAUI-friendly transaction integration for two-way bindings, adapting the WPF proposal in [realm-dotnet#1154](https://github.com/realm/realm-dotnet/issues/1154) rather than adopting its WPF-specific type-provider mechanism.
- Evaluate LINQ support for grouping and projections from [realm-dotnet#1150](https://github.com/realm/realm-dotnet/issues/1150) and [realm-dotnet#916](https://github.com/realm/realm-dotnet/issues/916) when prioritizing live-query operators.
- Evaluate LINQ predicates over linked properties from [realm-dotnet#806](https://github.com/realm/realm-dotnet/issues/806), including consistency with the existing string-filter workaround.
- Prioritize LINQ support for flipped operands, aggregates, `Contains`, related-list `Any`, and `Take` from [realm-dotnet#805](https://github.com/realm/realm-dotnet/issues/805), [realm-dotnet#804](https://github.com/realm/realm-dotnet/issues/804), [realm-dotnet#803](https://github.com/realm/realm-dotnet/issues/803), [realm-dotnet#651](https://github.com/realm/realm-dotnet/issues/651), [realm-dotnet#604](https://github.com/realm/realm-dotnet/issues/604), and [realm-dotnet#486](https://github.com/realm/realm-dotnet/issues/486); verify current support before adding duplicate work.
- Evaluate first-class enum persistence or generator-assisted backing properties from [realm-dotnet#549](https://github.com/realm/realm-dotnet/issues/549), including migration behavior and documentation of the existing wrapper-property workaround.
- Evaluate a mockable Realm abstraction from [realm-dotnet#537](https://github.com/realm/realm-dotnet/issues/537) alongside the existing Realm API mocking proposal.
- Evaluate asynchronous initial query materialization from [realm-dotnet#311](https://github.com/realm/realm-dotnet/issues/311) if large MAUI queries cause UI-thread blocking beyond what notification-based loading addresses.
