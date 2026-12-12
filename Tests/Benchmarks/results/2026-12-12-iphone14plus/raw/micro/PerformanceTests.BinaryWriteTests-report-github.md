```

BenchmarkDotNet v0.15.8, Unknown 
Unknown processor
  [Host] : .NET 10.0.14 (10.0.14, 10.0.1426.52326) using MonoVM, Arm64 AOT VectorSize=128

Job=ShortRun  Toolchain=InProcessEmitToolchain  InvocationCount=1  
IterationCount=3  LaunchCount=1  UnrollFactor=1  
WarmupCount=3  

```
| Method                                                                                      | BinarySize | ObjectCount | Mean      | Error     | StdDev    | Median    | Allocated |
|-------------------------------------------------------------------------------------------- |----------- |------------ |----------:|----------:|----------:|----------:|----------:|
| &#39;Write %ObjectCount% objects with a payload of the given size in one committed transaction&#39; | 128        | 10          |  3.034 ms |  4.415 ms | 0.2420 ms |  3.132 ms |  19.73 KB |
| &#39;Write %ObjectCount% objects with a payload of the given size in one committed transaction&#39; | 128        | 100         |  4.089 ms | 10.343 ms | 0.5669 ms |  4.404 ms | 151.49 KB |
| &#39;Write %ObjectCount% objects with a payload of the given size in one committed transaction&#39; | 1024       | 10          |  3.060 ms |  6.677 ms | 0.3660 ms |  2.904 ms |  20.71 KB |
| &#39;Write %ObjectCount% objects with a payload of the given size in one committed transaction&#39; | 1024       | 100         |  3.965 ms |  8.093 ms | 0.4436 ms |  3.985 ms | 151.49 KB |
| &#39;Write %ObjectCount% objects with a payload of the given size in one committed transaction&#39; | 102400     | 10          |  4.844 ms |  3.865 ms | 0.2118 ms |  4.868 ms |  20.71 KB |
| &#39;Write %ObjectCount% objects with a payload of the given size in one committed transaction&#39; | 102400     | 100         | 15.121 ms | 48.413 ms | 2.6537 ms | 15.287 ms | 151.49 KB |
