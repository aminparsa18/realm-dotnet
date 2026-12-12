```

BenchmarkDotNet v0.15.8, Unknown 
Unknown processor
  [Host] : .NET 10.0.14 (10.0.14, 10.0.1426.52326) using MonoVM, Arm64 AOT VectorSize=128

Toolchain=InProcessEmitToolchain  IterationCount=10  WarmupCount=3  

```
| Method                                                   | Rows  | Mean       | Error    | StdDev   | Median     | Ratio | RatioSD | Gen0    | Allocated | Alloc Ratio |
|--------------------------------------------------------- |------ |-----------:|---------:|---------:|-----------:|------:|--------:|--------:|----------:|------------:|
| &#39;Plugin.Maui.Realm: open + Find + close&#39;                 | 1000  |   760.6 μs | 23.86 μs | 15.78 μs |   762.3 μs |  1.00 |    0.03 | 16.6016 |   8.29 KB |        1.00 |
| &#39;Plugin.Maui.Realm (encrypted): open + Find + close&#39;     | 1000  |   856.3 μs | 10.87 μs |  7.19 μs |   855.5 μs |  1.13 |    0.02 | 16.6016 |   8.32 KB |        1.00 |
| &#39;sqlite-net-pcl: open + PRAGMAs + Find + close&#39;          | 1000  |   921.9 μs | 10.22 μs |  6.76 μs |   921.5 μs |  1.21 |    0.03 | 22.4609 |  11.18 KB |        1.35 |
| &#39;Microsoft.Data.Sqlite: open + PRAGMAs + SELECT + close&#39; | 1000  |   923.0 μs |  7.29 μs |  4.82 μs |   922.8 μs |  1.21 |    0.02 | 14.6484 |   7.32 KB |        0.88 |
|                                                          |       |            |          |          |            |       |         |         |           |             |
| &#39;Plugin.Maui.Realm: open + Find + close&#39;                 | 10000 |   863.1 μs |  4.81 μs |  2.86 μs |   863.7 μs |  1.00 |    0.00 | 16.6016 |   8.29 KB |        1.00 |
| &#39;Plugin.Maui.Realm (encrypted): open + Find + close&#39;     | 10000 |   925.2 μs |  5.01 μs |  3.32 μs |   926.0 μs |  1.07 |    0.00 | 16.6016 |   8.32 KB |        1.00 |
| &#39;sqlite-net-pcl: open + PRAGMAs + Find + close&#39;          | 10000 | 1,006.7 μs | 32.64 μs | 21.59 μs | 1,017.2 μs |  1.17 |    0.02 | 21.4844 |  11.18 KB |        1.35 |
| &#39;Microsoft.Data.Sqlite: open + PRAGMAs + SELECT + close&#39; | 10000 | 1,039.4 μs | 32.39 μs | 21.42 μs | 1,049.2 μs |  1.20 |    0.02 | 14.6484 |   7.32 KB |        0.88 |
