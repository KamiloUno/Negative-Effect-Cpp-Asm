# Negative Effect — Image Processing Benchmark (C++ vs Assembly)

A compact benchmark suite comparing image-processing execution times between C++ and handwritten Assembly implementations. The goal is to measure performance differences, micro-optimizations, and calling/interop overhead across native implementations.

Key points
- Purpose: compare processing time for the same image tasks implemented in C++ and Assembly.
- Method: run identical workloads (same images, same ops) and record wall-clock and CPU times; repeat to get averages.
- Output: per-run timings, averages, and simple CSV/log for plotting.

## Generating with C++
<img width="1567" height="941" alt="image" src="https://github.com/user-attachments/assets/db4ebaf2-ed09-474c-816b-b3cf19f30f56" />

## Generating with ASM
<img width="1567" height="967" alt="image" src="https://github.com/user-attachments/assets/f1ca09d3-612a-4491-a9e2-5f0472a3293f" />

