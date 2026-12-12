```

BenchmarkDotNet v0.15.8, Unknown 
Unknown processor
  [Host] : .NET 10.0.14 (10.0.14, 10.0.1426.52326) using MonoVM, Arm64 AOT VectorSize=128

Job=ShortRun  Toolchain=InProcessEmitToolchain  IterationCount=3  
LaunchCount=1  WarmupCount=3  

```
| Method                              | Mean     | Error     | StdDev    | Median   | Allocated |
|------------------------------------ |---------:|----------:|----------:|---------:|----------:|
| &#39;Commit an empty write transaction&#39; | 2.457 ms | 0.1958 ms | 0.0107 ms | 2.462 ms |     332 B |
