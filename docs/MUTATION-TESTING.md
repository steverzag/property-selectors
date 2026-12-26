# Mutation testing

[Stryker.NET](https://stryker-mutator.io/docs/stryker-net/introduction/) makes one small change to the library at a time, such as `<` to
`<=`, and runs the tests that reach it. A change no test catches shows a gap in the tests, or code that makes no difference. It's a tool
to run by hand, not a CI check (decision 182).

## Running it

```
dotnet tool restore
cd tests/Steverzag.PropertySelectors.Tests
dotnet stryker                                      # everything in stryker-config.json, about 15 minutes
dotnet stryker -m "ConditionalSelectors/In.cs"      # one file, about 4 minutes, most of it setup
```

Don't build the repo while it runs: it uses the same build output. The report is `StrykerOutput/<time>/reports/mutation-report.html`,
which git ignores.

`stryker-config.json` covers arithmetic, conditions, `If`, `Switch`, `In` and overload resolution, where a mistake gives a wrong result
without an error. It leaves out changes to strings, which are mostly error wording.

## Baseline (2026-12-26, Stryker.NET 5.2.0)

| Run | Caught | Not caught | Score |
|---|---|---|---|
| First | 1,228 | 179 | 87.28% |
| With `OperandRulesTests` | 1,243 | 164 | 88.34% |

After the second run, more tests for negation raised `ArithmeticUtils.cs` alone from 241 to 245 of 275. Another 312 changes didn't
compile, so they weren't tested.

The new tests found no bug in the library. They cover what no test noticed: the type a comparison or `In` works in, which side a cast hint
names, `null` in arithmetic inside a condition, null enums in an ordered comparison, undeclared names in a `[Flags]` text, and the type of a
negation.

**Single results vary.** Between the two runs a few changes went from caught to not caught with no code change. Compare scores to
about a point, and check a survivor with a test before believing it.

## What's left

Not every survivor was checked one by one. The kinds seen so far:

- **No difference:** skipping a conversion to the type a value already has, converting to a nullable first, swapping the sides of a
  comparison with `null`.
- **Guards no selector seems to reach,** since parsing refuses the same thing earlier. Most of the 23 changes that no test runs are these.
- **Which of two errors is reported, or its position:** worth a test only if the message misleads.
- **Possibly dead code:** `ArithmeticOperationTokenizer.SanitizeNegations` wraps a negated value in parentheses, and leaving that out
  fails no test. To look at before removing it.
