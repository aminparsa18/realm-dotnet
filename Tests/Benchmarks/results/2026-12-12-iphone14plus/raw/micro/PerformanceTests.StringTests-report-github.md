```

BenchmarkDotNet v0.15.8, Unknown 
Unknown processor
  [Host] : .NET 10.0.14 (10.0.14, 10.0.1426.52326) using MonoVM, Arm64 AOT VectorSize=128

Job=ShortRun  Toolchain=InProcessEmitToolchain  IterationCount=3  
LaunchCount=1  WarmupCount=3  

```
| Method                                                                | StringSize | Mean        | Error       | StdDev   | Median      | Gen0   | Gen1   | Gen2   | Allocated |
|---------------------------------------------------------------------- |----------- |------------:|------------:|---------:|------------:|-------:|-------:|-------:|----------:|
| &#39;Get a property of type string, 32 properties per invocation&#39;         | 20         |    420.4 ns |   298.56 ns | 16.37 ns |    412.4 ns | 0.1287 |      - |      - |      64 B |
| &#39;Set a property of type string, 32 properties per invocation&#39;         | 20         |    571.4 ns |    40.71 ns |  2.23 ns |    571.3 ns |      - |      - |      - |         - |
| &#39;Find an object by its string primary key, 32 lookups per invocation&#39; | 20         |  4,041.8 ns |   155.08 ns |  8.50 ns |  4,045.7 ns | 2.7008 | 0.0381 | 0.0381 |    1304 B |
| &#39;Get a property of type string, 32 properties per invocation&#39;         | 100        |  1,069.5 ns |    70.64 ns |  3.87 ns |  1,068.2 ns | 0.4578 |      - |      - |     224 B |
| &#39;Set a property of type string, 32 properties per invocation&#39;         | 100        |    868.1 ns |   117.64 ns |  6.45 ns |    866.1 ns |      - |      - |      - |         - |
| &#39;Find an object by its string primary key, 32 lookups per invocation&#39; | 100        |  4,449.5 ns | 1,636.28 ns | 89.69 ns |  4,437.9 ns | 2.6932 | 0.0458 | 0.0458 |    1304 B |
| &#39;Get a property of type string, 32 properties per invocation&#39;         | 1000       | 10,836.5 ns |   729.98 ns | 40.01 ns | 10,839.8 ns | 5.1575 |      - |      - |    2024 B |
| &#39;Set a property of type string, 32 properties per invocation&#39;         | 1000       |  5,015.2 ns |    70.41 ns |  3.86 ns |  5,017.2 ns |      - |      - |      - |         - |
| &#39;Find an object by its string primary key, 32 lookups per invocation&#39; | 1000       |  8,470.5 ns |   189.58 ns | 10.39 ns |  8,468.4 ns | 2.6855 | 0.0458 | 0.0458 |    1305 B |
