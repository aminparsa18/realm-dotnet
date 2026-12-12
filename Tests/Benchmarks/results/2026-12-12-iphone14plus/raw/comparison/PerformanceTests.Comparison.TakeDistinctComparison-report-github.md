```

BenchmarkDotNet v0.15.8, Unknown 
Unknown processor
  [Host] : .NET 10.0.14 (10.0.14, 10.0.1426.52326) using MonoVM, Arm64 AOT VectorSize=128

Toolchain=InProcessEmitToolchain  IterationCount=10  WarmupCount=3  

```
| Method                                                               | Rows  | Mean       | Error     | StdDev   | Median     | Ratio | RatioSD | Gen0    | Gen1   | Gen2   | Allocated | Alloc Ratio |
|--------------------------------------------------------------------- |------ |-----------:|----------:|---------:|-----------:|------:|--------:|--------:|-------:|-------:|----------:|------------:|
| &#39;Plugin.Maui.Realm: OrderBy(Id) + DistinctBy(Priority)&#39;              | 1000  |   290.5 μs |   9.34 μs |  6.18 μs |   291.0 μs |  1.00 |    0.03 | 33.2031 | 1.4648 | 1.4648 |  16.65 KB |        1.00 |
| &#39;sqlite-net-pcl: WHERE Id IN (SELECT MIN(Id) ... GROUP BY Priority)&#39; | 1000  |   212.9 μs |   6.81 μs |  4.50 μs |   214.3 μs |  0.73 |    0.02 | 22.7051 |      - |      - |  11.04 KB |        0.66 |
|                                                                      |       |            |           |          |            |       |         |         |        |        |           |             |
| &#39;Plugin.Maui.Realm: OrderBy(Id) + DistinctBy(Priority)&#39;              | 10000 | 2,981.5 μs | 103.15 μs | 68.23 μs | 3,002.2 μs |  1.00 |    0.03 | 31.2500 |      - |      - |  16.66 KB |        1.00 |
| &#39;sqlite-net-pcl: WHERE Id IN (SELECT MIN(Id) ... GROUP BY Priority)&#39; | 10000 | 2,156.0 μs |  82.27 μs | 54.42 μs | 2,139.8 μs |  0.72 |    0.02 | 19.5313 |      - |      - |  11.05 KB |        0.66 |
|                                                                      |       |            |           |          |            |       |         |         |        |        |           |             |
| &#39;Plugin.Maui.Realm: OrderByDescending + Take(20)&#39;                    | 1000  |   215.7 μs |   2.17 μs |  1.44 μs |   215.6 μs |  1.00 |    0.01 | 40.7715 | 2.4414 | 2.4414 |  20.88 KB |        1.00 |
| &#39;sqlite-net-pcl: ORDER BY ... LIMIT 20&#39;                              | 1000  |   172.3 μs |   8.37 μs |  5.53 μs |   175.5 μs |  0.80 |    0.02 | 35.8887 |      - |      - |   17.2 KB |        0.82 |
|                                                                      |       |            |           |          |            |       |         |         |        |        |           |             |
| &#39;Plugin.Maui.Realm: OrderByDescending + Take(20)&#39;                    | 10000 | 1,341.7 μs |  61.13 μs | 40.43 μs | 1,367.8 μs |  1.00 |    0.04 | 41.0156 | 1.9531 | 1.9531 |  20.89 KB |        1.00 |
| &#39;sqlite-net-pcl: ORDER BY ... LIMIT 20&#39;                              | 10000 |   919.6 μs |  19.20 μs | 12.70 μs |   924.7 μs |  0.69 |    0.02 | 35.1563 |      - |      - |  17.21 KB |        0.82 |
