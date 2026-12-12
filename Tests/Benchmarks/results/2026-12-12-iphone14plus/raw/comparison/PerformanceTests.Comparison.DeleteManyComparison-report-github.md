```

BenchmarkDotNet v0.15.8, Unknown 
Unknown processor
  [Host] : .NET 10.0.14 (10.0.14, 10.0.1426.52326) using MonoVM, Arm64 AOT VectorSize=128

Toolchain=InProcessEmitToolchain  InvocationCount=1  IterationCount=10  
UnrollFactor=1  WarmupCount=3  

```
| Method                                    | Rows  | Mean     | Error     | StdDev    | Median   | Ratio | RatioSD | Allocated | Alloc Ratio |
|------------------------------------------ |------ |---------:|----------:|----------:|---------:|------:|--------:|----------:|------------:|
| &#39;Plugin.Maui.Realm: RemoveRange(query)&#39;   | 1000  | 4.030 ms | 0.8303 ms | 0.5492 ms | 4.245 ms |  1.02 |    0.22 |   8.67 KB |        1.00 |
| &#39;sqlite-net-pcl: DELETE ... WHERE&#39;        | 1000  | 2.424 ms | 0.6026 ms | 0.3586 ms | 2.474 ms |  0.61 |    0.14 |   4.56 KB |        0.53 |
| &#39;Microsoft.Data.Sqlite: DELETE ... WHERE&#39; | 1000  | 2.504 ms | 0.4862 ms | 0.2893 ms | 2.566 ms |  0.64 |    0.13 |   5.07 KB |        0.58 |
|                                           |       |          |           |           |          |       |         |           |             |
| &#39;Plugin.Maui.Realm: RemoveRange(query)&#39;   | 10000 | 8.895 ms | 0.6790 ms | 0.4491 ms | 8.846 ms |  1.00 |    0.07 |   9.33 KB |        1.00 |
| &#39;sqlite-net-pcl: DELETE ... WHERE&#39;        | 10000 | 8.040 ms | 2.9636 ms | 1.9602 ms | 8.388 ms |  0.91 |    0.22 |   4.56 KB |        0.49 |
| &#39;Microsoft.Data.Sqlite: DELETE ... WHERE&#39; | 10000 | 8.158 ms | 2.9443 ms | 1.9474 ms | 8.325 ms |  0.92 |    0.21 |   5.07 KB |        0.54 |
