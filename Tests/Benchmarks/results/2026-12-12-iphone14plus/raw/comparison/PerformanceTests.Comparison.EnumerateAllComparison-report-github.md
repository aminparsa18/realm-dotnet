```

BenchmarkDotNet v0.15.8, Unknown 
Unknown processor
  [Host] : .NET 10.0.14 (10.0.14, 10.0.1426.52326) using MonoVM, Arm64 AOT VectorSize=128

Toolchain=InProcessEmitToolchain  IterationCount=10  WarmupCount=3  

```
| Method                                                 | Rows  | Mean      | Error     | StdDev    | Median    | Ratio | RatioSD | Gen0       | Gen1      | Gen2      | Allocated  | Alloc Ratio |
|------------------------------------------------------- |------ |----------:|----------:|----------:|----------:|------:|--------:|-----------:|----------:|----------:|-----------:|------------:|
| &#39;Plugin.Maui.Realm: All().ToList()&#39;                    | 1000  |  1.493 ms | 0.0330 ms | 0.0218 ms |  1.495 ms |  1.00 |    0.02 |   681.6406 |   64.4531 |   64.4531 |  346.42 KB |        1.00 |
| &#39;sqlite-net-pcl: Table.ToList()&#39;                       | 1000  |  2.689 ms | 0.0966 ms | 0.0639 ms |  2.650 ms |  1.80 |    0.05 |   800.7813 |  199.2188 |  199.2188 |   422.6 KB |        1.22 |
| &#39;Microsoft.Data.Sqlite: SELECT + read all rows&#39;        | 1000  |  2.485 ms | 0.1074 ms | 0.0710 ms |  2.532 ms |  1.66 |    0.05 |   800.7813 |  199.2188 |  199.2188 |  416.54 KB |        1.20 |
|                                                        |       |           |           |           |           |       |         |            |           |           |            |             |
| &#39;Plugin.Maui.Realm: All().ToList()&#39;                    | 10000 | 15.623 ms | 0.2494 ms | 0.1649 ms | 15.690 ms |  1.00 |    0.01 |  6531.2500 |  421.8750 |  421.8750 | 3442.03 KB |        1.00 |
| &#39;sqlite-net-pcl: Table.ToList()&#39;                       | 10000 | 27.650 ms | 1.2269 ms | 0.8115 ms | 27.171 ms |  1.77 |    0.05 |  7312.5000 | 1093.7500 | 1093.7500 | 4253.16 KB |        1.24 |
| &#39;Microsoft.Data.Sqlite: SELECT + read all rows&#39;        | 10000 | 25.672 ms | 1.3051 ms | 0.8633 ms | 26.010 ms |  1.64 |    0.06 |  7281.2500 | 1093.7500 | 1093.7500 | 4247.09 KB |        1.23 |
|                                                        |       |           |           |           |           |       |         |            |           |           |            |             |
| &#39;Plugin.Maui.Realm: All().ToList() + read all columns&#39; | 1000  |  3.286 ms | 0.0306 ms | 0.0182 ms |  3.283 ms |  1.00 |    0.01 |  1328.1250 |   78.1250 |   78.1250 |  674.71 KB |        1.00 |
| &#39;sqlite-net-pcl: Table.ToList() + read all columns&#39;    | 1000  |  3.087 ms | 0.0955 ms | 0.0632 ms |  3.044 ms |  0.94 |    0.02 |   800.7813 |  199.2188 |  199.2188 |  422.64 KB |        0.63 |
| &#39;Microsoft.Data.Sqlite: SELECT + read all columns&#39;     | 1000  |  2.892 ms | 0.0119 ms | 0.0079 ms |  2.892 ms |  0.88 |    0.01 |   800.7813 |  199.2188 |  199.2188 |  416.58 KB |        0.62 |
|                                                        |       |           |           |           |           |       |         |            |           |           |            |             |
| &#39;Plugin.Maui.Realm: All().ToList() + read all columns&#39; | 10000 | 34.457 ms | 0.4392 ms | 0.2905 ms | 34.333 ms |  1.00 |    0.01 | 13187.5000 |  562.5000 |  562.5000 | 6724.23 KB |        1.00 |
| &#39;sqlite-net-pcl: Table.ToList() + read all columns&#39;    | 10000 | 31.069 ms | 0.1968 ms | 0.1171 ms | 31.089 ms |  0.90 |    0.01 |  7312.5000 | 1093.7500 | 1093.7500 |  4253.2 KB |        0.63 |
| &#39;Microsoft.Data.Sqlite: SELECT + read all columns&#39;     | 10000 | 28.614 ms | 0.1341 ms | 0.0887 ms | 28.612 ms |  0.83 |    0.01 |  7843.7500 |  937.5000 |  937.5000 | 4246.37 KB |        0.63 |
