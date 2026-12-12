```

BenchmarkDotNet v0.15.8, Unknown 
Unknown processor
  [Host] : .NET 10.0.14 (10.0.14, 10.0.1426.52326) using MonoVM, Arm64 AOT VectorSize=128

Toolchain=InProcessEmitToolchain  IterationCount=10  WarmupCount=3  

```
| Method                                           | Rows  | Mean     | Error     | StdDev    | Median   | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|------------------------------------------------- |------ |---------:|----------:|----------:|---------:|------:|--------:|-------:|----------:|------------:|
| &#39;Plugin.Maui.Realm: Find + set property&#39;         | 1000  | 2.572 ms | 0.1674 ms | 0.1107 ms | 2.597 ms |  1.00 |    0.06 |      - |    1776 B |        1.00 |
| &#39;sqlite-net-pcl: UPDATE ... SET Priority&#39;        | 1000  | 1.037 ms | 0.3396 ms | 0.2246 ms | 1.160 ms |  0.40 |    0.09 |      - |     442 B |        0.25 |
| &#39;Microsoft.Data.Sqlite: UPDATE ... SET Priority&#39; | 1000  | 1.299 ms | 0.0263 ms | 0.0174 ms | 1.301 ms |  0.51 |    0.02 | 1.9531 |    1098 B |        0.62 |
|                                                  |       |          |           |           |          |       |         |        |           |             |
| &#39;Plugin.Maui.Realm: Find + set property&#39;         | 10000 | 3.404 ms | 0.2808 ms | 0.1857 ms | 3.448 ms |  1.00 |    0.08 |      - |    1815 B |        1.00 |
| &#39;sqlite-net-pcl: UPDATE ... SET Priority&#39;        | 10000 | 1.234 ms | 0.0565 ms | 0.0374 ms | 1.233 ms |  0.36 |    0.02 |      - |     442 B |        0.24 |
| &#39;Microsoft.Data.Sqlite: UPDATE ... SET Priority&#39; | 10000 | 1.312 ms | 0.0273 ms | 0.0181 ms | 1.312 ms |  0.39 |    0.02 | 1.9531 |    1098 B |        0.60 |
|                                                  |       |          |           |           |          |       |         |        |           |             |
| &#39;Plugin.Maui.Realm: set property of held object&#39; | 1000  | 2.647 ms | 0.1805 ms | 0.1194 ms | 2.676 ms |  1.00 |    0.06 |      - |     500 B |        1.00 |
| &#39;sqlite-net-pcl: Update(object), all columns&#39;    | 1000  | 1.303 ms | 0.0377 ms | 0.0250 ms | 1.300 ms |  0.49 |    0.03 | 3.9063 |    2570 B |        5.14 |
|                                                  |       |          |           |           |          |       |         |        |           |             |
| &#39;Plugin.Maui.Realm: set property of held object&#39; | 10000 | 2.488 ms | 0.2022 ms | 0.1058 ms | 2.499 ms |  1.00 |    0.06 |      - |     500 B |        1.00 |
| &#39;sqlite-net-pcl: Update(object), all columns&#39;    | 10000 | 1.319 ms | 0.0312 ms | 0.0206 ms | 1.321 ms |  0.53 |    0.02 | 3.9063 |    2570 B |        5.14 |
