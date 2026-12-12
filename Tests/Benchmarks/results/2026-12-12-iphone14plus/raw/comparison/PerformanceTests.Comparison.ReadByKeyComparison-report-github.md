```

BenchmarkDotNet v0.15.8, Unknown 
Unknown processor
  [Host] : .NET 10.0.14 (10.0.14, 10.0.1426.52326) using MonoVM, Arm64 AOT VectorSize=128

Toolchain=InProcessEmitToolchain  IterationCount=10  WarmupCount=3  

```
| Method                                       | Rows  | Mean      | Error     | StdDev    | Median    | Ratio | RatioSD | Gen0    | Gen1   | Gen2   | Allocated | Alloc Ratio |
|--------------------------------------------- |------ |----------:|----------:|----------:|----------:|------:|--------:|--------:|-------:|-------:|----------:|------------:|
| &#39;Plugin.Maui.Realm: Find&#39;                    | 1000  |  5.173 μs | 0.0941 μs | 0.0623 μs |  5.161 μs |  1.00 |    0.02 |  3.1543 | 0.1367 | 0.1367 |    1632 B |        1.00 |
| &#39;sqlite-net-pcl: Find&#39;                       | 1000  | 33.299 μs | 1.2216 μs | 0.8080 μs | 33.722 μs |  6.44 |    0.17 | 14.9219 |      - |      - |    7456 B |        4.57 |
| &#39;Microsoft.Data.Sqlite: SELECT ... WHERE Id&#39; | 1000  |  5.948 μs | 0.2321 μs | 0.1535 μs |  6.015 μs |  1.15 |    0.03 |  2.0410 |      - |      - |     998 B |        0.61 |
|                                              |       |           |           |           |           |       |         |         |        |        |           |             |
| &#39;Plugin.Maui.Realm: Find&#39;                    | 10000 |  5.286 μs | 0.1338 μs | 0.0885 μs |  5.254 μs |  1.00 |    0.02 |  3.2031 | 0.0586 | 0.0586 |    1632 B |        1.00 |
| &#39;sqlite-net-pcl: Find&#39;                       | 10000 | 34.123 μs | 1.4213 μs | 0.9401 μs | 34.655 μs |  6.46 |    0.20 | 14.9219 |      - |      - |    7456 B |        4.57 |
| &#39;Microsoft.Data.Sqlite: SELECT ... WHERE Id&#39; | 10000 |  6.209 μs | 0.2746 μs | 0.1816 μs |  6.315 μs |  1.17 |    0.04 |  2.0313 |      - |      - |     998 B |        0.61 |
