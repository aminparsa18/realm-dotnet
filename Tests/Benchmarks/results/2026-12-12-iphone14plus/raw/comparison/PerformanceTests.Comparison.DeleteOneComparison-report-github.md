```

BenchmarkDotNet v0.15.8, Unknown 
Unknown processor
  [Host] : .NET 10.0.14 (10.0.14, 10.0.1426.52326) using MonoVM, Arm64 AOT VectorSize=128

Toolchain=InProcessEmitToolchain  InvocationCount=1  IterationCount=10  
UnrollFactor=1  WarmupCount=3  

```
| Method                                 | Rows  | Mean     | Error     | StdDev    | Median   | Ratio | RatioSD | Allocated | Alloc Ratio |
|--------------------------------------- |------ |---------:|----------:|----------:|---------:|------:|--------:|----------:|------------:|
| &#39;Plugin.Maui.Realm: Find + Remove&#39;     | 1000  | 2.688 ms | 0.8529 ms | 0.5642 ms | 2.696 ms |  1.04 |    0.31 |   5.12 KB |        1.00 |
| &#39;sqlite-net-pcl: Delete by key&#39;        | 1000  | 1.936 ms | 1.0699 ms | 0.7077 ms | 1.851 ms |  0.75 |    0.31 |   4.32 KB |        0.84 |
| &#39;Microsoft.Data.Sqlite: DELETE by key&#39; | 1000  | 1.827 ms | 0.9922 ms | 0.6563 ms | 1.796 ms |  0.71 |    0.29 |   4.73 KB |        0.93 |
|                                        |       |          |           |           |          |       |         |           |             |
| &#39;Plugin.Maui.Realm: Find + Remove&#39;     | 10000 | 3.719 ms | 0.5842 ms | 0.3864 ms | 3.673 ms |  1.01 |    0.14 |   5.77 KB |        1.00 |
| &#39;sqlite-net-pcl: Delete by key&#39;        | 10000 | 1.403 ms | 0.3153 ms | 0.1649 ms | 1.348 ms |  0.38 |    0.06 |   4.32 KB |        0.75 |
| &#39;Microsoft.Data.Sqlite: DELETE by key&#39; | 10000 | 2.192 ms | 1.0967 ms | 0.7254 ms | 1.973 ms |  0.60 |    0.20 |   4.73 KB |        0.82 |
