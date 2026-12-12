# CLAUDE.md

## What this repo is

A personal fork of `realm-dotnet` (upstream is no longer maintained), reshaped into a **MAUI-only** local database library and published to NuGet as **`Plugin.Maui.Realm`** (same naming as the user's other MAUI plugins). The only target that matters is .NET MAUI on Android, iOS and Windows. If something does not serve MAUI, it is a candidate for removal.

Naming: the NuGet `PackageId` is `Plugin.Maui.Realm`; the namespace stays `Realms` and the assembly stays `Realm` on purpose (source compatibility for people coming from the `Realm` package, and a `Plugin.Maui.Realm` namespace would sit next to the `Realms.Realm` class). Folders (`Realm/Realm`, ...) and project names are unchanged.

Remote: `origin` is `aminparsa18/Plugin.Maui.Realm` (renamed from `realm-dotnet` on 2026-12-12), branch `main`. Docs are published at https://aminparsa18.github.io/Plugin.Maui.Realm/ by `.github/workflows/docs.yml` (Pages source: GitHub Actions).

## Direction and decisions already made

- **Tree-shake aggressively.** Removed so far: Unity, UWP/Windows Store, Xamarin, Avalonia, tvOS, netstandard/net6/net8 targets, the legacy IL weaver (`Realm.Fody`, `Realm.Weaver`, `Tests/Weaver`), and the `RealmObject` / `EmbeddedObject` base classes. Model classes use the source generator style only: `partial class X : IRealmObject` / `IEmbeddedObject`.
- **Target frameworks:** `Realm` library is `net10.0` (so apps on 10 and 11 can both use it). Tests, `Tests.Maui`, `QuickJournal` and `Benchmarks.Maui` are `net11.0`. `Realm.SourceGenerator` must stay `netstandard2.0` (Roslyn requirement).
- **Mac Catalyst is dropped** from the MAUI projects for now.
- **Central package management:** all versions live in `Directory.Packages.props`. Project files use `<PackageReference Include="X" />` with no version. Per-project exceptions use `VersionOverride` (the source generator tests pin NUnit 3.14.0 because the Roslyn testing library breaks on NUnit 5).
- **Analyzers: built-in .NET analyzers only, no StyleCop.** `Directory.Build.props` sets `AnalysisLevel=latest-recommended` and `EnforceCodeStyleInBuild=true`; all rule configuration lives in `.editorconfig` (no `.ruleset` files). Public API must have XML docs (CS1591 is on for `Realm`); members that are public only for generated code use `#pragma warning disable CS1591` with a reason. Test projects suppress CS1591 via `NoWarn`.
- **No MongoDB.Bson dependency.** `ObjectId` is the library's own `Realms.ObjectId` (BSON-compatible 12-byte layout). Decimal properties are `decimal` only; `Helpers/Decimal128Bits.cs` converts to/from the IEEE 754 decimal128 bits Realm Core stores. There is no BSON serialization of Realm objects; System.Text.Json is the supported path.
- **Native core is forked and will be patched.** `wrappers/realm-core` points at `aminparsa18/realm-core`, branch `maui`, on top of upstream `v20.1.2` (`3aba889b`). Changing core is allowed and expected when it serves MAUI (smaller binary, missing query features, platform fixes). Keep each patch small, put it on the `maui` branch and push it to the fork, then commit the new submodule pointer here. Never change the file format or transaction logic without a confirmed bug and a passing test run. Applied so far: OpenSSL replaced by vendored Mbed TLS (AES only) for encryption on Android and Linux. Details and size numbers are in `wrappers/README.md`. Android arm64 went from 10.4 MB to 3.9 MB. The linker flags that cut the size further live in the wrapper build (`wrappers/CMakeLists.txt`), not in core.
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

- Native wrappers exist for **Android arm64 and x86_64 Release only**. `Realm.Native.InSolution.props` picks them up by `$(Configuration)`, so Android builds that need native code must use `-c Release`; a Debug build packages no `.so` and fails at the first native call. The iOS arm64 **device** wrapper (Release) is built in `wrappers/build/iphoneos/Release/`, plus whatever simulator build exists. No Windows wrapper is built.
- The native interop surface (all 175 `DllImport`s and marshalled structs between the managed code and the wrapper) is unchanged from upstream 20.1.0 (`a4133ff5`), so the official Realm 20.1.0 package's `librealm-wrappers.so` is binary-compatible if a rebuild is ever impractical (it is larger and still uses OpenSSL, but works with the same files). This is separate from patching core: core internals can change without touching it. Adding or changing a P/Invoke ends that fallback, so only do it when the managed side cannot do the job (for example a native aggregate or a core query feature), say so when proposing it, and update this line when the decision is made. The LINQ work so far stayed inside the managed layer for this reason.
- `net11.0-ios` needs Xcode 27.2 (machine has 26.6, Intel Mac), so iOS is tested temporarily on `net10.0-ios` (see the iOS section below). Mac Catalyst and Windows workloads are not installed.
- Only SDKs 9, 10 and 11 are installed. `net8.0` runtimes are absent.
- Validate MAUI projects with `dotnet build <proj> -f net11.0-android` (single TFM). Do not pass `-p:TargetFrameworks=...`: it leaks into referenced projects and breaks restore.

## Running the tests on an Android device

A Samsung S23 Ultra (arm64) is usually connected over USB. `adb` is at `/usr/local/share/android-commandlinetools/platform-tools/adb`.

1. Build and install (background): `dotnet build Tests/Tests.Maui/Tests.Maui.csproj -f net11.0-android -c Release -t:Install`
2. Run headless through the instrumentation (background): `adb shell am instrument -w io.realm.mauitests/.TestRunner`. It prints the xUnit summary and `exit code: N` when the run ends.
3. Filter with xUnit v3 runner arguments: `adb shell am instrument -w -e args "'-class Realms.Tests.Database.AccessTests'" io.realm.mauitests/.TestRunner` (repeat `-class`, or use `-method`).
4. Per-test output (`[FAIL]` lines, assertion messages, stack traces) goes to logcat under the `DOTNET` tag. Capture it to a file during long runs: `adb logcat -c` before the run, then `adb logcat -v brief DOTNET:I AndroidRuntime:E libc:F DEBUG:F '*:S' > run.log`.

The full suite is about 5,160 tests and takes about 3 minutes on the device, plus the build.

## Running the tests on an iOS device (temporary net10 setup)

This Intel machine cannot run Xcode 27, which `net11.0-ios` needs, so iOS runs on `net10.0-ios` with Xcode 26.6. `Tests.Maui` lists `net11.0-android;net10.0-ios` and `Realm.Tests` multi-targets `net10.0;net11.0` for this. Drop both back to `net11.0` once Xcode 27 is usable. CI has Xcode 27, so `main.yml`/`pr.yml` build the iOS job with `-p:Net11Ios=true -f net11.0-ios` (that property makes `Tests.Maui` list `net11.0-ios` instead of `net10.0-ios`). Last verified: full suite passed on an iPhone 14 Plus (see Known leftovers).

1. **Device wrapper** (background; compiles core from source, long on Intel). There is no `pwsh`, so run the steps of `wrappers/build-apple-platform.ps1 -Configuration Release -Targets Device` by hand: `cmake -S wrappers -B wrappers/cmake/apple-device -DCMAKE_BUILD_TYPE=Release -GXcode -DCMAKE_CXX_FLAGS='-include cstdlib' -DCMAKE_XCODE_ATTRIBUTE_DYLIB_INSTALL_NAME_BASE='@rpath' -DCMAKE_TOOLCHAIN_FILE=wrappers/realm-core/tools/cmake/xcode.toolchain.cmake -DCMAKE_LIBRARY_OUTPUT_DIRECTORY='<abs>/wrappers/build/$(PLATFORM_NAME)/$<CONFIG>' -DCMAKE_INTERPROCEDURAL_OPTIMIZATION=FALSE`, then `xcodebuild -project wrappers/cmake/apple-device/RealmDotnet.xcodeproj -scheme realm-wrappers -configuration Release -destination 'generic/platform=iOS'`. Output: `wrappers/build/iphoneos/Release/realm-wrappers.framework` (arm64, about 5 MB). `Realm.Native.InSolution.props` links it when `RuntimeIdentifier` is `ios-arm64`.
2. **Signing.** The team ID is the certificate's `OU` (`QGCZ2RQFPX` for the picator.technical account), **not** the id in parentheses in the identity name. Xcode must have that account signed in and the phone trusted with Developer Mode on. Create the profile once with a stub Xcode project for bundle id `io.realm.mauitests` and `xcodebuild ... -allowProvisioningUpdates` (generate it with cmake `-GXcode -DCMAKE_SYSTEM_NAME=iOS`, set `XCODE_ATTRIBUTE_DEVELOPMENT_TEAM`). It is stored as "iOS Team Provisioning Profile: io.realm.mauitests" in `~/Library/Developer/Xcode/UserData/Provisioning Profiles`. On the phone, trust the developer under Settings > General > VPN & Device Management.
3. **Build the app with the .NET 10 SDK.** SDK 11's manifest only knows the iOS 26.0 pack, which demands Xcode 26.0 exactly. The 26.5 pack (under SDK 10) recommends 26.6. Run from a folder whose `global.json` pins `10.0.100`: `dotnet build <abs>/Tests/Tests.Maui/Tests.Maui.csproj -p:Net10Ios=true -f net10.0-ios -r ios-arm64 -c Release -p:CodesignKey="Apple Development: <name> (<cert id>)" -p:CodesignProvision="iOS Team Provisioning Profile: io.realm.mauitests"` (background). `-p:Net10Ios=true` restricts `Tests.Maui` and `Realm.Tests` to net10 only, because SDK 10 cannot restore the net11 targets. The app is `Tests/Tests.Maui/bin/Release/net10.0-ios/ios-arm64/Tests.Maui.app`.
4. **Install and run** (`devicectl` ids come from `xcrun devicectl list devices`): `xcrun devicectl device install app --device <id> <Tests.Maui.app>`, then in the background `xcrun devicectl device process launch --device <id> --console --terminate-existing io.realm.mauitests --headless > run.log 2>&1`. Keep the phone unlocked and awake. Arguments after the bundle id (for example `-class ...`) reach xUnit like on Android. The log ends with `=== TEST EXECUTION SUMMARY ===` and `exit code: N`; the full suite takes about 6 minutes.

Gotchas: headless runs deliberately skip on-screen updates (the on-screen counters stay at 0), because per-test UI updates backed up the main thread and iOS's watchdog killed the app (`0x8BADF00D`) around 3,800 tests. Crash reports: `xcrun devicectl device info files --device <id> --domain-type systemCrashLogs`, then `device copy from`. When watching the log, do not grep for `rror`: parameter names like `expectedErrorFragment` match it. `GetInstance_RepeatedOpenWriteDispose_DoesNotCrash` takes about a minute; a quiet log is not a hang.

## Releasing to NuGet

`.github/workflows/publish.yml` builds the native wrappers (`wrappers.yml`: Android arm64 + x86_64, iOS device + simulator), packs `Realm/Realm/Realm.csproj`, checks the package contents, and pushes to nuget.org with Trusted Publishing (OIDC, environment `release`, secret `NUGET_USER`), the same setup as the other `Plugin.Maui.*` repos. The nuget.org policy needs: owner `aminparsa18`, repository `Plugin.Maui.Realm`, workflow `publish.yml`, environment `release`.

To release: bump `<VersionPrefix>` in `Realm/AssemblyInfo.props`, rename `[Unreleased]` in `CHANGELOG.md` to the version and date, merge to `main`, then publish a GitHub release tagged `v<version>`. The workflow fails if the tag and the packed version differ, or if any expected native library is missing from the package.

Package layout: `build/Plugin.Maui.Realm.targets` (file name must equal the PackageId) adds the iOS framework as a `NativeReference`, device or simulator by `RuntimeIdentifier`, and warns (`PMREALM001`) on Windows, which has no native library yet. Android natives are picked up from `runtimes/<rid>/native/` by .NET for Android itself. `Realm.Native.InSolution.props` is the in-repo equivalent used by the test apps. Tests, benchmarks and `main.yml`/`pr.yml` consume the packed nupkg through `-p:UseRealmNupkgsWithVersion=<version>`.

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

- Windows: build the wrapper (`wrappers/build.ps1`), add a job to `wrappers.yml`, pack it at `runtimes/win-x64/native/realm-wrappers.dll`, add it to the expected-files check in `publish.yml`, and remove the `PMREALM001` warning from `build/Plugin.Maui.Realm.targets`.
- The iOS device wrapper is built in CI (`wrappers.yml`) and packed, but the CI recipe has not run yet; the local recipe is verified. First `publish.yml` run is also the first check of the iOS packaging and the `build/Plugin.Maui.Realm.targets` import on a real consumer.
- `main.yml` and `pr.yml` still use the upstream runner label `xcode-27` for the iOS build job, which is not a GitHub-hosted label. Pick a real runner when Xcode 27 is available.
- Decide on the package icon: `icon.png` is the Realm logo (MongoDB trademark).
- Xamarin/IL2CPP workaround comments (e.g. `Operator.cs`) are kept until verified obsolete.
- `Operator.cs` is generated from `Operator.tt` (T4), but T4 is not run here; keep both in sync by hand.
- Validate the .NET 10 iOS native-library resolver fix from [realm-dotnet#3711](https://github.com/realm/realm-dotnet/issues/3711) **on a physical iOS device** (not just a green CI build; CI only compiles the simulator build and never launches the app). The fix is in `NativeCommon.Initialize` (`DllImportSearchPath.ApplicationDirectory` for the `realm-wrappers` framework) and is committed and pushed. **Verified on a physical iPhone 14 Plus (iOS 26.7.1) with `net10.0-ios`**: first native call succeeds and the full Realm suite passes (5240 tests, 0 failed, 11 skipped). Still unverified on `net11.0-ios` and with the real Xcode 27 toolchain.
- Reproduce the Windows Release MAUI collection notification failure in [realm-dotnet#3703](https://github.com/realm/realm-dotnet/issues/3703) and determine whether Realm notifications or MAUI CollectionView handling is responsible.
- Verify trimming and NativeAOT on **iOS** (and Windows when the workload is available) for [realm-dotnet#3417](https://github.com/realm/realm-dotnet/issues/3417). Android is done: `Realm` is `IsTrimmable`/`IsAotCompatible` with zero IL warnings, and a source-generated-model app passes on device with partial trim, full trim and NativeAOT (commits `c92f7e07`, `52d5271a`, `aef958ed`). On iOS, run a Release app with default trimming, `TrimMode=full` and `PublishAot=true` that opens a default-schema Realm and does Add/Find/LINQ; Windows matters too because its trimmer ignores `[Preserve]`. String-path MAUI bindings (`IReflectableType`) in a trimmed app are also unverified.
- Consider iOS device CI for Realm tests from [realm-dotnet#3427](https://github.com/realm/realm-dotnet/issues/3427) once iOS wrappers and a supported Apple toolchain are available.
- Consider adding Windows MAUI CI coverage for the supported target, as proposed in [realm-dotnet#2969](https://github.com/realm/realm-dotnet/issues/2969), when the Windows workload is available.
- Use future Windows MAUI CI to investigate the local-versus-CI crash discrepancy in [realm-dotnet#2683](https://github.com/realm/realm-dotnet/issues/2683) if it reproduces on supported builds.
- Rework the README around the MAUI-only value proposition and basic usage as proposed in [realm-dotnet#2811](https://github.com/realm/realm-dotnet/issues/2811).
- Verify on iOS and Windows that notification-handler exceptions surface as normal unhandled exceptions ([realm-dotnet#2626](https://github.com/realm/realm-dotnet/issues/2626); fixed and verified on Android arm64 in `e8fac9bf`, see `Helpers/CallbackExceptions.cs`).
- Create a MAUI-focused upgrade guide based on [realm-dotnet#3377](https://github.com/realm/realm-dotnet/issues/3377), covering this fork's breaking changes and supported setup.
- LINQ operators still unsupported (see `Guides/linq-support.md`): `Skip`, `TakeWhile`, `SkipWhile`, `GroupBy`, `Join`, `GroupJoin`, `Union`, `Intersect`, `Except`, `Concat`, `SelectMany`, and computed or multi-property `Select`. Classify each first: managed translation only, needs a wrapper P/Invoke (ends official-binary compatibility, see Environment limits), or needs a core patch on the fork. Core's query language has no join or group-by, so check what it offers before assuming. Pick by MAUI value (what a `CollectionView`-bound query needs).
- LINQ behaviour limits worth revisiting: `Take`/`DistinctBy` are applied last, so `Where`/`OrderBy`/`Reverse` after them throw; `Reverse` only works directly after `OrderBy`; `Select` and `DefaultIfEmpty` results are in-memory, not live collections.
- `Sum`/`Min`/`Max`/`Average` read each matching row in one pass. A native aggregate would be faster on large sets but adds a P/Invoke (decide together with the interop question above).
- Make `AsyncTests.RefreshAsync_Tests` deterministic. It is a timing race that passes alone but fails in some full runs, as does `InstanceTests.IsInTransaction_WhenInvokedOnADifferentThread_Throws` occasionally.
- Native size, next candidates (measure with `llvm-size -A` and `llvm-nm -S --size-sort` on `wrappers/symbols/Android/Release-arm64-v8a/librealm-wrappers.so` before and after; keep a change only if it saves real bytes and the device suite passes): `.rela.dyn` is about 0.85 MB, so try `-Wl,--pack-dyn-relocs=android` (minSdk is 24, check the loader supports it); `.eh_frame` plus `.gcc_except_table` is about 0.85 MB; the comment in `wrappers/CMakeLists.txt` says LTO makes Android builds larger, re-test ThinLTO with `-Oz` on the current build; check whether the bundled Intel decimal library (`IntelRDFPMathLib20U2`) and the libc++ pieces can be trimmed; dead code in the wrapper and in core's unused features (confirm each is unused by the managed API first).
- Native size on other platforms: apply the same checks to iOS and Windows when those wrappers can be built (static libraries exported with default visibility, unused OpenSSL on Windows, `-dead_strip` and symbol hiding on iOS). Apple and Windows already use system crypto, so only the linking side applies.
- Rebuild and run the x86_64 Android wrapper with the new linker flags and the Mbed TLS patch when an x86_64 device or emulator is wanted. The library in `wrappers/build/Android/Release-x86_64/` is still the old, larger build.
- Measure encrypted-file speed on the Mbed TLS build (read and write throughput of an encrypted Realm against an unencrypted one) and confirm the ARMv8 hardware AES path is the one used on the S23.
- Keep the vendored Mbed TLS current: watch the [advisories](https://github.com/Mbed-TLS/mbedtls/security/advisories), update from the 3.6 LTS branch (procedure in `wrappers/README.md`), and run `EncryptionCompatibilityTests` plus the full suite after each update.
- Consider an automated check that the Android wrapper size does not regress (fail CI above a threshold), so a dependency change that re-exports symbols or pulls in a large library is caught.