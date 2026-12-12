```

BenchmarkDotNet v0.15.8, Unknown 
Unknown processor
  [Host] : .NET 10.0.14 (10.0.14, 10.0.1426.52326) using MonoVM, Arm64 AOT VectorSize=128

Toolchain=InProcessEmitToolchain  IterationCount=10  WarmupCount=3  

```
| Method                                            | Encrypted | Mean          | Error       | StdDev      | Median        | Gen0       | Gen1     | Gen2     | Allocated  |
|-------------------------------------------------- |---------- |--------------:|------------:|------------:|--------------:|-----------:|---------:|---------:|-----------:|
| &#39;Load all rows + read all columns&#39;                | False     | 28,016.137 μs | 905.4026 μs | 598.8678 μs | 28,079.650 μs | 13281.2500 | 531.2500 | 531.2500 | 6722.91 KB |
|                                                   |           |               |             |             |               |            |          |          |            |
| &#39;Load all rows + read all columns&#39;                | True      | 31,313.946 μs | 450.6775 μs | 298.0952 μs | 31,278.375 μs | 13125.0000 | 562.5000 | 562.5000 | 6723.62 KB |
|                                                   |           |               |             |             |               |            |          |          |            |
| &#39;Filter + order + read all columns of the result&#39; | False     |  4,669.484 μs |  66.9638 μs |  44.2924 μs |  4,667.912 μs |  1906.2500 |  85.9375 |  85.9375 |  973.89 KB |
|                                                   |           |               |             |             |               |            |          |          |            |
| &#39;Filter + order + read all columns of the result&#39; | True      |  5,290.407 μs |  74.5324 μs |  49.2985 μs |  5,296.337 μs |  1898.4375 |  93.7500 |  93.7500 |  973.92 KB |
|                                                   |           |               |             |             |               |            |          |          |            |
| &#39;Find by key + read all columns&#39;                  | False     |      5.257 μs |   0.0833 μs |   0.0551 μs |      5.270 μs |     3.1934 |   0.0586 |   0.0586 |    1.59 KB |
|                                                   |           |               |             |             |               |            |          |          |            |
| &#39;Find by key + read all columns&#39;                  | True      |      5.640 μs |   0.0162 μs |   0.0085 μs |      5.638 μs |     3.1445 |   0.1074 |   0.1074 |    1.59 KB |
|                                                   |           |               |             |             |               |            |          |          |            |
| &#39;Write one row and commit&#39;                        | False     |  2,363.438 μs | 197.7948 μs | 103.4505 μs |  2,385.273 μs |          - |        - |        - |    2.11 KB |
|                                                   |           |               |             |             |               |            |          |          |            |
| &#39;Write one row and commit&#39;                        | True      |  4,960.235 μs | 615.4788 μs | 407.1011 μs |  5,140.065 μs |     3.9063 |        - |        - |    2.09 KB |
