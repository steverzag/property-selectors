# Benchmarks

BenchmarkDotNet over the parser, CPU only, with allocations measured. `SelectorBenchmarks` parses a selector, and parses
and builds its expression, over 8 selectors from a plain member to a condition. The model (`Order`, `Customer`,
`OrderLine`) is in `BenchModel.cs`. Moved from query-shaper's `lab/Benchmarks` at the split; its `Results` folder keeps the runs from before.

## Running

```
dotnet run -c Release -- --filter '*Selector*' --exporters github json --artifacts Results/<date>-<label>
```

On the .NET 11 SDK, `dotnet run` can hang while BenchmarkDotNet builds. Build first and run the program itself:

```
dotnet build -c Release
DOTNET_CLI_USE_MSBUILD_SERVER=0 MSBUILDDISABLENODEREUSE=1 ./bin/Release/net10.0/Steverzag.PropertySelectors.Benchmarks.exe --filter '*Selector*' --exporters json --artifacts Results/<date>-<label>
```

Compare a change against the commit before it, in a worktree of that commit, not only against an older result.
