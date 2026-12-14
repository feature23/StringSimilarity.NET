using BenchmarkDotNet.Running;
using F23.StringSimilarity.Benchmarks;

// Pass --filter to choose benchmarks, e.g. --filter '*LengthBenchmarks*'.
// With no arguments, BenchmarkDotNet prompts for which benchmark class to run.
BenchmarkSwitcher.FromAssembly(typeof(Benchmarks).Assembly).Run(args);
