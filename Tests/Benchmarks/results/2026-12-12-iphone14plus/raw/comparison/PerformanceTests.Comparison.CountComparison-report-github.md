```

BenchmarkDotNet v0.15.8, Unknown 
Unknown processor
  [Host] : .NET 10.0.14 (10.0.14, 10.0.1426.52326) using MonoVM, Arm64 AOT VectorSize=128

Toolchain=InProcessEmitToolchain  IterationCount=10  WarmupCount=3  

```
| Method                                   | Rows  | Mean      | Error     | StdDev    | Median    | Ratio | RatioSD | Gen0   | Gen1   | Gen2   | Allocated | Alloc Ratio |
|----------------------------------------- |------ |----------:|----------:|----------:|----------:|------:|--------:|-------:|-------:|-------:|----------:|------------:|
| &#39;Plugin.Maui.Realm: Where + Count&#39;       | 1000  |  21.89 μs |  0.413 μs |  0.273 μs |  21.98 μs |  1.00 |    0.02 | 9.8877 | 0.3662 | 0.3662 |    5057 B |        1.00 |
| &#39;sqlite-net-pcl: Table.Where + Count&#39;    | 1000  |  54.61 μs |  1.750 μs |  1.157 μs |  55.06 μs |  2.49 |    0.06 | 4.2725 |      - |      - |    2128 B |        0.42 |
| &#39;Microsoft.Data.Sqlite: SELECT COUNT(*)&#39; | 1000  |  50.03 μs |  2.120 μs |  1.402 μs |  50.84 μs |  2.29 |    0.07 | 1.6479 |      - |      - |     840 B |        0.17 |
|                                          |       |           |           |           |           |       |         |        |        |        |           |             |
| &#39;Plugin.Maui.Realm: Where + Count&#39;       | 10000 |  30.46 μs |  0.313 μs |  0.164 μs |  30.44 μs |  1.00 |    0.01 | 9.9487 | 0.2441 | 0.2441 |    5057 B |        1.00 |
| &#39;sqlite-net-pcl: Table.Where + Count&#39;    | 10000 | 703.92 μs | 30.462 μs | 20.149 μs | 715.77 μs | 23.11 |    0.64 | 3.9063 |      - |      - |    2132 B |        0.42 |
| &#39;Microsoft.Data.Sqlite: SELECT COUNT(*)&#39; | 10000 | 700.36 μs | 26.031 μs | 17.218 μs | 707.84 μs | 22.99 |    0.55 | 0.9766 |      - |      - |     844 B |        0.17 |
