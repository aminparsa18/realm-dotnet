# Benchmarks

[BenchmarkDotNet](https://benchmarkdotnet.org) benchmarks for Plugin.Maui.Realm. Two projects:

- `PerformanceTests` (`net10.0`): the benchmark classes, plus a console entry point.
- `Benchmarks.Maui` (`net10.0-android;net10.0-ios`): a MAUI app that runs the same classes on a device. **Use this for numbers that matter.** A phone's flash storage, CPU and thermal limits are what a MAUI app sees, and a desktop run says little about them.

The benchmarks are not part of CI and nothing runs them on a schedule.

## What is measured

**Plugin.Maui.Realm against SQLite** (`Comparison/`). Every scenario uses the same rows and the same operation on each side, in 1,000 and 10,000 row variants:

| Class | Scenario |
| --- | --- |
| `BulkInsertComparison` | Insert all rows into an empty table in one transaction |
| `SingleInsertComparison` | Insert one row and commit (flash sync latency) |
| `ReadByKeyComparison` | 100 lookups by primary key, reading every column |
| `QueryFilterOrderComparison` | Filter + order by date, read every column of the result |
| `QueryTopComparison` | The same, first 20 rows only |
| `CountComparison` | Count rows matching a filter |
| `UpdateComparison` | Change one field of one row (by key, and on an object you already hold) |
| `DeleteOneComparison`, `DeleteManyComparison` | Delete one row by key; delete a tenth of the rows by filter |
| `EnumerateAllComparison` | Load all rows into a list, with and without reading every column |
| `RelationComparison` | Rows of one category with the category's name (Realm link against SQL join) |
| `OpenComparison` | Open an existing database, first lookup, close |

SQLite is measured through `sqlite-net-pcl` (the usual choice in MAUI apps) and `Microsoft.Data.Sqlite` (plain ADO.NET, close to the cost of SQLite itself). Both run on the same native SQLite from `SQLitePCLRaw.bundle_green`.

**What this fork adds** (`Comparison/ForkFeatures.cs`):

- `AggregateComparison`: LINQ `Sum`, `Average`, `Min`, `Max`. Realm aggregates in managed code over the matching rows, SQLite inside the engine.
- `TakeDistinctComparison`: LINQ `Take` and `DistinctBy`.
- `EncryptionComparison`, `EncryptedBulkInsertComparison`: Realm with and without encryption (Mbed TLS on Android). SQLite is left out: encrypted SQLite needs SQLCipher, a different native library.

**Realm micro benchmarks** (the older classes): `WriteTests` (commit cost by payload size), `EmptyWriteTests`, `IterationTests`, `QueryTests`, `ObjectTests` and `StringTests` (property get/set, lookup by string key), `SchemaTests` (schema conversion and creating a Realm file).

**First use in a fresh process** (`Comparison/ColdStart.cs`) is not a BenchmarkDotNet benchmark, because BenchmarkDotNet warms the process up first. The MAUI app can run it, see below.

## How the comparison is kept fair

- **Same durability.** SQLite is opened with `journal_mode=WAL` and `synchronous=FULL`, set explicitly and read back at open (the benchmark throws if SQLite did not apply it). Realm flushes every commit to disk. `SingleInsertComparison` also shows SQLite's default (`DELETE` journal) and `WAL` + `synchronous=NORMAL` (less durable), because that scenario is dominated by sync cost.
- **Same work.** A row is touched in every column on both sides wherever the result is used. Realm reads columns lazily and SQLite reads the whole row up front; without this the comparison would favour whoever defers the work.
- **No indexes** besides the primary key, no SQLite tuning (default page cache, no `mmap_size`, no prepared statement reuse beyond what each library does itself). That is what a typical app has.
- **Setup is not measured.** Tables are refilled in `[IterationSetup]` for the benchmarks that change data; each benchmark case gets fresh database files, deleted afterwards. Warm-up is on (3 iterations), and `MemoryDiagnoser` is on.
- **Not apples to apples**, and said where it matters: Realm objects are live and lazy, sqlite-net-pcl returns plain objects; `Update` in sqlite-net-pcl rewrites the whole row; Realm's relation is a link and SQLite's is a join; the memory column only counts managed allocations, not native memory (Realm maps the file, SQLite has its own page cache).

## Running on an Android device

Needs the .NET 10 SDK (`global.json` in this folder pins it) with the Android workload, and the Android wrapper in `wrappers/build/Android/Release-arm64-v8a/`. Release builds only: a Debug build packages no native library.

```sh
cd Tests/Benchmarks
dotnet build Benchmarks.Maui/Benchmarks.Maui.csproj -f net10.0-android -c Release -r android-arm64 -t:Install
```

Run headless, from the same folder. The arguments go in as one string extra; `--filter` must come last and takes BenchmarkDotNet globs matched against `Namespace.Class.Method`:

```sh
adb shell am force-stop io.realm.mauibenchmarks
adb shell am start -n io.realm.mauibenchmarks/io.realm.mauibenchmarks.MainActivity \
    --es args "--headless --job default --artifacts /sdcard/Android/data/io.realm.mauibenchmarks/files/benchmarks/run1 --filter *Comparison*"
adb logcat -v brief DOTNET:I '*:S'      # progress; ends with "BENCHMARKS FINISHED"
adb pull /sdcard/Android/data/io.realm.mauibenchmarks/files/benchmarks/run1 ./run1
```

Without `--headless` the app shows a small UI to pick a job and filter. `--job short` and `--job dry` are quick checks, not for publishing numbers.

For first use in a fresh process, run `--headless --cold-start prepare` once, then each of `realm`, `realm-encrypted`, `sqlite-net`, `mds` several times, with `am force-stop` between runs. Each prints a `COLDSTART {...}` line and appends it to `benchmarks/cold-start/cold-start.jsonl`.

For stable numbers: charge the phone, disable battery saver, let it cool down, keep the screen on and the app in the foreground, and do not run anything else on it.

## Running on iOS

Build with the .NET 10 SDK as for Tests.Maui (see `CLAUDE.md`, device wrapper and signing included), then run the app with `devicectl`. The app writes results to `Documents/benchmarks`, which is visible in Finder under the phone's Files. Not part of the first round of numbers.

## Running on the desktop

```sh
cd Tests/Benchmarks/PerformanceTests
dotnet run -c Release -f net10.0 -- --filter '*Comparison*'
dotnet run -c Release -f net10.0 -- --list flat
```

This needs a native Realm wrapper for the host OS, and this fork does not build one for macOS or Linux, so Realm benchmarks only run if you build it yourself. Desktop numbers are for checking that a benchmark works, not for comparing databases on mobile.

## Results

`results/<date>-<device>/` holds the BenchmarkDotNet output of a run (markdown, CSV, JSON) and a chart. Results are committed as files, not uploaded anywhere.

## Writing benchmarks

The [.NET performance guidelines](https://github.com/dotnet/performance/blob/main/docs/microbenchmark-design-guidelines.md) apply. One departure: a database benchmark has side effects by definition (every commit changes the file), so the rule is to keep them out of the measured region: set up in `[GlobalSetup]` or `[IterationSetup]` and clean up afterwards. Benchmarks that change data with `[IterationSetup]` use `[InvocationCount(1)]`, since the setup runs once per iteration and not once per invocation. Always list the Realm model types of a benchmark in its schema; otherwise every model class in the assembly is added to the file.
