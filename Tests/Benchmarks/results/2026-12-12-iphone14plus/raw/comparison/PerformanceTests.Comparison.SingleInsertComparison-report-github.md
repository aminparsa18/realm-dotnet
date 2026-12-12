```

BenchmarkDotNet v0.15.8, Unknown 
Unknown processor
  [Host] : .NET 10.0.14 (10.0.14, 10.0.1426.52326) using MonoVM, Arm64 AOT VectorSize=128

Toolchain=InProcessEmitToolchain  IterationCount=10  WarmupCount=3  

```
| Method                                                                                                 | Rows  | Mean        | Error        | StdDev       | Median      | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|------------------------------------------------------------------------------------------------------- |------ |------------:|-------------:|-------------:|------------:|------:|--------:|-------:|----------:|------------:|
| Plugin.Maui.Realm                                                                                      | 1000  | 3,958.61 μs | 1,323.591 μs |   875.474 μs | 4,059.49 μs | 1.050 |    0.33 |      - |    2126 B |        1.00 |
| &#39;sqlite-net-pcl (WAL, synchronous=FULL, fullfsync on Apple)&#39;                                           | 1000  | 1,308.33 μs |    68.910 μs |    45.580 μs | 1,317.36 μs | 0.347 |    0.08 |      - |     330 B |        0.16 |
| &#39;Microsoft.Data.Sqlite (WAL, synchronous=FULL, fullfsync on Apple)&#39;                                    | 1000  | 1,319.39 μs |    40.722 μs |    26.935 μs | 1,317.10 μs | 0.350 |    0.08 | 3.9063 |    2268 B |        1.07 |
| &#39;sqlite-net-pcl (WAL, synchronous=FULL, plain fsync: SQLite&#39;s default on Apple, not flushed to flash)&#39; | 1000  |    71.77 μs |     0.737 μs |     0.487 μs |    71.98 μs | 0.019 |    0.00 | 0.6104 |     321 B |        0.15 |
| &#39;sqlite-net-pcl (default: DELETE journal, synchronous=FULL)&#39;                                           | 1000  | 6,095.35 μs | 3,190.894 μs | 2,110.579 μs | 5,392.76 μs | 1.616 |    0.66 |      - |     357 B |        0.17 |
| &#39;sqlite-net-pcl (WAL, synchronous=NORMAL, less durable)&#39;                                               | 1000  |    15.00 μs |     0.571 μs |     0.378 μs |    15.01 μs | 0.004 |    0.00 | 0.6104 |     320 B |        0.15 |
|                                                                                                        |       |             |              |              |             |       |         |        |           |             |
| Plugin.Maui.Realm                                                                                      | 10000 | 2,924.81 μs |   458.863 μs |   303.510 μs | 2,833.12 μs | 1.009 |    0.14 | 3.9063 |    2142 B |        1.00 |
| &#39;sqlite-net-pcl (WAL, synchronous=FULL, fullfsync on Apple)&#39;                                           | 10000 | 1,295.90 μs |    27.178 μs |    17.977 μs | 1,292.81 μs | 0.447 |    0.04 |      - |     330 B |        0.15 |
| &#39;Microsoft.Data.Sqlite (WAL, synchronous=FULL, fullfsync on Apple)&#39;                                    | 10000 | 1,289.97 μs |    39.227 μs |    23.343 μs | 1,293.21 μs | 0.445 |    0.04 | 3.9063 |    2258 B |        1.05 |
| &#39;sqlite-net-pcl (WAL, synchronous=FULL, plain fsync: SQLite&#39;s default on Apple, not flushed to flash)&#39; | 10000 |    71.95 μs |     0.591 μs |     0.391 μs |    71.84 μs | 0.025 |    0.00 | 0.6104 |     321 B |        0.15 |
| &#39;sqlite-net-pcl (default: DELETE journal, synchronous=FULL)&#39;                                           | 10000 | 6,674.88 μs | 2,010.912 μs | 1,330.094 μs | 7,039.74 μs | 2.303 |    0.49 |      - |     359 B |        0.17 |
| &#39;sqlite-net-pcl (WAL, synchronous=NORMAL, less durable)&#39;                                               | 10000 |    15.05 μs |     0.940 μs |     0.621 μs |    15.25 μs | 0.005 |    0.00 | 0.6104 |     320 B |        0.15 |
