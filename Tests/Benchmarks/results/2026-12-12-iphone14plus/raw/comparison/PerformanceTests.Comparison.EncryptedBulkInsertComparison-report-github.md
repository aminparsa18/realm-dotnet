```

BenchmarkDotNet v0.15.8, Unknown 
Unknown processor
  [Host] : .NET 10.0.14 (10.0.14, 10.0.1426.52326) using MonoVM, Arm64 AOT VectorSize=128

Toolchain=InProcessEmitToolchain  InvocationCount=1  IterationCount=10  
UnrollFactor=1  WarmupCount=3  

```
| Method                                  | Encrypted | Mean     | Error    | StdDev   | Median   | Gen0       | Gen1      | Gen2      | Allocated |
|---------------------------------------- |---------- |---------:|---------:|---------:|---------:|-----------:|----------:|----------:|----------:|
| &#39;Insert 10,000 rows in one transaction&#39; | False     | 71.66 ms | 0.691 ms | 0.457 ms | 71.83 ms | 31000.0000 | 1000.0000 | 1000.0000 |  15.19 MB |
|                                         |           |          |          |          |          |            |           |           |           |
| &#39;Insert 10,000 rows in one transaction&#39; | True      | 79.55 ms | 1.355 ms | 0.806 ms | 79.31 ms | 31000.0000 | 1000.0000 | 1000.0000 |  15.19 MB |
