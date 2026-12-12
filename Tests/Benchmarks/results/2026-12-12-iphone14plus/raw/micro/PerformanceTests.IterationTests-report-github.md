```

BenchmarkDotNet v0.15.8, Unknown 
Unknown processor
  [Host] : .NET 10.0.14 (10.0.14, 10.0.1426.52326) using MonoVM, Arm64 AOT VectorSize=128

Job=ShortRun  Toolchain=InProcessEmitToolchain  IterationCount=3  
LaunchCount=1  WarmupCount=3  

```
| Method                                                                    | ObjectCount | Mean      | Error     | StdDev    | Median    | Gen0      | Gen1       | Gen2       | Allocated  |
|-------------------------------------------------------------------------- |------------ |----------:|----------:|----------:|----------:|----------:|-----------:|-----------:|-----------:|
| &#39;Iterate all objects of a table&#39;                                          | 1000        |  1.346 ms | 0.0821 ms | 0.0045 ms |  1.344 ms |  623.0469 |    76.1719 |    76.1719 |   338.8 KB |
| &#39;Iterate all objects of a table, with 10 forced full GCs while iterating&#39; | 1000        | 17.434 ms | 0.4097 ms | 0.0225 ms | 17.438 ms |         - | 10000.0000 | 10000.0000 |  338.51 KB |
| &#39;Iterate all objects of a table&#39;                                          | 10000       | 14.554 ms | 0.7315 ms | 0.0401 ms | 14.566 ms | 6234.3750 |   687.5000 |   687.5000 |  3366.1 KB |
| &#39;Iterate all objects of a table, with 10 forced full GCs while iterating&#39; | 10000       | 26.212 ms | 1.0249 ms | 0.0562 ms | 26.181 ms |         - | 10000.0000 | 10000.0000 | 3417.24 KB |
