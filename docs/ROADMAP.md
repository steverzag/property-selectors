# Roadmap

What is open in PropertySelectors. New ideas and their numbers are in the [wish list](WISHLIST.md), the reasons behind what was built in the
[decisions](decisions.md), and what each version holds in the [changelog](../src/Steverzag.PropertySelectors/CHANGELOG.md).

The roadmap up to 2026-12-26, with every finished phase, is kept as it was in [history/ROADMAP.md](history/ROADMAP.md) (decision 183). It was
written in `docs/`, so its links to other documents start from there. QueryShaper's plans are in
[its own roadmap](https://github.com/steverzag/query-shaper/blob/main/docs/ROADMAP.md).

## Where we are

- **Released:** `1.1.0` (2026-12-23, grammar 1.1), after `1.0.0` (2026-12-18). Pull requests are checked against the `1.1.0` API.
- **Built, not released:** collections in `In` (174), `Parse<T, TResult>` (175), `GetMemberReads` (176), `Join` on a collection (178), a
  `decimal` compared with any `double` (179) and `Format` (180). There is no rush for `1.2.0`.
- **What stays true:** no dependencies, and nothing here knows about filtering, EF Core or dependency injection. Selectors mean what C# means;
  what a database can't run is documented and doesn't block a feature (164).

## Next

Picked 2026-12-26, in this order, each discussed before it's built:
1. The missing [dates and times](#dates-and-times).
2. A cache of parsed selectors (wish list item 12), if a benchmark shows it's worth it.
3. Lambda to text (wish list item 10).

The other open wish list items are 15, 16, 19, 22, 23 and 33.

## Open

### Dates and times
The goal (017) is to cover most of what callers do with dates in .NET. Missing:
- **`TimeSpan`.** Its parts (`Duration|Hours`), comparisons, `Min` and `Max` work. It has no literal, no `Format`, no `Sum` or `Average`, and
  can't be added to a date. Operators on dates and durations stay out (027). What each database translates is still unchecked.
- **`ToTimeOnly()`** from a `DateTime`, and **`ToDateOnly()` / `ToTimeOnly()`** from a `DateTimeOffset`. They were held back because some
  databases can't run them, which no longer blocks a function (096, 164). To decide: the local or the UTC date of a `DateTimeOffset`.
- **Differences between two `TimeOnly` values.** `DiffHours` and the others take `DateTime`, `DateTimeOffset` and, for some, `DateOnly`.

### Language
- **Arguments that take only a literal** (to discuss). The rule is that an argument takes any selector (167.6). The exceptions are
  `ElementAt`'s index and the text of `DateTime`, `DateTimeOffset`, `DateOnly` and `TimeOnly`.
- **Aliases for a value inside a chain** (031.3), an experiment. `:` is reserved for them. To settle: syntax, scope, name rules, `ToString()`,
  limits, and whether EF Core translates the repeated part well.
- **`$parent`**, the level between `$` and `$root` (165).
- **`SelectMany`** (169).

### Literals a database computes
Found through QueryShaper before 1.0 and left for later; not checked again since.
- **A literal `NaN` or infinity inside an aggregate** (N43) fails when the query runs, on the three databases: `Max(Sqrt(0 - 1))`,
  `Average(Exp(1000))`. EF Core computes the literal in C# and can't send it.
- **Whole literals multiplied next to a column** (`Number + 2000000000 * 2`) wrap, because EF Core computes them in C#.

### Engineering
- **A `net11.0` build** in the package, once the library needs something only .NET 11 has (184). Until then the tests run the `net10.0` one
  on both versions.
- **`ArithmeticOperationTokenizer.SanitizeNegations`** may partly be dead code: a mutation that skips its parentheses changed no test. See
  [MUTATION-TESTING.md](MUTATION-TESTING.md).
- **Completing a half-typed name** still throws and catches an exception inside the library. It costs microseconds.

### In QueryShaper
- **Hide the built-in `Format`** before it moves to the version that has it, for example with
  `.ExceptFunctions(f => f.IsBuiltIn && f.Name == "Format")`: a database can't run it in a filter, and QueryShaper has its own.

## Parked

- **Limits per policy** (2026-12-22, until an app needs it; wish list item 8). Sketch, not decided: `policy.WithLimits(maxLength, maxDepth)`,
  where a limit not set follows `SelectorLimits`. To settle: whether a policy can raise the global limits or only lower them, and whether a
  second call replaces the first. To check: `Switch` and `In` read their piped text again when built, with no policy active, so a raised
  limit might not reach them.
- **`SECURITY.md`** (2026-12-23; part of wish list item 19).

## Later

- **Synthetic functions** (020): a function defined by composing selectors, registered under its own name. To settle: who defines one and
  where, whether it takes arguments and how they are typed, and how it counts against the limits.
- **Field access:** a setting, off by default, to read public fields and a `ValueTuple`'s `Item1` in both forms. EF Core translates mapped
  properties, so it mostly helps in memory, and it widens what a client can reach.
- **A source generator** for finding custom functions, for trimming and AOT.
- **Published benchmarks and a docs site.**
