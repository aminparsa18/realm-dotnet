```

BenchmarkDotNet v0.15.8, Unknown 
Unknown processor
  [Host] : .NET 10.0.14 (10.0.14, 10.0.1426.52326) using MonoVM, Arm64 AOT VectorSize=128

Job=ShortRun  Toolchain=InProcessEmitToolchain  InvocationCount=1  
IterationCount=3  LaunchCount=1  UnrollFactor=1  
WarmupCount=3  

```
| Method                                                                               | Mean          | Error         | StdDev        | Median        | Allocated |
|------------------------------------------------------------------------------------- |--------------:|--------------:|--------------:|--------------:|----------:|
| &#39;Convert the C# model classes (all property types) to a Realm schema&#39;                |      4.264 μs |      3.759 μs |     0.2060 μs |      4.167 μs |   1.13 KB |
| &#39;Create a new Realm file with a schema containing all property types, then close it&#39; | 19,607.293 μs | 21,962.606 μs | 1,203.8446 μs | 19,731.876 μs |  48.74 KB |
