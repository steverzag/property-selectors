# Wish list

Gaps and opportunities in Steverzag.PropertySelectors. Items 1 to 23 come from a review of the code, docs, roadmap and decision log on the
day of the 1.0 release (2026-12-18); 24 to 30 were added on 2026-12-22, and 31 and 32 later. The numbers never change, because the
[decisions](decisions.md) and the [roadmap](ROADMAP.md) cite them.

This is the main copy since 2026-12-26 (decision 183). It was a Claude Doc before.

## Open

In no particular order. What comes next is in the [roadmap](ROADMAP.md#next).

| # | Item | State |
|---|---|---|
| 8 | Limits per policy (`SelectorPolicy.WithLimits`) | Parked 2026-12-22, until an app needs it. Sketch in the [roadmap](ROADMAP.md#parked) |
| 10 | Lambda to text: `SelectorText.Of<Order>(o => o.Lines.Sum(l => l.Quantity))` | Open |
| 12 | Cache of parsed selectors | Open; benchmark first |
| 15 | Editor package for Monaco or CodeMirror, plus a TextMate grammar | Open |
| 16 | Browser playground (Blazor WASM) | Open |
| 19 | `SECURITY.md`, Dependabot, CodeQL, CONTRIBUTING, issue templates, package icon | Open; `SECURITY.md` parked 2026-12-23 |
| 22 | Replace ambient state with an explicit parse context | Open, 2.0-sized |
| 23 | Uses beyond EF Core | Open, 2.0-sized |
| 33 | Text of a date, an enum or a `Guid` that a database can run | Open; discuss with the dates and times |

Planned elsewhere, so not listed here: `TimeSpan`, more `DateOnly` / `TimeOnly`, synthetic functions, chain aliases, field access, a source
generator for trimming/AOT, a docs site and published benchmarks. They're in the [roadmap](ROADMAP.md).

## A. Language gaps

| # | Item | Why it matters | State |
|---|---|---|---|
| 1 | `Where(cond)`, `Any(cond)`, `All(cond)`, `Count(cond)` on collections | Filters on to-many navigations were the most common thing users couldn't write. `Tags\|Any(Name == "x")` becomes `EXISTS`; `Lines\|Where(Returned)\|Sum(Quantity)` a filtered aggregate. `Sum(If(…))` covered only part of it | Done 2026-12-19 (PS-160) |
| 2 | `Take(n)`, `Skip(n)`, `Distinct()` on collections | Top-N per row: `Reviews\|OrderByDescending(CreatedAt)\|Take(3)\|Average(Stars)` | Done 2026-12-22, plus `DistinctBy` (163, 164) |
| 3 | List membership: `Status\|In("Open", "Pending")` | Builds a parameterized `IN`; it took a chain of `\|\|` | Done 2026-12-22 (167) |
| 24 | Computed value per element: `Lines\|Select(Quantity * Price)` | Only the aggregates took a computed value, so its distinct, first or top values couldn't be written | Done 2026-12-22 (169) |
| 25 | Compare a Guid with text: `Id == "…"` | Was rejected, though enums accept text. Guid is a common key type | Done 2026-12-22 (166) |
| 26 | Remainder operator: `Number % 2 == 0` | Basic C#, with only a clumsy formula as a substitute | Done 2026-12-22 (173) |
| 27 | Absolute value: `Balance\|Abs()` | Was missing next to `Sign` and `Floor`; it took `If(x < 0, -x, x)` | Done 2026-12-22 (172) |
| 28 | Join a collection into text: `Tags\|Join(", ")` | Shows a list in one report column | Done 2026-12-24 (178) |
| 29 | Text formats: `Created\|Format("yyyy-MM")` | Labels for reports; a list of dates couldn't be joined, because `ToText()` refuses dates | Done 2026-12-26 (180) |
| 30 | Read the outer row inside a condition: `Lines\|Any(Quantity > $root.Total)` | Any C# lambda can do this and nothing here replaced it | Done 2026-12-22, as `$root` (165) |
| 31 | A collection as a value, as in `Status\|In(:allowed)` | An app couldn't pass a list it already has | Done 2026-12-23, in `In`; no list literal (174) |
| 32 | Compare a decimal with any double, as in `Price < Score` | Both sides were compared as decimal, so in memory a double that was NaN or too large threw an overflow error | Done 2026-12-25 (179) |
| 33 | Text of a date, an enum or a `Guid` that a database can run | Such values can't be joined into text in a query: `ToText()` refuses all three, and EF Core only runs `Format` in memory, after the rows are read. Each database writes them its own way, so it needs a look at what each one gives | Open |

Reviewed and left out: `First(cond)`, `MaxBy`, `Clamp`, `Contains` on a collection, `??` and `?:` are already short to write another way.
`GroupBy` is QueryShaper's job, regex is risky with client patterns, and `Median`, `Quarter` and `StartOfMonth` aren't C# built-ins.

## B. API ergonomics

| # | Item | Why it matters | State |
|---|---|---|---|
| 4 | Lambda helpers | The README needed `Expression.Parameter`, `CreateMemberAccess` and `Expression.Lambda` for the main use case | Done 2026-12-19, as `SelectorExpressions.CreateLambda` (160) |
| 5 | Parsing without exceptions | Validation endpoints had to catch exceptions, and each attempt reports only the first error | Done 2026-12-22, as `SelectorPolicy.TryParse` (170) |
| 6 | Result type checked at parse: `policy.Parse<Order, bool>(text)` | "Must be a boolean" at parse time, not a failure later when the lambda is built | Done 2026-12-23 (175) |
| 7 | Error codes on `SelectorParseException` | Messages are English-only (`Detail`) and reach end users through completion UIs. A stable `Code` allows localization and wording-proof tests | Done 2026-12-22 (170) |
| 8 | Limits per policy (`SelectorPolicy.WithLimits`) | `SelectorLimits` is process-wide, so a public and an admin endpoint, or two tenants, can't differ | Parked 2026-12-22 |
| 9 | List of members a selector reads | For column-level audit, `Include` hints, dropping cached results and index advice | Done 2026-12-23, as `SelectorExpressions.GetMemberReads` (176) |
| 10 | Lambda to text: `SelectorText.Of<Order>(o => o.Lines.Sum(l => l.Quantity))` | Typed clients, tests and saved reports stay correct when a property is renamed | Open |
| 11 | Fix or document record equality | `PropertySelector` is a `record` holding a delegate (`PropertyAccess`) and a mutable `ChildSelector`: two parses of one text are never equal, and `with` copies share their chain | Done 2026-12-26, documented (181) |
| 12 | Cache of parsed selectors | The same client text is parsed again on each request. A bounded cache keyed by policy, `T`, text and names; benchmark first | Open |

## C. Integration and tooling

| # | Item | Why it matters | State |
|---|---|---|---|
| 13 | System.Text.Json converter plus `IParsable` or `TypeConverter` for `PropertySelector` | DTOs, ASP.NET binding and configuration binding work directly. The non-generic form only: binding can't know which `SelectorPolicy` applies, so `PropertySelector<T>` is converted afterwards with `policy.Parse<T>` or `ToGeneric<T>` | Done 2026-12-19 (161) |
| 14 | Roslyn analyzer for selector strings | `PropertySelector<Order> x = "Lines\|Summ()"` failed only at run time; the analyzer reports it at compile time. Separate from the planned source generator | Done 2026-12-19 (162) |
| 15 | Editor package for Monaco or CodeMirror, plus a TextMate grammar | Highlighting and completion in browser UIs, built on the existing `Complete` | Open |
| 16 | Browser playground (Blazor WASM) | Type a selector, see its expression tree, normalized text and SQL. Pairs with the planned docs site | Open |

## D. Engineering and release

| # | Item | Why it matters | State |
|---|---|---|---|
| 17 | `dotnet pack` in CI, and a release workflow on `propertyselectors-v*` tags | `EnablePackageValidation` runs during pack, and CI only built and tested, so a breaking API change passed | Done 2026-12-19; steps in [RELEASING.md](RELEASING.md) |
| 18 | Windows job and tests under other cultures (`tr-TR`, `de-DE`) | Development is on Windows and CI was Ubuntu only. The Turkish `i` affects `ToLower` and case-insensitive name lookup; decimal separators affect literal round-trips | Done 2026-12-24 (177) |
| 19 | `SECURITY.md`, Dependabot, CodeQL, CONTRIBUTING, issue templates, package icon | 0.14.1 already shipped a security fix, and there is no reporting path | Open; `SECURITY.md` parked 2026-12-23 |
| 20 | Mutation testing with Stryker.NET | Shows whether the tests catch changes in behaviour | Done 2026-12-26 (182), see [MUTATION-TESTING.md](MUTATION-TESTING.md) |
| 21 | Bring the docs up to date | `ROADMAP.md` was about 300 KB, mostly history | Done 2026-12-26 (183) |

## E. Larger opportunities

Both are 2.0-sized directions rather than single tasks.

| # | Item | Why it matters | State |
|---|---|---|---|
| 22 | Replace ambient state with an explicit parse context | Parsing relies on about 20 `[ThreadStatic]` fields and ambient policy state. It works because parsing is synchronous, but makes re-entry hard to reason about (the 0.14.1 stack overflow was in this area). A context object would also make items 8 and 12 easy | Open |
| 23 | Uses beyond EF Core | The same engine could serve rules engines, feature-flag conditions and computed columns over in-memory data. With item 4's compiled delegates, that becomes a product of its own: worth a docs page, maybe a positioning change | Open |
