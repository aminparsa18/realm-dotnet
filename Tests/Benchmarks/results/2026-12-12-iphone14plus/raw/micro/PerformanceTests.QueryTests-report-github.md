```

BenchmarkDotNet v0.15.8, Unknown 
Unknown processor
  [Host] : .NET 10.0.14 (10.0.14, 10.0.1426.52326) using MonoVM, Arm64 AOT VectorSize=128

Job=ShortRun  Toolchain=InProcessEmitToolchain  IterationCount=3  
LaunchCount=1  WarmupCount=3  

```
| Method                                                                         | ObjectCount | Mean        | Error        | StdDev     | Median      | Gen0      | Gen1     | Gen2     | Allocated  |
|------------------------------------------------------------------------------- |------------ |------------:|-------------:|-----------:|------------:|----------:|---------:|---------:|-----------:|
| &#39;Count the objects of a query that matches half of %ObjectCount% elements&#39;     | 100         |    23.97 μs |    13.710 μs |   0.751 μs |    23.56 μs |    9.7351 |   0.2136 |   0.2136 |    4.83 KB |
| &#39;Enumerate the results of a query that matches half of %ObjectCount% elements&#39; | 100         |    88.38 μs |     6.804 μs |   0.373 μs |    88.31 μs |   41.9922 |   4.1504 |   4.1504 |   22.28 KB |
| &#39;Count the objects of a query that matches half of %ObjectCount% elements&#39;     | 1000        |    27.78 μs |    15.446 μs |   0.847 μs |    27.44 μs |    9.7351 |   0.2441 |   0.2441 |    4.83 KB |
| &#39;Enumerate the results of a query that matches half of %ObjectCount% elements&#39; | 1000        |   698.80 μs |    45.255 μs |   2.481 μs |   699.75 μs |  366.2109 |  33.2031 |  33.2031 |  177.16 KB |
| &#39;Count the objects of a query that matches half of %ObjectCount% elements&#39;     | 10000       |    59.41 μs |    34.186 μs |   1.874 μs |    60.34 μs |    9.7046 |   0.2441 |   0.2441 |    4.83 KB |
| &#39;Enumerate the results of a query that matches half of %ObjectCount% elements&#39; | 10000       | 7,925.85 μs | 2,273.978 μs | 124.644 μs | 7,863.61 μs | 3312.5000 | 218.7500 | 218.7500 | 1725.29 KB |
