```

BenchmarkDotNet v0.15.8, Unknown 
Unknown processor
  [Host] : .NET 10.0.14 (10.0.14, 10.0.1426.52326) using MonoVM, Arm64 AOT VectorSize=128

Toolchain=InProcessEmitToolchain  IterationCount=10  WarmupCount=3  

```
| Method                                                  | Rows  | Mean       | Error     | StdDev    | Median     | Ratio | RatioSD | Gen0      | Gen1     | Gen2     | Allocated  | Alloc Ratio |
|-------------------------------------------------------- |------ |-----------:|----------:|----------:|-----------:|------:|--------:|----------:|---------:|---------:|-----------:|------------:|
| &#39;Plugin.Maui.Realm: Where(Category.Name) + link access&#39; | 1000  |   470.2 μs |  16.26 μs |  10.76 μs |   472.2 μs |  1.00 |    0.03 |  192.3828 |  17.5781 |  17.5781 |  100.55 KB |        1.00 |
| &#39;sqlite-net-pcl: Query with JOIN&#39;                       | 1000  |   375.1 μs |  14.20 μs |   9.39 μs |   369.6 μs |  0.80 |    0.03 |  100.0977 |   0.9766 |   0.9766 |    48.4 KB |        0.48 |
| &#39;Microsoft.Data.Sqlite: SELECT with JOIN&#39;               | 1000  |   331.4 μs |  14.19 μs |   9.38 μs |   325.3 μs |  0.71 |    0.02 |   81.0547 |        - |        - |    38.6 KB |        0.38 |
|                                                         |       |            |           |           |            |       |         |           |          |          |            |             |
| &#39;Plugin.Maui.Realm: Where(Category.Name) + link access&#39; | 10000 | 5,134.2 μs |  85.27 μs |  56.40 μs | 5,111.5 μs |  1.00 |    0.01 | 2015.6250 | 140.6250 | 140.6250 | 1042.29 KB |        1.00 |
| &#39;sqlite-net-pcl: Query with JOIN&#39;                       | 10000 | 4,612.4 μs | 214.90 μs | 142.14 μs | 4,677.4 μs |  0.90 |    0.03 |  859.3750 | 140.6250 | 140.6250 |  470.43 KB |        0.45 |
| &#39;Microsoft.Data.Sqlite: SELECT with JOIN&#39;               | 10000 | 4,039.8 μs | 194.31 μs | 128.53 μs | 3,949.9 μs |  0.79 |    0.03 |  914.0625 |        - |        - |  438.97 KB |        0.42 |
