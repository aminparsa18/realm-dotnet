```

BenchmarkDotNet v0.15.8, Unknown 
Unknown processor
  [Host] : .NET 10.0.14 (10.0.14, 10.0.1426.52326) using MonoVM, Arm64 AOT VectorSize=128

Job=ShortRun  Toolchain=InProcessEmitToolchain  InvocationCount=1  
IterationCount=3  LaunchCount=1  UnrollFactor=1  
WarmupCount=3  

```
| Method                                                                                      | StringLength | ObjectCount | Mean     | Error    | StdDev    | Median   | Allocated |
|-------------------------------------------------------------------------------------------- |------------- |------------ |---------:|---------:|----------:|---------:|----------:|
| &#39;Write %ObjectCount% objects with a payload of the given size in one committed transaction&#39; | 20           | 10          | 3.391 ms | 6.622 ms | 0.3630 ms | 3.584 ms |   23.1 KB |
| &#39;Write %ObjectCount% objects with a payload of the given size in one committed transaction&#39; | 20           | 100         | 4.518 ms | 1.366 ms | 0.0749 ms | 4.476 ms | 153.98 KB |
| &#39;Write %ObjectCount% objects with a payload of the given size in one committed transaction&#39; | 200          | 10          | 3.904 ms | 6.930 ms | 0.3798 ms | 3.710 ms |  24.04 KB |
| &#39;Write %ObjectCount% objects with a payload of the given size in one committed transaction&#39; | 200          | 100         | 4.143 ms | 2.514 ms | 0.1378 ms | 4.106 ms | 154.82 KB |
