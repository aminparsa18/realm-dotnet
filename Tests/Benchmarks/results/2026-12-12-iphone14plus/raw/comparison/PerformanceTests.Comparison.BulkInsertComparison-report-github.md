```

BenchmarkDotNet v0.15.8, Unknown 
Unknown processor
  [Host] : .NET 10.0.14 (10.0.14, 10.0.1426.52326) using MonoVM, Arm64 AOT VectorSize=128

Toolchain=InProcessEmitToolchain  InvocationCount=1  IterationCount=10  
UnrollFactor=1  WarmupCount=3  

```
| Method                | Rows  | Mean      | Error     | StdDev    | Median    | Ratio | RatioSD | Gen0       | Gen1      | Gen2      | Allocated   | Alloc Ratio |
|---------------------- |------ |----------:|----------:|----------:|----------:|------:|--------:|-----------:|----------:|----------:|------------:|------------:|
| Plugin.Maui.Realm     | 1000  | 10.846 ms | 1.3315 ms | 0.8807 ms | 11.196 ms |  1.01 |    0.12 |  3000.0000 |         - |         - |  1559.23 KB |        1.00 |
| sqlite-net-pcl        | 1000  |  5.241 ms | 0.1901 ms | 0.1257 ms |  5.250 ms |  0.49 |    0.04 |          - |         - |         - |   325.01 KB |        0.21 |
| Microsoft.Data.Sqlite | 1000  |  7.024 ms | 0.3020 ms | 0.1997 ms |  7.087 ms |  0.65 |    0.06 |  2000.0000 |         - |         - |  1014.45 KB |        0.65 |
|                       |       |           |           |           |           |       |         |            |           |           |             |             |
| Plugin.Maui.Realm     | 10000 | 72.356 ms | 1.4701 ms | 0.9724 ms | 72.419 ms |  1.00 |    0.02 | 31000.0000 | 1000.0000 | 1000.0000 | 15557.34 KB |        1.00 |
| sqlite-net-pcl        | 10000 | 28.365 ms | 3.5923 ms | 2.3761 ms | 27.048 ms |  0.39 |    0.03 |  6000.0000 |         - |         - |  3207.82 KB |        0.21 |
| Microsoft.Data.Sqlite | 10000 | 44.830 ms | 3.7220 ms | 2.4619 ms | 43.656 ms |  0.62 |    0.03 | 20000.0000 |         - |         - | 10084.77 KB |        0.65 |
