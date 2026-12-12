```

BenchmarkDotNet v0.15.8, Unknown 
Unknown processor
  [Host] : .NET 10.0.14 (10.0.14, 10.0.1426.52326) using MonoVM, Arm64 AOT VectorSize=128

Toolchain=InProcessEmitToolchain  IterationCount=10  WarmupCount=3  

```
| Method                                                     | Rows  | Mean       | Error     | StdDev    | Median     | Ratio | RatioSD | Gen0      | Gen1     | Gen2     | Allocated | Alloc Ratio |
|----------------------------------------------------------- |------ |-----------:|----------:|----------:|-----------:|------:|--------:|----------:|---------:|---------:|----------:|------------:|
| &#39;Plugin.Maui.Realm: Where + OrderByDescending + ToList&#39;    | 1000  |   432.6 μs |  14.27 μs |   9.44 μs |   431.9 μs |  1.00 |    0.03 |  197.2656 |  13.1836 |  13.1836 |  100.8 KB |        1.00 |
| &#39;sqlite-net-pcl: Table.Where + OrderByDescending + ToList&#39; | 1000  |   427.3 μs |   2.38 μs |   1.42 μs |   427.5 μs |  0.99 |    0.02 |  143.0664 |   2.9297 |   2.9297 |  69.54 KB |        0.69 |
| &#39;Microsoft.Data.Sqlite: SELECT ... ORDER BY&#39;               | 1000  |   379.0 μs |  15.03 μs |   9.94 μs |   382.4 μs |  0.88 |    0.03 |  118.1641 |   6.8359 |   6.8359 |  59.36 KB |        0.59 |
|                                                            |       |            |           |           |            |       |         |           |          |          |           |             |
| &#39;Plugin.Maui.Realm: Where + OrderByDescending + ToList&#39;    | 10000 | 4,743.7 μs |  58.83 μs |  38.91 μs | 4,749.7 μs |  1.00 |    0.01 | 1914.0625 |  85.9375 |  85.9375 | 973.89 KB |        1.00 |
| &#39;sqlite-net-pcl: Table.Where + OrderByDescending + ToList&#39; | 10000 | 4,918.9 μs | 227.07 μs | 150.19 μs | 4,914.0 μs |  1.04 |    0.03 | 1109.3750 | 218.7500 | 218.7500 | 616.08 KB |        0.63 |
| &#39;Microsoft.Data.Sqlite: SELECT ... ORDER BY&#39;               | 10000 | 4,615.2 μs | 187.43 μs | 123.97 μs | 4,600.2 μs |  0.97 |    0.03 | 1195.3125 | 195.3125 | 195.3125 | 605.78 KB |        0.62 |
