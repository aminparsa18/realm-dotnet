```

BenchmarkDotNet v0.15.8, Unknown 
Unknown processor
  [Host] : .NET 10.0.14 (10.0.14, 10.0.1426.52326) using MonoVM, Arm64 AOT VectorSize=128

Job=ShortRun  Toolchain=InProcessEmitToolchain  IterationCount=3  
LaunchCount=1  WarmupCount=3  

```
| Method                                                                                      | Mean       | Error     | StdDev   | Median     | Gen0   | Gen1   | Gen2   | Allocated |
|-------------------------------------------------------------------------------------------- |-----------:|----------:|---------:|-----------:|-------:|-------:|-------:|----------:|
| &#39;Get a property of type RealmObject (link to another object), 32 properties per invocation&#39; | 1,280.4 ns |  82.97 ns |  4.55 ns | 1,279.3 ns | 0.6351 | 0.0687 | 0.0687 |     344 B |
| &#39;Set a property of type RealmObject (link to another object), 32 properties per invocation&#39; |   322.6 ns | 215.31 ns | 11.80 ns |   318.7 ns |      - |      - |      - |         - |
