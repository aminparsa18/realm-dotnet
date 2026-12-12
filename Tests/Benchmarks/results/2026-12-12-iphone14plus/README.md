# Plugin.Maui.Realm vs SQLite on an iPhone 14 Plus

Measured on 2026-12-12 on a physical iPhone 14 Plus (iPhone14,8, iOS 26.7.1, 6 cores), plugged in, Release build, .NET 10.0.14 (Mono AOT), BenchmarkDotNet 0.15.8, Plugin.Maui.Realm 0.1.0, sqlite-net-pcl 1.11.285, Microsoft.Data.Sqlite.Core 10.0.14 on SQLitePCLRaw.bundle_green 2.1.11. On iOS that bundle uses the system SQLite (3.51.0), not a bundled copy.

| File | What it is |
|---|---|
| `comparison.png` | Realm vs sqlite-net-pcl vs Microsoft.Data.Sqlite per scenario, 1,000 and 10,000 rows |
| `fork-features.png` | LINQ Sum/Average/Min/Max, Take, DistinctBy, encrypted vs plain Realm, warm open |
| `raw/comparison/` | BenchmarkDotNet CSV and GitHub markdown per benchmark class, plus start/end device state (battery, thermal) of every app launch (file names are the UTC launch time) |
| `raw/micro/` | The Realm-only micro benchmarks (short job, see caveats) |
| `raw/cold-start/cold-start.jsonl` | Fresh-process first-use measurements, 7 rounds, engines rotated per round |

## How it was run

- One benchmark class per app launch. Each launch waited until the phone's thermal state was "Nominal" before measuring (`--thermal-wait`), then ran BenchmarkDotNet's default job with 3 warm-up and 10 measured iterations.
- SQLite is configured explicitly and read back: `journal_mode=WAL`, `synchronous=FULL`, and on Apple `fullfsync=ON` and `checkpoint_fullfsync=ON`. Realm flushes with `F_FULLFSYNC` on Apple, while SQLite's default is plain `fsync()`, which can return before data reaches flash. The plain-fsync, WAL NORMAL and DELETE-journal numbers are in `SingleInsertComparison` as separate rows.
- Same generated data on all sides (seeded), same operations, no indexes beyond primary keys.

## Cold start in a fresh process (10,000 rows, median of 7)

The files are in the OS cache, so this is a cold process, not a cold disk.

| Engine | Total | Open | First find | First filtered query |
|---|---|---|---|---|
| Plugin.Maui.Realm | 34.4 ms | 6.3 ms | 0.49 ms | 27.6 ms |
| Plugin.Maui.Realm, encrypted | 37.1 ms | 6.7 ms | 0.54 ms | 29.7 ms |
| sqlite-net-pcl | 15.9 ms | 6.3 ms | 3.7 ms | 6.0 ms |
| Microsoft.Data.Sqlite | 13.2 ms | 8.9 ms | 0.14 ms | 4.1 ms |

## Caveats

- **iOS only.** Nothing here was measured on Android.
- **Not like-for-like everywhere.** Realm objects are live and lazy, sqlite-net-pcl returns copies. A Realm relation is a link, SQLite's is a join. Memory columns are managed allocations only.
- **Thermal state.** The phone was "Nominal" at the start of every class but ended some of them at "Fair" or "Serious", so the last cases of a class may have run warm. The caption of the charts has the totals.
- **`TakeDistinctComparison` was run twice.** The first attempt lost its USB connection halfway and wrote no report (the `environment-101331-start.txt` file belongs to it). The reported numbers are from the second run.
- **Noisy rows.** Single insert, update and delete are dominated by commit latency and vary the most (for example, Realm single insert at 1,000 rows is 4.0 ms and at 10,000 rows 2.9 ms, which is noise, not a real difference).
- **Micro benchmarks used the short job**, so they are rougher than the comparison data. Their method names still contain the raw text `%ObjectCount%`, which was fixed in the source after this run.
- **AOT with an interpreted BenchmarkDotNet stack.** Realm, SQLite and the benchmark classes are AOT-compiled; only BenchmarkDotNet and its dependencies are interpreted.
- **SQLite's encrypted mode is not compared**, because it needs SQLCipher, a different native library.
- **Realm's Sum/Average/Min/Max are managed single-pass**, so they read every matching row. SQLite aggregates inside the engine. This is a real gap, not a measurement artefact.
- **Warm open** (the `OpenComparison` class) reopens in a process that already loaded the library. The cold-start table is the first-use number.
