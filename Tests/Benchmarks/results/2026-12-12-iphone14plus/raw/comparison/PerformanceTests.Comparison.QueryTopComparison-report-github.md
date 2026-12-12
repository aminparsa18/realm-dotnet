```

BenchmarkDotNet v0.15.8, Unknown 
Unknown processor
  [Host] : .NET 10.0.14 (10.0.14, 10.0.1426.52326) using MonoVM, Arm64 AOT VectorSize=128

Toolchain=InProcessEmitToolchain  IterationCount=10  WarmupCount=3  

```
| Method                                                            | Rows  | Mean     | Error    | StdDev   | Median   | Ratio | RatioSD | Gen0    | Gen1   | Gen2   | Allocated | Alloc Ratio |
|------------------------------------------------------------------ |------ |---------:|---------:|---------:|---------:|------:|--------:|--------:|-------:|-------:|----------:|------------:|
| &#39;Plugin.Maui.Realm: Where + OrderByDescending + Take + ToList&#39;    | 1000  | 133.9 μs |  3.06 μs |  2.02 μs | 134.1 μs |  1.00 |    0.02 | 47.6074 | 2.6855 | 2.6855 |  24.15 KB |        1.00 |
| &#39;sqlite-net-pcl: Table.Where + OrderByDescending + Take + ToList&#39; | 1000  | 160.1 μs |  5.42 μs |  3.58 μs | 162.3 μs |  1.20 |    0.03 | 42.7246 |      - |      - |  20.17 KB |        0.83 |
| &#39;Microsoft.Data.Sqlite: SELECT ... ORDER BY ... LIMIT&#39;            | 1000  | 117.4 μs |  4.81 μs |  3.18 μs | 117.4 μs |  0.88 |    0.03 | 19.8975 |      - |      - |   9.52 KB |        0.39 |
|                                                                   |       |          |          |          |          |       |         |         |        |        |           |             |
| &#39;Plugin.Maui.Realm: Where + OrderByDescending + Take + ToList&#39;    | 10000 | 351.3 μs | 16.06 μs | 10.62 μs | 356.6 μs |  1.00 |    0.04 | 47.8516 | 1.9531 | 1.9531 |  24.15 KB |        1.00 |
| &#39;sqlite-net-pcl: Table.Where + OrderByDescending + Take + ToList&#39; | 10000 | 855.8 μs | 37.96 μs | 25.11 μs | 869.4 μs |  2.44 |    0.10 | 41.9922 |      - |      - |  20.17 KB |        0.84 |
| &#39;Microsoft.Data.Sqlite: SELECT ... ORDER BY ... LIMIT&#39;            | 10000 | 806.8 μs | 38.12 μs | 25.21 μs | 808.7 μs |  2.30 |    0.10 | 19.5313 |      - |      - |   9.53 KB |        0.39 |
