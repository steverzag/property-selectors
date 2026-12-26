# Roadmap

> The roadmap of PropertySelectors. Up to the split (039, 2026-12-18) it was the shared roadmap of both products, in
> `steverzag/steverzag-dotnet-querying`; sections that concern only the other product point to [its roadmap](https://github.com/steverzag/query-shaper/blob/main/docs/ROADMAP.md).

## 1. The two products

| | **PropertySelectors** | **QueryShaper** |
|---|---|---|
| **What it is** | A small language that turns a string into a LINQ `Expression`. For example, `"Phones.Id\|Average()"` becomes `p => p.Phones.Select(x => x.Id).Average()`. | A set of `IQueryable<T>` extensions that run **filter, order, paginate, group/aggregate and map** requests described as data. It uses PropertySelectors to name fields. |
| **Problem it solves** | A client (HTTP API, saved report, UI grid) needs to point at a property, a computed value or an aggregate **without compiled lambdas**, and the result must be an expression a query provider can read. What a provider can't run is hidden, rewritten or left out by its integration (decision 164). | It removes the hand-written query plumbing behind "grid" and "report" endpoints: one request DTO is turned into one translatable query. |
| **Audience** | Library authors and anyone who builds dynamic expressions. | Application developers writing data-access APIs (mainly EF Core). |
| **Dependencies** | **None** (BCL only). This must stay true. | Core: PropertySelectors + `Microsoft.Extensions.DependencyInjection.Abstractions` + `Microsoft.Extensions.Options`. `.EntityFrameworkCore` add-on: EF Core (async pagination). |
| **Project** | `src/Steverzag.PropertySelectors/` | `src/Steverzag.QueryShaper/` + `src/Steverzag.QueryShaper.EntityFrameworkCore/` |
| **Tests** | `tests/Steverzag.PropertySelectors.Tests/` (2978 tests, all passing) | `tests/Steverzag.QueryShaper.Tests/` on SQLite (1868 tests covering every feature, all passing); `tests/Steverzag.ProviderTests/` on SQLite, SQL Server and PostgreSQL in containers (1500 tests) |

**The dependency rule:** QueryShaper depends on PropertySelectors, never the other way round.
PropertySelectors knows nothing about filtering, EF Core or DI.

More detail is in [property-selectors/](property-selectors/README.md) and [query-shaper/](https://github.com/steverzag/query-shaper/blob/main/docs/query-shaper/README.md).

## 2. Where we are (snapshot)

Released: PropertySelectors `1.1.0` (2026-12-23, Grammar 1.1): filters and parts of collections, `Select`, `In`, `$` and
`$root`, `%`, `TryParse`, and an analyzer in the package. It follows `1.0.0` (2026-12-18). For QueryShaper's versions, see
[its roadmap](https://github.com/steverzag/query-shaper/blob/main/docs/ROADMAP.md).

### PropertySelectors: released (`1.1.0`)
- ✅ Property paths, nested navigation, and collection projection (`Phones.Number`), with null propagation through
  optional navigations and functions (decision 076).
- ✅ Functions by name (Grammar 0.4: `Reviews|OrderByDescending(CreatedAt)|First()|Stars`), each with a generic and a
  non-generic version, piped and static forms (decision 016). Catalog in `property-selectors.md` → "Function catalog":
  - aggregation (`Count`, `LongCount`, `CountDistinct`, `Sum`, `Average`, `Min`, `Max`, also over a per-element value)
  - element (`First`, `Last`, `ElementAt`)
  - ordering (`OrderBy`, `OrderByDescending`, `ThenBy`, `ThenByDescending`)
  - filtering (`Where`, `Any`, `All`, `Take`, `Skip`, `Distinct`, `DistinctBy`, and `Count` / `LongCount` with a condition;
    grammar 1.1), with `$` for the element and `$root` for the row
  - projection (`Select`, grammar 1.1)
  - math (20, including `Greatest` / `Least`, and `Abs` since grammar 1.1)
  - string (16; a string's length is its `Length` property)
  - date (literals, `Add…`, `Diff…`, `Now` / `UtcNow` / `NowOffset` / `UtcNowOffset` / `Today`)
  - null handling (`Coalesce`)
  - a value in a list (`In`, grammar 1.1)
  - conversion (`ToInt`, `ToLong`, `ToDouble`, `ToDecimal`, `ToText`; decision 093.13, grammar 0.7; `ToDateOnly`, grammar 0.8)
- ✅ Literal values (`42`, `5L`, `9.99m`, `1.5`, `true`, `"text"`, and `DateTime("…")`-style date literals, decision 017) and an arithmetic grammar (`(Amount + 2) * 3`).
- ✅ Conditions (decision 079): `Price > Cost && Status == "Active"`, `ShippedAt == null`, with literals sent as query parameters.
- ✅ Conditional values (decision 080): `If(Price < 10, "Cheap", "Other")` and
  `Status|Switch("Open", 1, 2)`, translated to `CASE WHEN`.
- ✅ Caller-supplied names (decision 083): `Quantity / :total * 100`, resolved through `SelectorNames`.
- ✅ `SelectorRegistry`: built-ins and custom functions from tables, custom functions also from types (`[SelectorToken]`), one owner per function name
  (`Replace` to take over a built-in), cached compiled factories.
- ✅ Function sets (decision 088): `SelectorRegistry.Set<TKey>()`, functions kept apart from the main registry and
  turned on per call (`Parse<T>(text, names, sets)`, `CompleteWith`).
- ✅ Parsing without exceptions, with error codes (`TryParse`, decision 170), JSON and configuration binding for
  `PropertySelector` (decision 161), and an analyzer that checks constant selector text (decision 162).
- ✅ Metadata for UIs: `PropertiesExplorer<T>`, `FunctionCatalog` (`All`, `After`, `Next`) and completions
  (`MemberFilter.Complete`).
- ✅ Public API curated in Phase 4; package validation against the last release, run by CI on every pull request,
  and releases published from tags ([RELEASING.md](RELEASING.md)).
- ⚠️ Known gaps (details in Phase 3):
  - The date/time catalog is incomplete: `TimeSpan`.
  - Function arguments are typed only in the generic form (decision 018).

### QueryShaper: in preview
A query-shaper section: see [its roadmap](https://github.com/steverzag/query-shaper/blob/main/docs/ROADMAP.md).

### Lab infrastructure
A query-shaper section: see [its roadmap](https://github.com/steverzag/query-shaper/blob/main/docs/ROADMAP.md).

## 3. Where we are heading

The end state is two NuGet packages, both versioned independently but released from this repository:

```
Steverzag.PropertySelectors                    ← zero dependencies, AOT/trim-friendly in the long run
Steverzag.QueryShaper                       ← depends on PropertySelectors + DI abstractions
Steverzag.QueryShaper.EntityFrameworkCore   ← async pagination / EF-specific bits
```
These are separate products under a shared author prefix (see decision 005).

The lab (`lab/`: Data, Sandbox, Benchmarks) stays in the repository and is **never packed**.

## 4. Phases

Each phase ends in a state where everything compiles, all tests are green, and the docs are current.

### Phase 0: Restore and stabilize the lab ✅ (2026-11-22)
- [x] Fix the Benchmark build (the missing `using`).
- [x] Remove the stray `Microsoft.CodeAnalysis` usings (`OrderParameters.cs`, `AppDbContext.cs`) and the unused Roslyn package from `Data`.
- [x] Add `Directory.Build.props` with shared `TargetFramework`, `LangVersion`, `ImplicitUsings`, `Nullable` and `Deterministic`. `TreatWarningsAsErrors` is opt-in per project.
- [x] Triage warnings. All 73 were nullable-reference warnings. The 21 in PropertySelectors are fixed, and that library and its tests now build with `TreatWarningsAsErrors`. The remaining 51 are in QueryShaper (40) and Data (11): mostly `GroupByKeys.cs` (21) and `FilteringExtensions.cs` (19). They are handled in Phase 2.
- [x] Add a CI workflow (`.github/workflows/ci.yml`) that runs build and test on pushes to `main` and on pull requests.
- [x] Docs initialized (this file, the product docs, the decision log).

### Phase 1: Separate library code from lab code ✅ (2026-11-22)
- [x] Move the former `ExpDataWorkerBeta/Feature/**` code into the class library `src/Steverzag.QueryShaper/`. Its only package dependency is DI abstractions.
- [x] Move the sandbox app to `lab/Sandbox/`. It keeps Bogus, BenchmarkDotNet and SqlServer.
- [x] Adopt this folder layout, with a new `Steverzag.Lab.sln` organized into `src`/`tests`/`lab` solution folders:
  ```
  src/Steverzag.PropertySelectors/   src/Steverzag.QueryShaper/   src/Steverzag.QueryShaper.EntityFrameworkCore/
  tests/Steverzag.PropertySelectors.Tests/
  lab/Data/   lab/Sandbox/   lab/Benchmarks/
  docs/
  ```
- [x] Rename namespaces: `ExpDataWorker.PropertySelectors` → `Steverzag.PropertySelectors` and `ExpDataWorkerBeta.Feature.*` → `Steverzag.QueryShaper.*`. Rename the configuration types: `AddDataWorker` → `AddQueryShaper`, and `DataWorker*` → `QueryShaper*`.
- [x] Decide on EF Core coupling (006). `PaginateAsync` moved to `Steverzag.QueryShaper.EntityFrameworkCore` and gained a `CancellationToken`. The core gained a sync `Paginate`.

### Phase 2: QueryShaper test baseline ✅ (2026-11-24)
A query-shaper section: see [its roadmap](https://github.com/steverzag/query-shaper/blob/main/docs/ROADMAP.md).

### Phase 3: Close the PropertySelectors gaps
- [x] Non-generic arithmetic with properties (2026-11-24). `(PropertySelector)"Age * 2"` threw, because the non-generic path parsed against `PropertySelector<object>`. `ArithmeticOperationParser` now builds through an operand factory and an operation factory. `Parse<T>()` creates `PropertySelector<T>`/`ArithmeticOperationSelector<T>`. The new `Parse()` creates the non-generic `PropertySelector`/`ArithmeticOperationSelector`, whose property paths resolve against the target when the expression is built. Tests run the same ten expressions through both paths (operators, negation, two properties, nested path, precedence, grouping). An unknown property in the non-generic form fails only when the expression is built, with `Expression.PropertyOrField`'s `ArgumentException` (see the error-message item below).
- [x] Avg return type follows the element type (2026-11-24). Doing it turned up a bigger bug: **Sum, Avg, Min and Max only worked on `int` collections.** Each one called a single `MethodInfo` taken with `.First(...)` from `typeof(Enumerable).GetMethods()`, which in reflection order is the `IEnumerable<int>` overload. So `long`, `decimal`, `double`, `float` and the nullable forms all failed with an `ArgumentException` when the expression was built. QueryShaper never hit it because every aggregate in its tests ran over `int`. All four now pick the overload for the element type (`Implementations.GetAggregateMethod`, cached), with Min/Max falling back to the generic overload for other comparable types (dates, strings). Avg's declared type is that overload's return type, so it is `decimal` for decimals, `float` for floats and `double?` for `int?`. The declared type now matches the built expression for every aggregate. The four fixed `MethodInfo`s were removed. Also fixed: `MinAggregationSelector` used `nameof(MaxAggregationSelector)` in its error message. Tests cover each element type through both selector forms, plus `double` and `decimal` aggregates through EF on SQLite.
- [x] **Aggregates over an empty collection** (found 2026-11-23; decided and implemented 2026-11-24, **decision 014**). Over non-nullable elements, `Min`, `Max` and `Avg` declared a non-nullable type (`int`, `double`). In memory, `Enumerable.Min/Max/Average` threw on an empty sequence. In SQL they returned `NULL`, which failed when EF materialized it into a non-nullable value (mapping `Reviews.Stars|$FN_AGGR_MAX` into an `int` property: "Nullable object must have a value"). `ApplySelect` and ordering already worked. All three now lift a non-nullable value element to nullable before aggregating (`.Select(x => (int?)x).Max()`) and declare the nullable type, so an empty collection gives `null` in memory and in SQL. `Sum` is unchanged (an empty sum is 0). Mapping rule 010.9 now rejects these aggregates into a non-nullable destination at registration. Tests: every element type through both selector forms on an empty collection, arithmetic on a lifted `Max`, and mapper registration/null results through EF on SQLite.
- [x] **A coalesce selector, so a caller can choose a default for null** (found 2026-11-24, follow-up to decision 014; designed and implemented 2026-11-24, **decision 015**). `Min`, `Max` and `Avg` are now nullable, so mapping `Reviews.Stars|$FN_AGGR_MAX` into an `int` property is rejected at registration, and the selector language has no way to say "or 0 if empty". Decided: a variadic `$FN_COALESCE` in the dependent form, where the piped value is the first operand: `a|$FN_COALESCE(b, c, 0)` → `a ?? b ?? c ?? 0`. Every argument is a selector (a literal default, a property, a chain), resolved against the scope root. Every operand except the last must be nullable, otherwise it is rejected (also a non-nullable piped value). Types unify like C#'s `??` (numbers widen), and the result is nullable only if the last operand is. Collections are rejected. To implement:
  - [x] `CoalesceSelector<T>` / `CoalesceSelector` in `NullSelectors/`, with one overload for any argument count ≥ 1, and the right fold `Coalesce(o0, Coalesce(o1, …))` (2026-11-24). The generic form validates when parsed, as far as the types are known; both forms validate fully when the expression is built.
  - [x] Declared type when the selector is parsed: exact when every fallback is a literal. With a property fallback it is `null` until the expression is built, except for a reference-type subject (`string`), which declares its own type. The mapper (010.9) is unaffected because it checks the built expression.
  - [x] Tests (2026-11-24): 47 in `CoalesceSelectorTests`, through both selector forms (aggregate over an empty collection, nullable properties with literal and property fallbacks, several operands, widening, chaining, as a function argument, and every rejection). 5 in `CoalesceFilterTests` on SQLite (filters, ordering, `COALESCE` in `ToQueryString()`). 3 in `MapperTests` (010.9 accepts `…|$FN_COALESCE(0)` into an `int` destination and still rejects a nullable last operand).
  - [x] Documented in `property-selectors.md` ("Coalesce: a default for null").
- [x] **Typed function arguments** (found 2026-11-24 while designing decision 015; decided and implemented 2026-11-25, **decision 018**). `TryGetParameters` parses every argument as a non-generic `PropertySelector`, so a property argument has no `SelectorType` when the selector is parsed. Only literals are typed. Effects: `COALESCE` with a property fallback has no declared type until the expression is built, so a function chained after it fails in the generic form. **`MATH_MAX`/`MATH_MIN` throw when the selector is parsed if no argument has a known type** (confirmed 2026-11-24): `$FN_MATH_MAX(A, B)` with two properties, or with an argument that is itself a function, fails in the generic form with "No valid numeric types found in the list". *(Fixed 2026-11-24 in 016's declared-type step: with no known argument type they now declare no type until the expression is built, like `ROUND`.)* **`DT_ADD*` declares the wrong type** (confirmed 2026-11-24): it declares `Parameters[0]?.Type ?? typeof(DateTime)`, and a property argument has no type, so it always declares `DateTime`. `$FN_DT_ADDDAYS(Day, 3)` on a `DateOnly` declares `DateTime` but builds `DateOnly`, and on a `DateTimeOffset` it builds `DateTimeOffset`. Anything that trusts the declared type before the expression is built gets it wrong. It also blocks the item below. It needs the root type passed down to argument parsing. In the dependent form, `T` is the piped type, not the root type. Ties into decision 016.
  - Implemented (2026-11-25, decision 018). In the generic form the registry parses each argument as `PropertySelector<TScope>` through a delegate cached per type. `TryResolveGeneric` now receives the root type (`T`) next to the piped type. `[SelectorToken]` gained `Arguments`: `ArgumentScope.Root` (default) or `TargetElement` (the four ordering functions, whose arguments resolve against the element inside a lambda). The non-generic form stays untyped; `ToGeneric<T>()` types it. An unknown property in an argument now fails when the selector is parsed in the generic form, but argument-count and piped-form errors are still reported first: when typing an argument fails, the function is built from the untyped argument, and the argument error is rethrown only if that succeeds. `DT_ADD*` declares the subject type or `null`, never a guessed `DateTime`. `ElementAt` reads its index through a new `IIntegerLiteralSelector`, because the literal is now the generic record.
  - Tests: 34 in `TypedArgumentsTests` (29 failed on the old code). Declared = built for 16 static and chained forms (`DT_ADD*` on `DateOnly`/`DateTimeOffset`, math with property, nested-function and arithmetic arguments, `COALESCE` with property fallbacks, a function after `COALESCE`). Also argument types, ordering arguments typed and resolved against the element, unknown properties rejected when parsed (non-generic still at build), structural errors first, and `ElementAt`. `PipedFormTests` now checks declared = built for **both** forms of every pair, so the `UnknownUntilBuilt` exceptions are gone. Seven tests that pinned "no type until built" or "rejected when built" in the generic form were rewritten.
- [x] **String literals are not opaque to the parser** (found and fixed 2026-11-24). Quoted text is now skipped by the three scanners that look for structure: the pre-scan (`AnalyzePropertySelector`: operators, `|`, parentheses), the argument splitter (`TryGetParameters`: commas, parentheses) and the arithmetic tokenizer (operands, plus a quoted literal as an operand of its own). A literal runs to the next `"`, with no escapes; an unclosed quote swallows the rest of the text. Tests: 14 cases through both selector forms in `QuotedLiteralTests` (`"n/a"`, `"a|b"`, `"(x"`, quoted arguments with commas and parentheses, quoted arguments inside arithmetic), and `Nickname|$FN_COALESCE("n/a")` back in `CoalesceSelectorTests`. 15 of the 16 failed on the old code; `"a, b"` on its own already worked. The original finding: `"n/a"` (and any literal with `+ - * /`) was parsed as arithmetic and failed with `Invalid char: "`. Correction to the original finding: `$VAL_STR:` as a function argument was not affected by operators, because each argument is parsed on its own and a `$VAL_` part is opaque. It still can't contain a comma or parentheses as an argument, since the payload has no end marker. Use a quoted string for that.
- [x] **In arithmetic, a chain that starts with a property can't contain a function with arguments** (found and fixed 2026-11-24). The property branch now tracks parenthesis depth once a `|` segment starts with `$`, so whitespace, commas and operators inside the arguments stay in the operand. Tests: 5 expressions through both selector forms in `ArithmeticOperationSelectorTests` (operand on either side, inside a group, arithmetic inside the arguments), plus `First|$FN_COALESCE(0) + 1` in `CoalesceSelectorTests`. All 7 failed on the old tokenizer. The original finding (found 2026-11-24): `ArithmeticOperationTokenizer.ReadSelector` has two operand branches. One starting with `$` tracks parenthesis depth, so `$FN_MATH_POW(2, 3) * 2` works (tested). One starting with a property name stops at the first `(`, so `First|$FN_COALESCE(0) + 1` is split into `First|$FN_COALESCE`, `(`, `0`, `)`, and the function gets no arguments. Chains whose functions take no arguments work (`Numbers|$FN_AGGR_MAX + 1`). Fix: in the property branch, once a `|` segment starts with `$`, read balanced parentheses the way the `$` branch does.
- [x] **Implement decision 016: every function with a subject accepts the piped form** (decided and implemented 2026-11-24; the metadata step is deferred to Phase 4). The piped value is the first argument: `Price|$FN_MATH_ROUND(2)` ≡ `$FN_MATH_ROUND(Price, 2)`. The static form stays where it exists, and dependent functions don't gain one. It doesn't depend on typed function arguments. Do it before the date part functions, so they are written in the new form from the start. To do:
  - [x] Pass "piped" (not the first part of the chain) from the chain loops in both implicit operators (`PropertySelector.cs`) through `SelectorRegistry.TryResolveGeneric`/`TryResolveNonGeneric` to the function selector (016.6) (2026-11-24). Both function bases expose `IsPiped`, which the registry sets right after creating the selector through an internal `IPipeableFunctionSelector`. Nothing reads it yet, so behaviour is unchanged. Arguments and arithmetic operands are chains of their own, so a function that starts one is not piped. Tests: 14 in `PipedFlagTests`, through both forms (head, piped, several piped segments, a projection, inside arguments and arithmetic operands). Note for the next step: the flag is set **after** the constructor, which is where overloads are matched by count. So the placeholder argument 0 should be added by the registry, before construction, for functions that accept the piped form. That needs a per-function marker the registry can read, e.g. a property on `SelectorTokenAttribute`.
  - [x] Give a piped function a placeholder argument 0 that stands for the piped value, so the existing overloads match by count unchanged (016.6) (2026-11-24). A function opts in with `[SelectorToken(…, PipedSubject = true)]` (renamed to `Piped = PipedForm.FirstArgument` in the rejection step). The registry reads the flag once per selector type, with the cached factories. When the function is piped, the registry inserts an internal `PipedValueSelector` in front of the parsed arguments before it creates the selector. The placeholder has an empty `PlainValue`, so `CreateMemberAccess` resolves it to the piped value. In the generic form it declares the piped type, so a function whose declared type is `Parameters[0].Type` gets it right away (016.8 still needs checking per function). The function formatter skips the placeholder, so `ToString()` writes `A|$FN_X(5)`, not `A|$FN_X(, 5)`. External selectors default to `false`, which is today's behaviour. No built-in function is marked yet (that is the "gain the piped form" step), so behaviour is unchanged. Tests: 11 in `PipedSubjectTests`, using a marked `$FN_TESTPIPE_SUM` selector registered from the test project: both forms evaluate, the piped and static forms build the same expression, the placeholder is present only when piped, it carries the piped type in the generic form, an unmarked function gets none, and `ToString()` round-trips. At that point the other arguments of a piped function still resolved against the piped value, so these tests use literals for them (fixed by the next step).
  - [x] Resolve the other arguments against the scope root in both forms (016.5, 016.7 as revised) (2026-11-24). A new `ExpressionUtils.ResolveArgument` turns the placeholder into the piped value and resolves every other argument against `FindRootParameter(target)`. The static math, date and string helpers use it at their 8 argument sites. The overload signature and the function files are unchanged (016.7 records why the plan changed). Behaviour change, as decided: a static function chained after `|` used to resolve its arguments against the piped value, and now resolves them against the root. Nothing in either test suite relied on the old behaviour.
    - **Bug found and fixed on the way: `FindRootParameter` lost the root behind a binary node or a call whose first argument is a constant.** It walked only the first operand and stopped at any `BinaryExpression`, so a function chained after `COALESCE` (which builds `??`) looked up its arguments on the piped value. `Nickname|$FN_COALESCE("x")|$FN_STR_CONTAINS(Name)` failed with "'Name' is not a member of type 'System.String'" (confirmed on the code before this change). It now recurses: a member's object, a call's object and then each argument in order, a unary's operand, a binary's left and then right side, and an array's elements. A lambda still ends the walk, so an inner lambda's parameter (`Select(x => …)`) is never taken for the root.
    - Tests: in `PipedSubjectTests`, property arguments in the piped form (`Inner.A|$FN_TESTPIPE_SUM(B)`, `A|$FN_TESTPIPE_SUM(Inner.A)`), a piped function after another (`…|$FN_TESTPIPE_SUM(B)|$FN_TESTPIPE_SUM(A)`) and after one whose first argument is a literal; the subject given twice (`Inner|$FN_TESTPIPE_SUM(A, B)`) is rejected; and `MATH_MAX`, `STR_CONCAT` and `DT_ADDDAYS` chained after `Inner|` read the root's properties, not `Inner`'s. In `ExpressionUtilsTests`, `FindRootParameter` finds the root under eight selector shapes through both forms, ignores an inner lambda's parameter, and a function after `COALESCE` reads the root. 17 new tests in all.
  - [x] Gain the piped form: all of `MATH_*`, `STR_CONCAT`, `STR_COMPARE`, `STR_ISNULLOREMPTY`, `STR_ISNULLORWHITESPACE`, `DT_ADD*` (016.2) (2026-11-24). All 30 functions are marked `PipedSubject = true` (now `Piped = PipedForm.FirstArgument`), in both forms (60 attributes). Nothing in `src`, `tests` or `lab` chained one of them after `|` before, so nothing that worked stops working. A function chained after `|` that also names its subject as an argument (`Inner|$FN_MATH_MAX(A, 1)`) now has one argument too many and is rejected (with a message that explains the piped rule since the rejection step). Tests: 56 in `PipedFormTests`, through both selector forms. 43 pairs check that each piped form builds the same expression as its static form and gives the same value: every unary `MATH_*`, the functions with arguments (literals and root properties, after a nested path, every `DT_ADD*`, `DateOnly` and `DateTimeOffset` subjects), and piped forms in context (after `TRIM`, an aggregate and `COALESCE`, inside arithmetic, two piped functions in a row, inside a `COALESCE` argument). There are also expected values, subject types kept for `DateOnly`/`DateTimeOffset`, the subject repeated as an argument rejected, and `ToString()` keeping the piped form. A side benefit: in the generic form, `Quantity|$FN_MATH_MIN(Digits)` works, while its static form still fails with "No valid numeric types found" (see "Typed function arguments"), because the placeholder carries the piped type.
  - [x] Reject the piped form with an error that shows the static form: `DT_NOW`, `DT_UTCNOW`, `DT_TODAY`, `DT_DATETIME`, `DT_DATEONLY`, `DT_TIMEONLY`, `STR_JOIN` (016.3) (2026-11-24). **These were silently wrong before, not failing:** `Created|$FN_DT_NOW` gave `DateTime.Now`, `Name|$FN_DT_DATETIME("2024-01-01")` gave the constant, and `Name|$FN_STR_JOIN(",", "x")` gave `"x"`. In each case the piped value was dropped (checked through both forms). What changed:
    - `SelectorTokenAttribute.PipedSubject` (bool) became `Piped`, a `PipedForm` enum: `Target` (the default: the piped value is the target, as for every dependent function), `FirstArgument` (the 30 functions marked in the step above) and `Rejected` (these 7). There is also an optional `PipedHint`, a sentence added to the rejection message. `STR_JOIN` uses it to say that its first argument is the separator and that the piped value goes among the values.
    - The chain loops pass the text of the chain so far (`pipedText`) instead of a bool, so messages can quote it. The registry rejects when the selector is parsed: "$FN_DT_NOW takes no piped value, but 'Created' is piped into it. Write it at the start of a chain: '$FN_DT_NOW'." Both paths share one check (`ApplyPipedForm`).
    - **The argument-count error was garbled**: it interpolated a LINQ query, so it read "…expects System.Linq.Enumerable+ListSelectIterator`2[…] parameters". It now says what was written: "$FN_MATH_ROUND can't be called with 3 arguments: '$FN_MATH_ROUND(1, 2, 3)'." In the piped form it explains the rule: "$FN_MATH_MAX can't be called with 2 arguments besides the piped value: 'Inner|$FN_MATH_MAX(A, 1)'. The piped value is its first argument, so 'Inner|$FN_MATH_MAX(…)' means '$FN_MATH_MAX(Inner, …)'." The placeholder carries the piped text for this. The message can't list the counts a function accepts: each `InitializeOverloads` only adds the overload for the count it was given, so on a mismatch the list is empty. That would come with type-aware overload resolution.
    - Exceptions stay `ArgumentException`, like the count error, until `SelectorParseException`.
    - Tests: 22 in `PipedRejectionTests`, through both forms: each of the 7 rejected when piped (also after a longer chain, `Name|$FN_STR_TRIM|$FN_DT_NOW`), with the exact message; each still works at the start of a chain; the `STR_JOIN` hint; the piped count message; and four static count messages, including a dependent function given an argument it doesn't take.
  - [x] Declare the type from the piped type in the generic form (016.8) (2026-11-24). `Created|$FN_DT_ADDDAYS(3)` declares `DateOnly` on a `DateOnly` and `DateTimeOffset` on a `DateTimeOffset`. The placeholder already carried the piped type. A test over every piped case in `PipedFormTests` (declared type = built type) found that the date and string functions and most math functions were right, but six math functions weren't:
    - **`ROUND`, `CEILING`, `FLOOR`, `TRUNCATE` declared the subject's type, and `MAX`/`MIN` the wider argument type, but all six always built through `Math`'s `double` overload.** So `Quantity|$FN_MATH_MAX(10)` declared `int` and built `double`. The static form had the same mismatch whenever a literal typed it (two `MathSelectorTests` pinned it as "known mismatch"). It's the same pattern as the aggregate bug earlier in Phase 3: one fixed `MethodInfo` per function.
    - Fixed: the six now pick the `Math` overload for the operand type (`ForOperandType` in `ArithmeticSelectors/Implementations.cs`, cached). It swaps the `double` parameters of the existing overload for the operand's type, so you get `Max(int, int)` and `Max(long, long)`, and it falls back to `double` when `Math` has no such overload (`Ceiling(int)`, `Round(float)`). For `MAX`/`MIN` the operand type is the wider of the two arguments. The declared type is the chosen overload's return type (`MathResultType`), so it can't drift from what's built. With no known argument type it is `null` instead of throwing, which also fixes the `MATH_MAX`/`MATH_MIN` parse failure under "Typed function arguments". The other math functions only have `double` overloads, except `Sign`, which already declared `int`.
    - **Decimals deliberately stay on `double`** (decided 2026-11-24). `Math.Round/Ceiling/Floor/Truncate` over `decimal` don't translate on EF's SQLite provider, while the old `double` path did (`round(CAST("p"."Price" AS REAL))`, checked against the code before this step). So a decimal subject declares and builds `double`, as before. See "Decimal math precision" below. **Superseded 2026-11-25 by decision 024** for `ROUND`/`CEILING`/`FLOOR`/`TRUNCATE`.
    - Tests: in `PipedFormTests`, the declared type matches the built type for 50 piped cases, values keep the operand type (`int` for `MAX`/`MIN`, `double` for decimals and for `ROUND` on an `int`), and a pin of the decimal precision loss (`Math.Round(0.5015m, 3)` is 0.502, but 0.501 through `double`). The two "known mismatch" `MathSelectorTests` were rewritten to the corrected behaviour, plus `MAX(2, 5L)` → `long`. On SQLite, 11 in `MathFunctionFilterTests`: decimal `ROUND`/`CEILING`/`FLOOR`/`TRUNCATE` in both forms, integer `MAX`/`MIN`, and an integer `MAX` whose SQL has no `REAL` cast. SQLite rounds halves away from zero and .NET rounds to even, so the `double` `ROUND` test avoids a .5 value; that difference is a provider fact, not something the library controls.
    - Not fixed here, found on the way: **arithmetic always declares `double`.** `ArithmeticOperationSelector.SelectorType` is fixed to `double`, but `Price * 3` builds `decimal` and `Quantity + 1` builds `int`, and this predates 016. Fixed afterwards; see "Arithmetic declares double" below, which also corrected `MAX`/`MIN` with a property argument (they declared a type from the known arguments only).
  - [x] `ToString()` writes the form that was parsed (016.9). Add piped cases to `SelectorToStringTests` (2026-11-24). No code change was needed: the function formatter already skipped the placeholder (since the placeholder step), so the piped form prints as written and the static form stays static. A piped function's `PlainValue` still contains the placeholder's empty slot (`$FN_MATH_ROUND(,2)`), but nothing outside the formatter reads a function's `PlainValue`. Tests: 37 new cases in `SelectorToStringTests`, all passing on the first run. They cover canonical text through both forms (13 selectors: unary and with arguments, after a nested path, chains, `DT_ADD*` with a negative literal, inside arithmetic and a group, a piped function as a `COALESCE` argument and the other way round, and the static form unchanged); normalization of spacing, empty parentheses and redundant parentheses; reparsing giving the same value and text; and `ToGeneric` keeping the piped form.
  - [x] ~~Show the piped form in `SelectorsMetaDataTree` for every function that accepts it (016.10).~~ **Deferred (2026-11-24)** to Phase 4, "Function metadata for UIs". The metadata tree has no functions at all: `PropertiesExplorer<T>` walks only the properties of `T`, so there was nothing to add the piped form to. 016.10 assumed otherwise. **Done 2026-11-26 (decision 035):** `FunctionCatalog.After(type)` lists every function that accepts a piped value of that type, with the arguments left to write.
  - [x] Tests: each function in both forms, generic and non-generic, checking both forms build the same expression; a piped function mid-chain (`Details.Price|$FN_MATH_ROUND(2)`) and inside arithmetic (`Price|$FN_MATH_ROUND(2) * 3`); each rejection; and a few on SQLite (`ToQueryString()` for a piped `MATH_ROUND` and `DT_ADDDAYS`) (2026-11-24). The in-memory part was done step by step (`PipedFormTests`, `PipedRejectionTests`, `PipedSubjectTests`, `PipedFlagTests`, `SelectorToStringTests`). On SQLite, 19 in `PipedFormFilterTests`: 9 piped/static pairs (math with a literal and with a root property, `DT_ADDDAYS` with a literal and with a root property, `DT_ADDMONTHS` on a `DateOnly`, `STR_CONCAT`, `STR_ISNULLOREMPTY`, and `MATH_MAX` after an aggregate and `COALESCE`) give the same rows and the same SQL (`ToQueryString()`), plus ordering by `CreatedAt|$FN_DT_ADDDAYS(Quantity)`. All passed on the first run. Step 6 added `MathFunctionFilterTests` (11 more on SQLite).
  - [x] Document it in `property-selectors.md`: the rule, which functions accept which form, and that arguments resolve against the root (2026-11-24). New section "Piped and static forms": the rule, a table of which functions accept which form, examples, symmetric functions, the repeated-subject and rejection messages, declared types, and the limit when a chain doesn't start at a property. Also updated: Quick look, the Grammar's function row, "Math result types" (overload by operand type, decimals through `double`, SQL vs .NET rounding), `ToString()` keeping the form, the `PipedForm` attribute under "Extending: custom functions", and a note that the metadata tree lists only properties.
- [x] **Arithmetic declares `double` whatever it builds** (found 2026-11-24, fixed 2026-11-24). `ArithmeticOperationSelector<T>.SelectorType` returned `typeof(double)`, but the operands are only widened to their common type, so `Price * 3` builds `decimal` and `Quantity + 1` builds `int`. Anything that trusts the declared type (a function chained after the arithmetic in the generic form) saw the wrong type; the mapper's 010.9 check reads the built expression, so it was unaffected.
  - Fixed: both forms share one rule, `ArithmeticUtils.DeclaredType`, which mirrors the builder. A binary operation declares the wider type of its operands (nullable if either is); negation declares its operand's type; `null` when an operand type is unknown or not numeric, so a non-numeric operand still fails when the expression is built, not earlier. The non-generic form now declares a type when its operands are typed literals (`2 + 3` → `int`). The base constructor reads `SelectorType` before the parser sets the operands, so the rule tolerates null operands, and the generic record overrides `InitSelectorTypeToApply` (it used to look up `$ARITH_OPERATION` as a property, which the hard-coded `double` had been skipping).
  - **Bug found on the way, in step 6's `MAX`/`MIN` fix:** `MathResultType` widened only the argument types it knew, so `Quantity|$FN_MATH_MAX(Views)` declared `int` while `Views` turned out `long` at build time. It now declares `null` unless every operand type is known. `$FN_MATH_MAX(Amount, 5.0)` used to declare `double`, correct only because `double` happened to be wider; it now declares `null` until built.
  - Tests: in `ArithmeticOperationSelectorTests`, 17 expressions declare the type they build (`int`, `long`, `decimal`, `double`, nullable, negation, groups, after an aggregate, a string length and piped math), no type when an operand's is unknown, literal types in the non-generic form, and a non-numeric operand still failing when built. The old "declares double" test was rewritten. `PipedFormTests` takes its arithmetic cases back into the declared-type check, and lists the two `MAX`/`MIN` cases with property arguments as unknown until built.
- [x] **Decimal math precision** (found 2026-11-24; decided and fixed 2026-11-25 for the four rounding functions, **decision 024**; `MAX`/`MIN` follow-up below). `ROUND`, `CEILING`, `FLOOR`, `TRUNCATE`, `MAX` and `MIN` over `decimal` go through `double`, in memory and in SQL (`CAST(… AS REAL)` on SQLite, `float` elsewhere). For money that loses precision: `Math.Round(0.5015m, 3)` is 0.502, but through `double` it's 0.501. The `decimal` overloads are exact and translate on SQL Server and PostgreSQL, but not on EF's SQLite provider, and the core can't see the provider (006). Options: an opt-in setting (global, or per call through QueryShaper) that selects the `decimal` overloads; or provider-specific handling in `Steverzag.QueryShaper.EntityFrameworkCore`. Decide with the Phase 4 configuration approach (D4).
  - **Provider check (2026-11-25, EF Core 9.0.10, Npgsql 9.0.4, through `ToQueryString()` plus real SQLite queries).** The "translate on SQL Server and PostgreSQL" claim above was only partly right, and the `double` path has gaps of its own:

    | | SQL Server (default) | SQL Server (compat 160) | PostgreSQL | SQLite |
    |---|---|---|---|---|
    | `ROUND`/`CEILING`/`FLOOR`/`TRUNCATE`, `decimal` | ✅ exact | ✅ exact | ✅ exact | ❌ not translated |
    | the same, `double` (today) | ✅ | ✅ | ✅ except **`Round(x, digits)` ❌ not translated** | ✅ |
    | `MAX`/`MIN`, `decimal` | ❌ not translated | ✅ `GREATEST`/`LEAST` | ✅ | ⚠️ **silently wrong**: compares as TEXT, `max(9, 10)` returns 9 |
    | `MAX`/`MIN`, `double` (today) | ❌ not translated | ✅ | ✅ | ✅ |

    - So today `Price|$FN_MATH_ROUND(2)` on a `decimal` **fails on PostgreSQL**, and `MATH_MAX`/`MATH_MIN` fail on SQL Server below compatibility level 160 (SQL Server 2022) whatever the type.
    - Switching `MAX`/`MIN` to `decimal` without a SQLite fallback would give wrong results on SQLite with no error. Switching `ROUND` & co. would make them fail on SQLite, including the existing SQLite tests.
    - Precision: only the four rounding functions do arithmetic, so they're where values come out wrong (0.5015 → 0.501). `MAX`/`MIN` only pick an operand, so going through `double` loses digits only past about 15 significant digits. What they get wrong in practice is the declared type (`double`, not `decimal`).
  - Fixed (2026-11-25, decision 024): `ROUND`, `CEILING`, `FLOOR` and `TRUNCATE` on a `decimal` use the exact `decimal` overloads and declare `decimal`. `ForOperandType` lets those five `Math` overloads (`Round` has two) pick `decimal`; there's no new signature-table row. `MAX`/`MIN` stay on `double`. Checked through QueryShaper: SQL Server emits `ROUND([p].[Price], 2)`, and PostgreSQL `round(p."Price", 2)`, which fixes the PostgreSQL failure. For SQLite, `Steverzag.QueryShaper.EntityFrameworkCore` adds an opt-in `UseDecimalMathAsDouble()`. It's an `IQueryExpressionInterceptor` that rewrites the calls to `(decimal)Math.X((double)…)` before EF compiles the query (`CAST(round(CAST(… AS REAL), 2) AS TEXT)`). Equality, parameters and `<`/`>` (through EF's `ef_compare`) were verified on a real SQLite database. The SQLite test fixture registers it.
  - Tests: in `PipedFormTests`, the four functions keep `decimal` (values and types), `DecimalRounding_IsExact` (0.5015 → 0.502 in both forms) and `DecimalMaxAndMin_StayOnDouble`; `MathSelectorTests` `CEILING(2.1m)` → `3m`. These replace three tests that pinned `double`. 10 in `DecimalMathFallbackTests` on SQLite: the SQL for each function with the fallback, a "could not be translated" failure without it, numeric `<`/`>` comparisons, and double math and `MAX` left alone.
- [x] **`MAX`/`MIN` over `decimal`, and on SQL Server before 2022** (found 2026-11-25 by the provider check above; decided and fixed 2026-11-25, **decision 025**). `MATH_MAX`/`MATH_MIN` don't translate on SQL Server below compatibility level 160, whatever the operand type, because EF only maps `Math.Max`/`Min` to `GREATEST`/`LEAST` from SQL Server 2022 on. Options: document "SQL Server 2022+"; or build `CASE WHEN a >= b THEN a ELSE b END` (a conditional expression, which every provider translates) instead of calling `Math.Max`. Over `decimal` they still go through `double` and declare `double`, because SQLite's `decimal` version compares as text. The conditional form would fix both: exact `decimal` everywhere, including SQLite, where `ef_compare` handles the comparison. Check that before deciding.
  - Checked (2026-11-25): `CASE WHEN` translates on SQL Server at the default level, on PostgreSQL and on SQLite. On real SQLite data `decimal` is exact (max(9, 10) = 10, max(0.5015, 0.5014) = 0.5015). It showed one more thing: a plain conditional handles `null` unevenly (max(null, 5) = 5, but max(5, null) = null). Decided: nulls are ignored, like `GREATEST` on SQL Server/PostgreSQL and like `AGGR_MAX`.
  - Fixed: `MAX`/`MIN` are built by `Implementations.CreateMaxOrMin` as a conditional over the operands widened to their common type, with null checks only for a nullable operand. The type comes from `MaxMinResultType`, which is nullable only when both operands are. `Math.Max`/`Min` are no longer called (`MathMaxMethodInfo`/`MathMinMethodInfo` removed). Checked through QueryShaper: SQL Server and PostgreSQL emit a single `CASE WHEN … IS NULL THEN … WHEN a >= b THEN a ELSE b END`.
  - **Bug found on the way:** `ExpressionUtils.FindRootParameter` didn't look inside a `ConditionalExpression`. So a function chained after a lifted date part (`Deleted.Year|$FN_MATH_MAX(Quantity)`, where `Deleted.Year` builds `x.Deleted == null ? null : …`) looked its property argument up on `int?` and failed. It now walks the test and both branches.
  - Tests: 28 in `MathMaxMinTests` (types for 12 forms, declared = built; values in both forms; exact decimals; nulls in either position and both). 5 in `MathMaxMinFilterTests` on SQLite (numeric decimal comparison, the exact `ef_compare` SQL, nulls ignored, null only when both are). `Deleted.Year|$FN_MATH_MAX(Quantity)` in `PipedSegmentTests` (failed without the `FindRootParameter` fix). Updated `PipedFormTests` (`MAX` on a `decimal` is `decimal`) and the SQLite fallback test (it leaves `MAX` alone).
  - Cost, documented: each operand appears twice in the SQL (three times when nullable). That's free for columns, but a subquery operand (`Reviews|$FN_AGGR_COUNT`) may be computed more than once per row.
- [x] **Type-aware overload resolution** (decided and implemented 2026-11-25, **decision 019**). Every built-in function declares its overloads up front in a signature table (`FunctionSignature`: parameter constraints, a target constraint, an optional variadic tail, a result-type rule and a behaviour), shared by the generic and non-generic records. A resolver in the function base picks the overload: by count, then by constraints, with a C#-like tie rule (exact beats implicit beats any; a remaining tie is an error that names the candidates). It runs when the selector is parsed if the argument types settle it, and otherwise when the expression is built. The type checks in the `Implementations` helpers stay as a backstop. A function without a table keeps count matching (the test project's `$FN_TESTPIPE_SUM` covers that path).
  - Behaviour changes: type errors in the generic form are reported when the selector is parsed (`InvalidOperationException`), e.g. "$FN_MATH_SQRT: argument 1 ('Name') must be a number, not a String: '$FN_MATH_SQRT(Name)'.", and a wrong target is named ("$FN_AGGR_SUM must be applied to a collection, not a String"). A non-literal argument to a date literal or `ELM_ATINDEX` is now an `InvalidOperationException` in both forms. Count errors now say which counts are accepted ("It takes 1 or 2 arguments.", "It takes 2 or more arguments.").
  - Bugs fixed on the way, each found by a declared = built check: ordering declared `IOrderedQueryable<E>` but builds `IOrderedEnumerable<E>` (four tests pinned the wrong type); generic `ELM_ATINDEX` declared the collection type, not the element; `DT_ADD*` on a nullable subject declared `DateTime?` but builds `DateTime`.
  - Removed: the per-function `InitializeOverloads`/`SelectorType`/`InitSelectorTypeToApply` overrides (now from the table), the throwing overrides in `ElementFunctionSelector`/`OrderingFunctionSelector` (now abstract), and the unused public `IEnumerableFunctionSelector<T>`. `InitializeOverloads` is virtual with an empty default, so legacy selectors still compile.
  - Tests: 42 in `SignatureResolutionTests`, using two test-only functions with same-count overloads (`$FN_TESTSIG_PICK`: `int` / number / string / any; `$FN_TESTSIG_AMBIG`: `long` / `double`). They cover the pick in both forms (properties, literals, nullable, function and arithmetic arguments), parse-time vs build-time resolution, ambiguity and no-match messages (also at build time), target and piped-value messages, count messages with accepted counts (variadic and piped), declared = built for every collection function and the nullable `DT_ADD` subject, and one table shared by both forms. Thirteen existing tests were rewritten to the new messages or parse-time errors.
- [x] Implement `$FN_AGGR_COUNTDISTINCT`, and either finish or delete `SyntheticFunction` (2026-11-25, decision 020). `COUNTDISTINCT` counts distinct non-null values (`Where(e => e != null).Distinct().Count()` for nullable elements), because EF translates a grouped `Distinct().Count()` to `COUNT(DISTINCT x)`, which skips `NULL`. Plain .NET semantics would have given 2 in memory and 1 on SQLite for `[null, 200]`. Tests cover both forms, nullable values and references, and SQLite per row and per group. `SyntheticFunction` (an empty, unused stub) and its `SyntheticFuncions` folder are deleted.
- [x] Clear error messages that give the position and token for invalid selectors (a `SelectorParseException`). This includes the non-generic path: an unknown property there surfaces as `Expression.PropertyOrField`'s `ArgumentException` ("'Missing' is not a member of type …"), while the generic path says the property "was not found" (`InvalidOperationException`). The two should agree. Done 2026-11-25 (decision 021). `SelectorParseException : ArgumentException` carries `Detail`, `Selector`, `Position` and `Token`, and every parse-time error is one, with positions shifted through chains, nested arguments and arithmetic. The non-generic unknown property, found when the expression is built, now has the generic form's message. Also fixed, all previously accepted without an error: leftover arithmetic operands (`A * 2 3`), unterminated strings, empty chain parts (`A||B`), empty arguments (`f(a,,b)`) and text after a function's `)`. The arithmetic tokenizer and parser no longer throw a bare `Exception`. New `SelectorParseExceptionTests` (21 tests); 13 test names and about 85 assertions were updated to the new type, and exact-message checks compare `Detail`.
  - [ ] (Optional follow-up) Build-time errors other than an unknown property, which only the non-generic form can hit (a type mismatch on an untyped argument, an ambiguous call resolved at build time), are still `InvalidOperationException`. Converting them would give QueryShaper a single type to catch at build time as well.
  - [x] (Optional follow-up) **Build-time positions in the non-generic form are relative to the segment** (found 2026-11-25, decision 022).
    **Done 2026-12-08** for the unknown property: each non-generic path is shifted to the whole text at every point
    where the parser shifts a parse-time error (a chain part, a function argument, an arithmetic operand), and its
    build error is reported there. QueryShaper's 400s were already right (it parses in the generic form once the type is
    known), so this helps direct callers of the non-generic form. Still relative: a non-numeric operand and a
    function's type mismatch found at build time. Tests: 14 in `SelectorParseExceptionTests`; 7 rows that pinned the old
    positions now expect the generic form's (`CaseSensitivePropertyTests`, `PropertyNameEscapeTests`,
    `LiteralPipeTests`, `PipedSegmentTests`); 2 regression rows in QueryShaper's `SelectorErrorPathTests`. Changelog
    `[Unreleased]`. `(PropertySelector)"Created|$FN_DT_ADDDAYS(3)|Missing"` reports `Missing` at position 0 in `'Missing'`. The generic form reports position 26 in the whole selector. The detail ("Property 'Missing' was not found on type 'DateTime'") is the same in both. Cause: a part doesn't know its offset in the chain or the chain's text once parsing is done (021.4). Fix: record each part's offset when the chain is split, and have `ExpressionUtils.CreateMemberAccess` shift a part's `SelectorParseException` into the whole selector as it walks the chain (`Within`). QueryShaper, which uses the non-generic form, would then point a client at the exact spot. `PipedSegmentTests.AnUnknownMember_IsLookedUpOnThePipedType` checks the position only in the generic form for now; extend it once this is fixed.
- [x] (Optional) Unify the duplicated generic/non-generic record hierarchies (2026-12-02, decision 078). Built-in functions are now static classes with a table, registered from `BuiltInFunctions.All` through the `TableFunctionSelector` pair, and the six literal types are one `LiteralSelector` pair; about 140 records removed, no public change. Making every segment non-generic was considered and not done: the generic head has to be a `PropertySelector<T>`, so it would break the public shape. Arithmetic stays a pair.
- [x] **`ToString()` returns selector text that parses back** (fixed 2026-11-24). `PropertySelector.ToString()` is now `sealed`, so derived records no longer replace it with the compiler-generated dump (`PropertySelector { PlainValue = … }`). Each segment formats itself through a `SegmentToString()` hook. Sealing alone wasn't enough, because two kinds of segment couldn't rebuild their text from `PlainValue`. **Function arguments** were written from each argument's `PlainValue`, which drops everything after its first segment (`First|$FN_COALESCE(Numbers|$FN_AGGR_MAX)` came out as `…$FN_COALESCE(Numbers)`), and **arithmetic** stores only the `$FN_ARITH_OPERATION` placeholder. Arithmetic is now rebuilt from its operand tree, with only the parentheses that precedence and associativity need. Strings are quoted, and non-negative ints and bools are written bare. The rules are in `property-selectors.md` ("Back to text"). Also fixed: `ToGeneric<T>()` passed the text to the `PropertySelector<T>(string)` constructor, which reads it as a single property path, so any chain or function failed. It now parses the text. `OrderParameters<T>` stores the full text in the base `OrderBy`, and `TypedParameters_BaseStringIsTheFullSelector` is no longer skipped. Tests: 69 in `SelectorToStringTests`, through both forms (canonical text unchanged, equivalent text normalized, reparsing gives the same value and text, and `ToGeneric`).
- [x] **Implement decision 017: plain literals, `$VAL_*:` removed** (decided and implemented 2026-11-24). It came from two findings made while fixing `ToString()`. First, a `$VAL_*:` literal inside arithmetic only parses as the last token: its value runs to the end of the text, so `$VAL_INT:10 - A` and `-(A - $VAL_INT:10) / 2` fail with a `FormatException` (`'10 - A'`). Second, bare numbers parse with the **current culture**, so `A * 1.5` means `A * 15` on an es-ES machine. To do:
  - [x] Bare numbers read with the invariant culture: `int`, with `long` when the value doesn't fit, and `double` when it has a `.` or an exponent. Suffixes `L` and `m`, with new `long` and `decimal` value selectors.
  - [x] A minus sign in front of a number becomes a negative literal, so `A * -2` holds the int `-2` (in the tokenizer's `SanitizeNegations`).
  - [x] A doubled quote inside a string literal (`"say ""hi"""`).
  - [x] `$FN_DT_DATETIME("…")`, `$FN_DT_DATEONLY("…")` and `$FN_DT_TIMEONLY("…")`, each taking one string literal that is checked when the selector is parsed.
  - [x] Remove `$VAL_*:`, `ValueStart`, `ValuePrefix`, `SpecifierStart` and the unused specifier branch in the non-generic parser. Rewrite the tests that pin the `$VAL_` forms.
  - [x] `ToString()` writes the new forms. Add the doubles, dates and negative literals inside arithmetic to `SelectorToStringTests.ReparsingTheText_GivesTheSameValue`.
  - [x] A public literal formatter for callers that build selectors in code (017.8), used by `ToString()` as well.
  - [x] Update `property-selectors.md` (Quick look, Grammar, "Back to text") and the coalesce examples that use `$VAL_DATETIME:`.
- [ ] **Grow the date/time function catalog** (goal set 2026-11-24, decision 017.9). The aim is to cover most of what callers do with dates in .NET. It isn't a gate for `0.1.0-preview`; each function is added with tests through both forms and on SQLite.
  - [x] Constructors `DT_DATETIME`, `DT_DATEONLY`, `DT_TIMEONLY` (part of 017, above).
  - [x] Current time: `DT_NOW`, `DT_UTCNOW`, `DT_TODAY`.
  - [x] Add: `DT_ADDYEARS` … `DT_ADDMILLISECONDS` (they gain the piped form with 016).
  - [x] ~~Parts as functions (`DT_YEAR` … `DT_DAYOFYEAR`)~~ and ~~`DT_DATE`, `DT_TIMEOFDAY`~~. **Dropped (2026-11-25): plain member access already covers them.** `Created.Year`, `Created.DayOfWeek`, `Created.Date`, `Created.TimeOfDay`, `ReleaseDate.Month` and `OpensAt.Hour` are ordinary property paths: the generic form resolves them with `GetProperty` and the non-generic form with `Expression.PropertyOrField`, so both declare and build the right type. A function would add nothing EF doesn't already translate. Pinned by `DateSelectorTests` ("Parts through member access", both forms) and `QueryShaper.Tests/Filtering/DatePartFilterTests` (SQLite). What member access does **not** cover is listed in the three items below.
  - [x] **Parts of a nullable date** (found and fixed 2026-11-25). `Deleted.Year` on a `DateTime?` used to fail with "Property 'Year' was not found on type 'Nullable`1'", and the workaround `Deleted.Value.Year` declared `int` and threw on a null in memory. The path resolver now lifts: when a member isn't on `Nullable<T>`, it's read from `T`, and the result becomes nullable (`x.Deleted == null ? null : (int?)x.Deleted.Value.Year`). Both forms do this (`ExpressionUtils.CreateMemberAccessRec` builds it, and `TypesExtensions.GetPropertyType` declares the lifted type), for any nullable struct, not just dates. A lift carries through the rest of the path (`Deleted.Date.Year` → `int?`) and through collections (`Items.Deleted.Year` → a collection of `int?`). `Value` and `HasValue` aren't lifted. An unknown member on a nullable now names the underlying type in the error (`DateTime`, not `Nullable`1`) in both forms. Tests: `DateSelectorTests` (lifted parts in both forms with a value and with null, the built null check, members that aren't lifted, collections) and `DatePartFilterTests` on SQLite (`Equals`, `NotEquals` and `IsEmpty`/`IsNotEmpty` on `DeletedAt` and `DiscontinuedOn` parts). Documented in `property-selectors.md` (Grammar → Property path).
  - [x] **A member after a function: the two forms disagree** (found 2026-11-25; decided and fixed 2026-11-25, **decision 022**). `CreatedAt|$FN_DT_ADDDAYS(3)|Year` built `x.CreatedAt.AddDays(3).Year` in the non-generic form, but the generic form looked `Year` up on the root type and failed with "Property 'Year' was not found on type 'Item'". The scope turned out to be wider: the generic form created **every** property part after a pipe as `PropertySelector<T>`, so `Address|City`, `Name|$FN_STR_TRIM|Length` and `Phones|$FN_ELM_FIRST|Number` failed too. That has been true since the generic form was added (`5e831bb`). `Phones|Number` failed in both forms.
    - Decided: `.` navigates inside one property selector, and `|` separates two selectors. The selector after a pipe resolves against the piped value's type exactly as if that type were the root. So `Address|City` ≡ `Address.City` and `Phones|Number` ≡ `Phones.Number` (both allowed, `.` preferred). `.` after a function is rejected with the piped form in the message.
    - Fixed: the generic chain loop creates a property part as `PropertySelector<TPiped>` (`PropertySelectorUtils.CreatePropertySegment`, with a delegate cached per type, untyped when the piped type is unknown). `ExpressionUtils.CreateMemberAccessRec` projects when a part starts on a collection that doesn't have the member, the same way it already did for groupings. `.` after `)` or after a function name gives "A member can't follow a function with '.'. Write it after a pipe: '$FN_ELM_FIRST|Number'."
    - Tests: 57 in `PipedSegmentTests` (38 failed on the old code). Both forms, with declared = built type and values for 18 chains: navigation, date parts after `DT_ADDDAYS`/`COALESCE`, lifted `Deleted|Year`, string members after `TRIM`/`COALESCE`, element members after `ELM_FIRST`/`ELM_LAST`/`ORDER_DESC`, a collection piped into a property, chains inside arithmetic and as a function argument. Also piped = dotted builds, `ToString()`, `$FN_DT_NOW|Year`, and the three rejections. 5 in `PipedSegmentFilterTests` on SQLite (filters, plus `ToQueryString()` for `CreatedAt|$FN_DT_ADDDAYS(30)|Month`). Two tests that pinned the old behaviour were rewritten (`ElementSelectorTests`, `SelectorParseExceptionTests`).
  - [x] **An arithmetic group can't be piped** (found 2026-11-25 while fixing the item above; decided and implemented 2026-11-25, **decision 026**). `(Age + 1)|$FN_MATH_ROUND` fails in both forms: the `(Age + 1)` part is read as a property name. Decided: a parenthesized group is a primary that can start a chain, so `(Age + 1)|$FN_MATH_ROUND` ≡ `$FN_MATH_ROUND(Age + 1)`. `|` keeps binding tighter than arithmetic (`A + B|$FN_X` stays `A + (B|$FN_X)`). 
    - Fixed: the analyzer sends a selector that starts with `(` to the arithmetic parser, and rejects a group after a `|` ("A group can only start a selector, not follow '|'."). The tokenizer emits a pipe token only right after `)`, so `|` after a plain operand inside arithmetic is still "Unexpected character '|'". After a group, the parser appends the tail through the same chain loop as a plain selector (`PropertySelector.Chain` / `PropertySelector<T>.Chain`, factored out of the implicit operators), so the tail resolves against the group's type (022). An arithmetic segment with a child prints in parentheses, so `ToString()` round-trips.
    - **Also fixed:** a selector wrapped entirely in parentheses (`((Amount + 2) * 2)`) used to fall through to the property path and fail with "was not found"; a test pinned that gap, and it now asserts the value. And the tokenizer read a `$`-selector past an outer `)` (its paren depth went negative), so `($FN_MATH_MAX(Quantity, 1)) * 2` failed with "Unbalanced parentheses".
    - Tests: 66 in `GroupPipeTests`. Both forms, with declared = built type and values for 15 selectors: functions after a group, arguments resolved against the root, precedence against `+` and unary `-`, nesting, a group inside arithmetic and as a function argument, `COALESCE` after a nullable group, members after a group, whitespace around `|`. Also: the piped group builds the same tree as the static form; `ToString()` keeps the group and round-trips; errors for a group after `|`, nothing after `|`, an unknown member (with its position), and a non-numeric group.
  - [x] **`TimeOnly` parts don't translate on SQLite** (found 2026-11-25). `OpensAt.Hour` and `OpensAt.Minute` work in memory, but EF's SQLite provider can't translate them ("could not be translated"). `DateTime` and `DateOnly` parts do translate. This is a provider gap, not a selector bug; document it, and check SQL Server before promising `TimeOnly` parts. Pinned by `DatePartFilterTests.TimeOnlyPart_DoesNotTranslateOnSqlite`.
    **Folded into the pinned review below (2026-12-08).** Already handled by decision 044's member presets, found
    when folding: `ProviderMemberFilters` allows no `TimeOnly` member on SQLite, `Hour` to `Nanosecond` on SQL Server
    and `Hour` / `Minute` on PostgreSQL, and `MemberFilter.Portable` none; `query-shaper.md` documents them in the
    presets table. What's left is the same as for functions: the guard holds only when the app configures a preset.
  - [x] Convert: `DT_TODATEONLY`, `DT_TOTIMEONLY` (`DateOnly.FromDateTime`, `TimeOnly.FromDateTime`). These are static methods, so member access can't reach them and they stay functions.
    **Done 2026-12-08 (grammar 0.8), `ToDateOnly()` only:** a working name after the casts' `To…`, piped only and in
    the Conversion category, on a `DateTime` only. A probe on the three providers first: `DateOnly.FromDateTime`
    translates everywhere (filters, order, group keys, parts, nullable); `TimeOnly.FromDateTime` everywhere but SQLite;
    from a `DateTimeOffset` (its `DateTime` or `UtcDateTime`) only PostgreSQL translates. So only `ToDateOnly` from a
    `DateTime` is offered (decided 2026-12-08); `ToTimeOnly` was built and taken out, and `ToDateOnly` on a
    `DateTimeOffset` is rejected when parsed. Both wait on the review pinned below. Tests: 33 in `ToDateOnlyTests`
    (`ToTimeOnly_IsNotOffered` pins the absence), 8 per provider in `DateConversionProviderTests`.
    **Found on the way, fixed:** in the non-generic form, a cast of a nullable value couldn't be compared with null
    (`MaybeQuantity|ToLong() == null` was "is long, which is never null"): the casts declared their non-nullable result
    without knowing the piped type. They now declare none until built. 3 tests in `CastTests`.
  - [ ] 📌 **Pinned for review (2026-12-08): functions that some providers can't run.** **Design decided 2026-12-09
    (decision 096, prerelease sprint theme 2): function and operator rules on `MemberFilter`, presets in the EF
    add-on; the "only what every provider runs" rule is dropped. The proposal below is superseded where 096 differs;
    the lists of gaps stay as the presets' input.** Members, orders and filter
    conditions have a per-provider guard that turns what a database can't run into a 400 (`MemberFilter` /
    `ProviderMemberFilters`, `UnsortableTypes` / `ProviderUnsortableTypes` (045), `UnsupportedConditions` /
    `ProviderUnsupportedConditions` (071)). Functions have none: 071 left them documented. Until then, only functions
    that run on SQLite, SQL Server and PostgreSQL are added. To review:
    - **The guard.** Proposed: `QueryShaperOptions.UnsupportedFunctions`, (function, piped type) pairs, filled from
      `ProviderUnsupportedFunctions.Sqlite` and the like in the EF add-on, built from a function probe as 071's are; a
      match is a 400 at the field's path when parsed, and `Complete`, `FunctionCatalog.After` and the descriptions
      leave it out. Open: the name, pairs vs whole signatures, whether the condition selector's operators belong in it
      (below). Considered: turning EF's translation error into a 400 in the add-on (only after the query runs, no help
      for `Validate` or descriptions, and wrong-rows cases never throw).
    - **Waiting on it:** `ToTimeOnly()` from a `DateTime` (built and taken out: not on SQLite); `ToDateOnly()` /
      `ToTimeOnly()` from a `DateTimeOffset` (only PostgreSQL; also decide the local or the UTC date).
    - **Already shipped, unguarded:** on a `DateTimeOffset` (grammar 0.8 above), SQLite runs no `Add…`, comparison or
      `Min` / `Max` (a 500 when the query runs); the `Diff…` functions on some providers (065) are in the same family.
    - **Already guarded, as a model:** `TimeOnly` parts (`OpensAt.Hour`, the Phase 3 item above, folded here) are
      members, so decision 044's `ProviderMemberFilters` covers them: none on SQLite, `Hour` to `Nanosecond` on
      SQL Server, `Hour` / `Minute` on PostgreSQL. A function guard would work the same way, and would share its limit:
      with no preset configured (`MemberFilter.All`, the default), the database still throws.
    - **Wrong rows, no error:** a condition selector's `==` on a `DateTimeOffset` on SQLite compares the stored text, so
      the same instant at another offset doesn't match (`DateTimeOffsetSelectorProviderTests.Equality_WithALiteral_ComparesInstants`).
      071 guards this for filter conditions, not inside a selector.
    - **SQL Server, any date literal alone as a column** fails with `InvalidCastException` (see the `DateTimeOffset`
      item below). Fixed for table columns, group keys and union slots 2026-12-08.
  - [x] Differences between two dates (days, hours, …). Check how each provider translates them first, since the core can't use `EF.Functions` (006). The natural result type is `TimeSpan` (see below). **Done 2026-11-29 (decision 065, Shapely Shop finding 6):** `DT_DIFFDAYS`/`HOURS`/`MINUTES`/`SECONDS` return a `double`, not a `TimeSpan`, since SQL Server and SQLite translate no `TimeSpan` arithmetic; SQL Server and SQLite go through the EF add-on's `UseDateDifferenceTranslation()`.
  - [ ] `DateOnly` and `TimeOnly` support for each function where .NET has the member.
  - [x] **`DateTimeOffset` as a full member of the family** (checked 2026-11-24). What works today does so by accident: `DateTimeOffset` is in `SupportedDateTypes`, so `DT_ADD*` finds `AddDays`/`AddHours` by name and keeps the offset, and `AGGR_MIN`/`MAX` and `COALESCE` work through their generic paths. Not a single test covers it. Missing:
    - a literal, `$FN_DT_DATETIMEOFFSET("2024-03-15T10:00:00+02:00")` (round-trip format, offset kept), plus support in `SelectorLiteral.Format`, which rejects the type today;
    - ~~current time: `DT_NOW`/`DT_UTCNOW` are hardcoded to `DateTime` (`CreateDateTimeStaticAccess`), so it needs `DateTimeOffset.Now`/`UtcNow` variants;~~ done 2026-11-29 (decision 065): `DT_NOWOFFSET`, `DT_UTCNOWOFFSET`;
    - the same parts and add functions as `DateTime`, with tests.
    **Done 2026-12-08 (grammar 0.8):** `DateTimeOffset("…")`, which needs `Z` or an offset and keeps the offset;
    `SelectorLiteral.Format(DateTimeOffset)`. Parts, the `Add…` functions, `Min` / `Max`, `Coalesce`, `If` and
    comparisons now tested in both forms (79 tests in `DateTimeOffsetSelectorTests`; `Min` / `Max` give a nullable, as
    for every type). Provider check: 23 cases per provider in `DateTimeOffsetSelectorProviderTests`. SQL Server and
    PostgreSQL translate all of it; SQLite translates none of it (adds, comparisons, `Min` / `Max`), and reads an add
    in memory only as a final projection. The `Portable` member filter still allows no `DateTimeOffset` part, since
    SQLite translates none. Docs: the grammar table, the catalog, the `Add…` paragraph; changelog `[Unreleased]`.
    **Found on the way:** on SQL Server, a date literal of any type projected alone as a column
    (`DateTime("…")`, `DateOnly("…")`, `DateTimeOffset("…")`) fails with `InvalidCastException`: EF sends
    `SELECT '2000-01-01'` and can't read the text back. Inside `Coalesce` or `If` it works. Pinned by
    `DateTimeOffsetSelectorProviderTests.TheLiteralAlone_AsAColumn`.
    **Probed and fixed in QueryShaper (2026-12-08).** Wider than dates: on SQL Server every literal whose SQL is quoted
    text (`DateTime`, `DateOnly`, `TimeOnly`, `DateTimeOffset`, `TimeSpan`, `Guid`) fails as a top-level column,
    including inside a table's `object[]` row (EF sends the constant to SQL there too, even wrapped in a client method);
    as a parameter it reads back fine. PostgreSQL fails on any `DateTime` literal as a column. Parameters in
    PropertySelectors were ruled out: on PostgreSQL a `DateTimeOffset` parameter with an offset fails, and today's
    constants work in filters. Fix (decided 2026-12-08, option A): a table column, per row or grouped, that is a
    literal of a type other than a number, string or `bool` (dates, times, `TimeSpan`, `Guid`, enums; `let` variables
    too) is filled in after reading through the in-memory path, so `TableQuery.Rows` throws for such a table (Breaking).
    Tests: 17 in `ConstantColumnTests`, 5 requests per provider in `TableRequestProviderTests`. A bare
    `Select(x => <date literal>)` straight on EF is EF's behaviour and stays as pinned.
    **Constant `groupBy` keys, fixed 2026-12-08.** A date key failed on SQL Server (all date types) and PostgreSQL
    (`DateTime` without `Z`); number, string and `bool` keys worked everywhere (`"\"All\""` as a grand total). Same rule
    as the columns: a key of the option-A types is grouped by `0` in SQL and filled in after reading; an order on it is
    skipped. Tests: 7 more in `ConstantColumnTests`, 4 requests per provider in `TableRequestProviderTests`.
    **PostgreSQL union slots, settled 2026-12-08.** A slot holding a literal stays a parameter (it's filtered, grouped
    and ordered in SQL, so it can't be filled in after reading). A `DateTimeOffset` slot is sent at UTC (same instant;
    on SQL Server and SQLite it reads back at `+00:00`). A `DateTime` without `Z` is documented instead: Npgsql
    rejects it anywhere a `timestamptz` is written, filters included (pinned by
    `ConditionSelectorProviderTests.ADateTimeLiteralWithoutZ_IsRejectedByNpgsql`; EF's query cache compares `DateTime`
    values without their kind, so a plan compiled for the same instant with `Z` hides it). Tests: 3 requests and 2
    facts per provider in `UnionRequestProviderTests`.
  - [ ] **`TimeSpan` as its own sub-family** (checked 2026-11-24). Nothing supports it today. `DT_ADD*` rejects it ("The first parameter must be a date or time type"), arithmetic rejects it ("Type TimeSpan is not numeric"), and `AGGR_SUM`/`AVG` don't support it. Only `AGGR_MIN`/`MAX` work. To add: a literal (`$FN_DT_TIMESPAN("01:30:00")`, also in `SelectorLiteral.Format`), parts (`Days`, `Hours`, `Minutes`, `TotalHours`, `TotalMinutes`, …), and `TimeSpan` as the result of date differences. `CreateDateComponentAccess` in `DateSelectors/Implementations.cs` is an unused stub that the part functions can build on.
  - [x] **Decided 2026-11-25 (decision 027): function-only for `0.1.0-preview`.** Arithmetic stays numeric; date math comes from `DT_DIFF*` and a `TimeSpan` add. Allowing operators later is additive. Original item: **Decide: arithmetic on dates and durations** (`End - Start` → `TimeSpan`, `Start + Duration`, `Duration * 2`). Today arithmetic accepts only numeric operands (`GetWiderNumericType` throws "Type DateTime is not numeric"). The options are to keep it function-only (`DT_DIFF*`, an add that takes a `TimeSpan`) or to let arithmetic accept date and duration operands with .NET's operator rules. This is a grammar question, so decide it with D7 before the Phase 4 freeze.
  - [ ] **Check provider translation for `DateTimeOffset` and `TimeSpan` before promising support.** EF Core's SQLite provider has known gaps with both, such as comparing and ordering `DateTimeOffset`. Establish what translates before writing tests, and consider SQL Server as the reference provider for these two types. *(Filters on `DateTimeOffset` measured 2026-11-28, Shapely Shop finding 3: comparisons translate on SQL Server and PostgreSQL, SQLite has `==` only and compares the stored text. Functions and `TimeSpan` are still unchecked.) Every value filter condition on both types probed 2026-12-01 on SQLite (decision 071): `TimeSpan` filters all run correctly; the `DateTimeOffset` ones that don't are in `ProviderUnsupportedConditions.Sqlite`. `DateTimeOffset` functions probed 2026-12-08 on all three (see the item above); `TimeSpan` functions are still unchecked.*
  - [x] `AGGR_AVG` on a type it doesn't support reports the lifted type in its error ("Average is not supported for elements of type Nullable`1" for `TimeSpan`). The message should name the element type. Small fix, independent of the rest. Fixed 2026-11-25: the aggregate lookup reports the element type as written, through `TypeNames.Describe`. So it's "…of type TimeSpan." for `List<TimeSpan>`, "TimeSpan?" for `List<TimeSpan?>` and "DateTime" for `List<DateTime>`. The same applies to `MIN`/`MAX`, which lift too, and to `SUM`, which already named the element type. A failed lookup is cached as well, so it isn't repeated. Tests: 3 in `AggregationSelectorTests` (exact message in both forms; they failed on the old code), and 2 that pin `MIN`/`MAX` over `TimeSpan`/`TimeSpan?` as still working.
- [x] `PropertySelector<T>` type resolution unwraps `IGrouping<K, T>` to `T`, so `PropertySelector<IGrouping<K, T>>` can't resolve `Key` or root-level aggregates (`$FN_AGGR_COUNT`) and fails with an arity error. QueryShaper works around it with the non-generic selector (grouped `ApplySelect`). Fixed 2026-11-25 (**decision 023**). Rechecked first: root-level aggregates already worked (since 019), so only `Key` failed ("Property 'Key' was not found on type 'Product'"). The same check found that `Names|Length` on a `string[]` declared `IEnumerable<int>` but built `int`, because the resolver projected while the builder read the array's own `Length`. This became reachable with 022.
  - Fixed: `TypesExtensions.GetPropertyType` follows the builder's rule. At the start of a part, it looks the member up on the collection itself first, and only then projects over the elements. Inside a dotted path it still projects (`Names.Length` unchanged). Grouped `ApplySelect` now parses with `PropertySelector<IGrouping<GroupByKeys, T>>`, so a bad selector fails when it's parsed, with its position in the whole selector. The workaround comment was removed.
  - Tests: 27 in `GroupingSelectorTests` (9 failed on the old code). Both forms over a grouping (`Key`, `Key.Name`, `Key|Name`, string functions after the key, element aggregates, `$FN_AGGR_COUNT`), declared = built type, element projection, the two unknown-member messages, a collection's own member at the start of a part (`Names|Length`, `Products|Count`) and `Names.Length` still projecting. 2 in `GroupingTests` on SQLite (an unknown key member at position 4 of `Key|Missing`, and a misspelt row property reported against `Product`). All 21 existing grouped SQLite tests pass on the generic form.
- [x] **A collection path declares the collection's own type, but builds `IEnumerable<>`** (found and fixed 2026-11-25). `TypesExtensions.GetPropertyType` rebuilt the result from the outermost collection's generic definition, so `Items.UpdatedAt.Year` on a `List<Item>` declared `List<int?>` while `ExpressionUtils.CreateMemberAccessRec` built `p.Items.Select(y => …)`, an `IEnumerable<int?>`. A `HashSet<>` or `ICollection<>` path had the same mismatch. Now a path that steps through a collection declares `IEnumerable<TElement>`, and a path that ends on a collection without stepping through it (`Items`, `Single.Tags`) keeps the property's own type, because that's what is built. The resolver now detects collections with `ExpressionUtils.TryGetEnumerableElementType`, the same check the builder uses, so the two can't disagree about what counts as a collection. The private `TryGetCollectionInfo` was removed. Tests: `CollectionPathTypeTests` checks that the declared type equals the built type, in both forms, for `List`, array, `HashSet`, `ICollection`, `IEnumerable`, a nullable element, a collection inside a collection (`SelectMany`), a lifted part, and paths that end on a collection. The `DateSelectorTests` collection test now asserts the full type.

### Phase 4: Shape the public API (the gate before any package ships) ✅ (2026-11-27)
- [x] **A long or deeply nested selector crashes the process** (found 2026-11-25 while checking the grammar against the code; fixed 2026-11-25, decision 030.1). The parser and the code that walks the selector tree recurse without a limit, so a stack overflow kills the process. .NET can't catch it, so one client request can take down a server. Measured on a Debug build (thresholds vary, the crash doesn't): 1,000 nested parentheses parse, 2,000 (4 KB) crash; 1,000 nested `$FN_MATH_SQRT(` (15 KB) crash; a flat `Age + Age + …` of 3,000 terms (18 KB) crashes, so nesting in the text isn't the only cause.
  - Fixed: a new public `SelectorLimits` (`MaxLength` 2,000, `MaxDepth` 32, `MaxDepthCeiling` 256), checked by both implicit operators, which every parse goes through (arguments and arithmetic operands included). The length is checked before anything is scanned. Depth is checked twice: while parsing, a thread-static nesting counter stops at the limit (a function argument, a group in parentheses and a negation each add a level), so recursion never gets deep; after parsing, the selector tree is measured, which catches what the parser builds in a loop (flat sums, chains, dotted paths). `RuntimeHelpers.TryEnsureSufficientExecutionStack` is a backstop.
  - **Found on the way:** the first version only had the stack backstop, and it still crashed. Each nesting level catches the error and throws a wrapped one, and on .NET 9 each of those throws runs on top of the deep stack, so ~500 rethrows overflowed it. Limit errors (`SelectorParseException.IsLimit`, internal) now pass through every level unwrapped, through exception filters, and carry the outermost selector from the start. The registry's catch-all around typed arguments also lets them through. `MaxDepth` has a ceiling for the same reason: 256 levels of nesting are still safe to unwind.
  - Cost (measured 2026-11-25, Release, before/after on the same machine): allocations are unchanged except 8 bytes per arithmetic token (the `Synthetic` flag), e.g. +72 B for `(Age + 2) * Inner.Age - 1`. Time is within noise for simple selectors and up to ~15–20% (≈1 µs) for a 20-term sum, from the per-parse counter and stack checks. A first version cost up to +7 KB and ~3× on arithmetic (a closure per parse, the tree measured at every nesting level, allocating depth walk, delegates in the parser); all four were removed.
  - The tokenizer's synthetic parentheses around a negated operand (`-Age` → `-(Age)`) don't count as a level, so a negation counts once.
  - Tests: 62 in `SelectorLimitsTests`, through both forms: defaults and setter validation (including the ceiling); exactly at the length limit parses and one over is rejected before it's scanned; exactly at the depth limit parses and one over is rejected for nested functions, flat sums, chains, dotted paths, negations and a negation over functions; parentheses count; the depth walk takes the deeper operand, not the sum; a lowered limit; the eight shapes that crashed the probe are rejected; and with the length limit raised, and then also `MaxDepth` at the ceiling, 100,000 nested parentheses, 20,000 nested functions, a 20,000-term sum and 100,000 negations are rejected (or parse) without crashing. All 1,884 existing tests pass unchanged.
- [x] **Grammar freeze: lexical rules** (decided 2026-11-25, **decision 030**; all done 2026-11-25, versioning by **decision 032**; checked against the code with a probe of about 120 selectors through both forms). To implement:
  - [x] Property names are case-sensitive (030.2; done 2026-11-25). Both forms ignored case (`BindingFlags.IgnoreCase` in `TypesExtensions`, and `Expression.Property(expression, name)` in the non-generic build), and two properties that differ only by case threw a raw `AmbiguousMatchException`, which isn't a `SelectorParseException`. Now both forms go through one resolver, `TypesExtensions.FindProperty` (public instance properties, exact name, most derived first). A wrongly cased name names the real one: "Property names are case-sensitive: 'Age'." Two more bugs it fixed: the non-generic form reached `internal` properties (`Expression.Property` falls back to non-public ones), and a property hidden with `new` threw `AmbiguousMatchException` in both forms. **Breaking** for callers that relied on any case. Tests: 36 in `CaseSensitivePropertyTests`, both forms (25 failed on the old code): wrongly cased names at the root, nested, in a collection projection, on a lifted nullable, after a pipe, after a function, in arithmetic and as an argument, with positions; no hint for an unrelated name; `Code`/`code` as two properties; `new` hiding; a non-public property. `FieldAccessTests.NonGenericLookup_StillIgnoresCase`, which pinned the old behaviour, is removed.
  - [x] Function tokens stay case-sensitive (030.2; already true, `StringComparer.Ordinal`). The message names the registered token (done with 030.3).
  - [x] Reserve `$` (030.3; done 2026-11-25). `$FOO`, `$fn_str_trim`, `$VAL_INT` and the internal `$ARITH_OPERATION` used to fall through to a property lookup ("Property '$FOO' was not found"). Now any part that starts with `$` goes to the registry in both forms, so an unregistered one is "Unknown function '…'"; a wrongly cased token also names the registered one ("Function names are case-sensitive: '$FN_STR_TRIM'."). `SelectorDefaults.ArithmeticStart`/`ArithmeticOperation` are now `internal`. Tests: 34 in `ReservedDollarTests`, both forms (32 failed on the old code): bare `$`, unknown tokens at the head, after `|`, after a function, before `|`, in arithmetic, after a group and as an argument, with positions; four wrongly cased tokens; `$FOO.Age`.
  - [x] A property-name escape (030.4; done 2026-11-25). `true`/`false` are read as literals in any case, so a property named `True` couldn't be reached. Now a leading `@` on any name segment makes it a property (`@True`, `Inner.@True`, `Inner|@True`, in arithmetic and as an argument), in both forms. The `@` stays in `PlainValue`, so `ToString()` round-trips, and it's removed only where the name is looked up (`TypesExtensions.UnescapePropertyName`). `@`, `@@True` and `Inner.@` are "'@' must be followed by a property name."; an unknown escaped name is reported without the `@`, at the name's position. Known gap: `new PropertySelector<T>("True")` built in code prints `True`, which parses back as the literal. Tests: 42 in `PropertyNameEscapeTests`, both forms (38 failed on the old code).
  - [x] Arguments resolve against the root after a literal or a subject-less function (030.5; fixed 2026-11-25). `5|$FN_MATH_MAX(Age)`, `"x"|$FN_STR_CONCAT(Name)` and `$FN_DT_NOW|$FN_DT_ADDDAYS(Age)` looked `Age`/`Name` up on the literal's type. The generic form parsed them (it types arguments against the root since 018) and declared a type, and then failed when the expression was built, so a selector that passed validation broke later. `ExpressionUtils.ResolveArgument` searched the piped expression for the root (`FindRootParameter`), and a constant or `DateTime.Now` has none. A group head worked because the root is inside it.
    - Fixed: `ExpressionUtils.CreateMemberAccess`, which every build goes through, records its target as the scope root (thread-static, restored when it returns), and `ExpressionUtils.ArgumentRoot` falls back to it when the piped value has no parameter. The search through the piped value still comes first, so every chain that worked takes the same path. `COALESCE` and the string instance functions, which ran the same search themselves, use the helper too. Inside an ordering function the scope root is the element, because the ordering lambda builds its argument through `CreateMemberAccess` with the element parameter. The public `PropertyAccess` signature is unchanged, so custom selectors keep working; a caller that invokes `PropertyAccess` directly, without `CreateMemberAccess`, still gets the old behaviour.
    - Tests: 52 in `ChainRootTests`, both forms (47 failed without the fallback): 7 literal-head pairs that build the same expression as their static form (int, long, double, string, `DT_DATETIME`, `DT_DATEONLY`), string instance functions and `COALESCE` after a literal, several steps, nested inside an argument and in arithmetic, a literal chain as an argument, ordering arguments against the element, `DT_NOW` at the head, the root restored between builds, an unknown argument reported on the root type, and chains that already worked. 4 in `PipedFormFilterTests` on SQLite (two literal-head pairs, same rows and SQL as the static form).
  - [x] Reserve `:` outside quoted strings (decision 031.2; done 2026-11-25), so aliases can come later without a breaking change. An unquoted `:` used to be read as part of a name and failed as "Property '…' was not found" (only when built, in the non-generic form). Now `AnalyzePropertySelector`, which every selector part goes through, rejects it before looking at parentheses, so a colon inside a function argument is reported at its position in the whole selector, and the arithmetic tokenizer rejects one that stands between tokens (`Age + : 1`) with the same message instead of "Unexpected character". The message is "':' is reserved; write it inside a quoted string to use it as text." (`SelectorParseException`, token `:`), in both forms. The character is `SelectorDefaults.ReservedCharacter`. Quoted strings stay opaque, so `"a:b"` and `$FN_DT_TIMEONLY("08:30")` work. The unused public `SelectorDefaults.ArithmeticOperationEncloser` (`"::"`) is removed. Tests: 42 in `ReservedCharacterTests`, both forms: 14 rejections with position, token and whole selector (alone, after a property, before a pipe, after a function, inside nested arguments, inside arithmetic and groups, after a piped group, `$VAL_INT:5`, next to a quoted argument), 6 quoted uses that still work and round-trip through `ToString()`, and `SelectorLiteral.Format` quoting a colon. `ValueSelectorTests`' test for the removed `$VAL_` forms now expects both forms to reject them when parsed (the non-generic form used to accept them as a property name).
  - [x] Settle versioning: what "frozen" promises for `0.1.0-preview` (e.g. new functions are additive, syntax changes are breaking). **Decided 2026-11-25 (decision 032):** SemVer per package with 0.x breaks bumping the minor; the contract is parse/value/declared and built type/`ToString()`/error type and position; new functions and overloads are additive only if every existing selector resolves as before; error wording and tree shape are not contract; built-ins stay in their families so vendor tokens (`$FN_<VENDOR>_…`) can't collide; QueryShaper pins a PropertySelectors minor.
- [x] **A number or string literal can't be piped inside arithmetic** (found 2026-11-25, fixed 2026-11-25). `Age + 2|$FN_MATH_SQRT` and `Age + "ab"|$FN_STR_LENGTH` failed with "Unexpected character '|'", while `5|$FN_MATH_SQRT` worked on its own and `Age + Age|$FN_MATH_SQRT` worked. This contradicted the documented rule that `|` binds tighter than every operator. Cause: `ArithmeticOperationTokenizer.ReadSelector`'s number branch and the quoted-string branch stopped at `|`; only the property branch continued.
  - Fixed: every operand (property, `$` function, number, quoted string) reads its head and then the same chain loop (`ReadChain`), so a pipe after any of them continues the operand.
  - **Same family, also fixed:** whitespace around `|` inside arithmetic. `Age + Age |$FN_MATH_SQRT` failed the same way (the property branch stopped at the space), and `Age + Name| $FN_STR_SUBSTRING(0, 2)` lost the function's arguments. A selector outside arithmetic already allowed both. `GroupPipeTests` pinned the space-before-pipe case as an error; it now checks that it builds the same expression as the unspaced form.
  - **Unary minus and a piped number:** `-4|$FN_MATH_SQRT` is `-(sqrt(4))`, not `sqrt(-4)`, because `|` binds tighter than unary `-` (as for `-Age|$FN_X` and `-(…)|$FN_X`). The tokenizer now folds a minus into a negative literal only when the operand is a plain number (`Age * -2` still holds the int `-2`).
  - Tests: 58 in `LiteralPipeTests`, through both forms: 22 selectors with values and declared = built type (numbers of each kind, strings with `|` and `""` inside, chains after a literal, a literal first operand, unary minus, whitespace around `|`, inside a function argument and a group), `ToString()` round-trips, plain negative literals unchanged, empty part after a piped literal with its position, an unknown member after a piped literal, and a missing operator still reported.
- [x] **Fields resolve in the non-generic form only** (found 2026-11-25, fixed 2026-11-25). A public field (`Field`) built in the non-generic form (`Expression.PropertyOrField`) but the generic form said "Property 'Field' was not found" (`GetProperty`). Decided: properties only, in both forms, since the grammar talks about properties and EF maps properties. Fixed: `ExpressionUtils.CreateMemberAccessRec` uses `Expression.Property`, which keeps today's case-insensitive lookup (030.2 changes that separately). Consequence: a `ValueTuple`'s `Item1`/`Item2` and a struct's public fields can't be selected in either form. Tests: 22 in `FieldAccessTests`, both forms: a field at the root, on a nested object, after a pipe, inside a collection projection, on a lifted nullable struct, a tuple item, before a function, inside arithmetic and as a function argument all give the same "Property '…' was not found" message; properties next to fields still resolve; non-generic lookup still ignores case. The 9 non-generic field cases failed on the old lookup.
- [x] Smaller messages found by the probe (all done 2026-11-26): ~~`.5` and `5.` are rejected as "Property '' was not found" / "Property '5' was not found"~~; ~~`Inner .A` reports property `'Inner '`; `Age()` reports "Property 'Age()' was not found"~~ (all three fixed 2026-11-26 with the character rule for names, below). ~~`$FN_MATH_MAX (A, 1)` said "Unknown function '$FN_MATH_MAX '" with the trailing space~~: now "No space is allowed between a function and its '(': write '$FN_MATH_MAX('.", positioned at the space (`PropertySelectorUtils.UnknownFunction` for a chain part; inside arithmetic the tokenizer used to end the operand at the space and report "can't be called with no arguments", so `ArithmeticOperationTokenizer.ReadChain` raises the same error). Tests: 20 in `FunctionSpaceTests`, both forms: top level, after a pipe, nested argument, arithmetic, an unknown token, and spaced pipes that still parse.
- [x] A type mismatch the non-generic form finds at build time was `InvalidOperationException` (e.g. `true|$FN_STR_LENGTH`: `SelectorParseException` in the generic form). Fixed 2026-11-25. Cause: when one signature fits the argument count, `FunctionCall.Resolve` bound it at parse time even though every type was unknown in the non-generic form, so the signature's type checks never ran and the family builders' own checks threw (`CreateStringInstanceExpression`, `CreateUnaryMathFunction`, `CallAggregate`, …), each with its own message. Now a signature that resolved with any unknown type is resolved again when the expression is built, with the built types, and its result type is computed then too (that is where `COALESCE` reports its rules). A mismatch becomes a `SelectorParseException` with **the generic form's detail**, `Selector` the function as written (with the piped value when it's an argument) and `Position` the function in it. The parse-time binding is kept and reused when the built types pick the same signature, because some checks live in `Bind` (date literals are validated there; deferring it broke `DateLiteral_WithAnInvalidValue_FailsWhenParsed`). **Also fixed:** `AGGR_SUM`/`AGGR_AVG` over non-numeric elements (`Tags|$FN_AGGR_SUM` on a `List<string>`) was an `InvalidOperationException` in **both** forms ("Sum is not supported for elements of type String"), because the target constraint was any collection. A new `ArgumentConstraint.NumericCollection` ("a collection of numbers") is their target now, so the generic form rejects it when parsed. Tests: 27 in `BuildTimeTypeErrorTests` (21 failed on the old code): the same detail in both forms for 17 mismatches across every family, the build-time `Selector`/`Position`/`Token`, and well-typed non-generic selectors that still build. 22 existing tests that pinned `InvalidOperationException` or the old aggregate message are updated.
- [x] Choose the product names and root namespaces, and rename the code (done in Phase 1).
- [x] Audit `public` vs `internal`, and add XML docs to everything public. **Approach decided and done 2026-11-27 (decision 049).** Rules and changes:
  - A type stays public only if callers, extension authors or QueryShaper need it.
  - Every built-in selector class becomes internal.
  - QueryShaper gets a curated public expression-building helper instead of `InternalsVisibleTo`.
  - Dead types are deleted: `IGenericReturnerSelector<T>`, `FilterParameters`, `AggregateParameters`.
  - Public types are sealed by default.

  Steps:
  - [x] Trim and seal PropertySelectors (2026-11-27).
    - Internal now: every built-in selector record and its family bases, `ArithmeticOperator`, `PropertySelectorUtils`, `TypesExtensions`, `ConstraintMatch` and `ArgumentConstraint.Match` (settles 035), and `InitSelectorTypeToApply`. `ChildSelector` keeps a public getter but its setter is internal.
    - `ExpressionUtils` is renamed `SelectorExpressions` and made `static`, and only `CreateMemberAccess`, `ResolveArgument` and `TryGetEnumerableElementType` stay public. That is the curated helper.
    - Deleted: `IGenericReturnerSelector<T>` and the unused `ExpressionUtils.ToFlatString`.
    - Sealed: `PropertiesExplorer<T>`, `SelectorsMetaDataTree` (`Description` is init-only now, and `Selectors` has a getter only), and `SelectorParseException`. `SelectorDefaults` is `static`.
    - `PropertySelector` and `PropertySelector<T>` stay unsealed, since every selector derives from them.
  - [x] Trim and seal QueryShaper (2026-11-27).
    - Deleted: `FilterParameters`, `AggregateParameters`, and `GroupedByProperty`, whose only use was commented out in `lab/Sandbox`.
    - `GroupByKeys` stays public, because `ApplyGrouping` returns `IGrouping<GroupByKeys, T>`. It is sealed now, and its setters are init-only.
    - `SelectResult` and `SelectValue` are sealed, with read-only properties set by their constructors.
    - Also sealed: `BaseSearchConfiguration`, `Mapper`, `MappingConfiguration<TIn, TOut>`, both filter exceptions, and `OrderParameters<T>`.
    - `OrderParameters` stays unsealed as the base of `OrderParameters<T>`. The `QueryShaperOptions` setters stay, since the options pattern needs them.
  - [x] Trim and seal the EF add-on (2026-11-27). Its five types were already sealed or static. The changes:
    - The add-on now uses only QueryShaper's public API, and QueryShaper's `InternalsVisibleTo` for it is removed, following 049.3 and 044.
      - The page checks (`PaginationGuard`) are duplicated in the add-on as an internal class.
      - `QueryRequestException.Within(parent)` is public now, so `ApplyPagedAsync` puts `page` at the front of an error's path itself instead of calling the internal `DefaultQueryShaper.Within`.
      - `ResolvePage` still reports paths relative to the page.
    - `DecimalMathAsDoubleInterceptor` is internal. `UseDecimalMathAsDouble()` is the way in.
    - The provider-name constants moved from `ProviderMemberFilters` to a new `ProviderNames` class (`Sqlite`, `SqlServer`, `PostgreSql`), since `ProviderUnsortableTypes` uses them too.
  - [x] ~~Add a `PublicApiAnalyzers` baseline per package.~~ **Dropped 2026-11-27** (049.6 revised): SDK package validation from the first release instead, tracked in Phase 5.
  - [x] Write the XML docs, with `GenerateDocumentationFile` on and CS1591 as an error.
    - Setup: `src/Directory.Build.props` turns on `GenerateDocumentationFile` for the three libraries only. Each library had a temporary `NoWarn` for CS1591 during its pass; all three are removed, so a public member without XML docs now fails the build.
    - [x] PropertySelectors (2026-11-27). Every public member is documented, and CS1591 is enforced. The XML docs on internal members are removed (`SelectorRegistration`, `StringSelectors/Implementations`, `SelectorExpressions.FindRootParameter`). The pass also found and fixed:
      - **Back doors past the parser:** the public string constructors of `PropertySelector`/`PropertySelector<T>`, and the public `init` accessors of `PlainValue`, `SelectorType`, `PropertyAccess` and `FunctionPropertySelector.Parameters`. They let code skip parsing, the selector limits and the member filter (`new PropertySelector<T>("PasswordHash")`, `with { PlainValue = … }`). They're internal now. The generic parameterless constructor is protected, and `SegmentToString` is `private protected`.
      - **`PropertiesExplorer<T>.ExplorePropertiesTree` called twice** returned the same tree with the second call's nodes appended. Each call now builds a new tree. Test: `PropertiesExplorerTests.ExploringTwice_ReturnsTwoIndependentTrees`, which failed on the old code.
      - `SelectorsMetaDataTree.Description` was never set or read, so it's deleted, and the tree's constructor is internal.
    - [x] QueryShaper (2026-11-27). Every public member is documented, and CS1591 is enforced. The older docs on the configuration, mapping and search types are rewritten in the same style, with the notes on internal details removed. `GroupByKeys` is hidden from IntelliSense (`[EditorBrowsable(Never)]`). `FilterValue`'s cast error is now "A String filter value can't be read as Int32." The old message had a typo and was hard to read.
    - [x] The EF add-on (2026-11-27). Every public member is documented, and CS1591 is enforced.
- [x] Rename temporaries (`ValueResult2`, `SearchValue.cs`). Done 2026-11-25 (**decision 029**): `ValueResult2` → `FilterValue` and `ResultValueKind` → `FilterValueKind`, moved from `Utils` into `Steverzag.QueryShaper.Filtering` (the `Utils` namespace is gone). `ConditionNode.SearchValue` → `ConditionNode.Value`, so "search" now means only the base search (`FilterParameters.SearchValue` keeps its name). The internal SQL-parameter holder from decision 028 became `ParameterHolder`, to free the name.
- [x] Tidy `ValueResult2`'s value kinds (found 2026-11-23; done 2026-11-25, decision 029: the four kinds that were never produced are removed, with the dead `Long` arm; a type with no kind now throws instead of silently becoming `Integer`; `FilterValueTests` checks that every kind is produced. The `ulong` gap below is still open). Every integer (`byte`, `short`, `int`, `long`) is stored as `long` and reported as `ResultValueKind.Integer`, and `float` as `Double`. So the `Byte`, `Short`, `Long` and `Float` kinds are never produced, and the `ResultValueKind.Long` arm in the enum branch of `FilteringExtensions.cs` is dead code. Either remove those kinds or make `ValueResult2` report them. A related gap: there is no `ulong` conversion, so a single value above `long.MaxValue` (e.g. a `ulong`-backed enum member) can only be passed by name or as a numeric string. Lists accept a `ulong` directly.
- [x] **A `Guid` filter with an invalid string silently becomes `Guid.Empty`** (found 2026-11-23; fixed 2026-11-25, decision 029: the casts throw `FormatException` and the filter reports "The filter value for 'Code' is not a valid Guid: 'not-a-guid'." as `FilterConditionAndValueNotSupportedException`; it was `Guid.Empty` on a `Guid` and null on a `Guid?`. Tests in `GuidAndBoolFilterConditionTests` and `FilterValueTests`). `ValueResult2`'s cast to `Guid` accepts a string and returns `Guid.TryParse(s, out var g) ? g : default`, so `Code = "not-a-guid"` filters on `Code = 00000000-…` instead of failing. This is the same kind of silent reinterpretation that decisions 009 and 013 removed. Proposed: an unparseable string throws `FilterConditionAndValueNotSupportedException`, and a valid one keeps working. Small, and can be done before the `ValueResult2` tidy-up.
- [x] Remove the `OverflowException` catch in `FilteringExtensions.BuildConditionExpression` if nothing reaches it any more (found 2026-11-23; removed 2026-11-25: filtering only uses the string, `Guid`, `bool`, date and `long?` casts, which can't overflow, and numbers go through `ConvertNumber`). It turned `ValueResult2`'s checked integer casts into `FilterConditionAndValueNotSupportedException`. Since decision 013, numbers go through `ConvertNumber`, which throws that exception itself, and the remaining casts (`Guid`, `bool`, dates, the enum `long?` read) can't overflow. Confirm with the `ValueResult2` tidy-up, then delete it.
- [x] **Function metadata for UIs** (found 2026-11-24, deferred from 016.10; done 2026-11-26, decisions 034–036). `PropertiesExplorer<T>` / `SelectorsMetaDataTree` list only properties, so a UI can offer `Price` or `Details.Price` but no function, in either form. Add the registered functions: token, piped form (`PipedForm`, so the piped form is offered from the start), argument counts, and the subject types each one applies to. Argument counts need each function to declare its overloads up front (today `InitializeOverloads` builds only the one for the count it was given), and subject types need typed function arguments, so do it after those. It's part of the public API, so it belongs before the first release.
  - Design agreed 2026-11-26: (1) a separate function catalog with a query by type ("what can follow a `decimal`?") rather than functions in the property tree; (2) signatures readable without an instance; (3) each entry carries the token, piped form and hint, argument scope, registered forms, category (new on `[SelectorToken]`) and the signatures; the result type is answered for a given subject type; parameter names are deferred (additive later); (4) a public `ArgumentConstraint.Accepts(Type)`; (5) rich objects with `Type` plus a display name for each type, no built-in JSON shape; collection nodes flagged in the tree. Out of scope: error codes on `SelectorParseException`.
  - [x] (2) Signatures are a static contract (2026-11-26, **decision 034**): `IFunctionSignatures` with a static `Signatures`, required by the registry; `Overloads`, `InitializeOverloads` and `FunctionPropertySelectorOverload` removed.
  - [x] (3) Category on `[SelectorToken]`, and the catalog with its query by type (2026-11-26, **decision 035**): `FunctionCatalog.All`, `Find(token)` and `After(type)`; `FunctionCategory` on every built-in. Building it found two tables that accepted too much: each `DT_ADD*` took any date type (`DateOnly` has no `AddHours`, `TimeOnly` no `AddDays`/`AddSeconds`) and `THEN_ORDER_*` any collection; both now fail when parsed instead of when built.
  - [x] (4) `ArgumentConstraint.Accepts(Type)` (2026-11-26, decision 035.5).
  - [x] (5) Type display names, and collection nodes flagged in `SelectorsMetaDataTree` (2026-11-26, **decision 036**). The probe found the tree listed what selectors can't reach (a collection's own `Count`/`Capacity`/indexer, a nullable's `HasValue`/`Value`) and the property's type instead of the declared one; both fixed, and nodes now carry their `Path`.
  - Prerequisites done (2026-11-25): arguments are typed (018) and every function declares its overloads up front in a signature table (019). The table already gives the counts, the argument and target constraints (`ArgumentConstraint.Description`) and the result-type rule. What is left is exposing them: the registry can list the tables per token, and the explorer can offer the functions whose `Target` matches a property type.
- [x] Freeze the selector **grammar** and write it down as a spec (`docs/property-selectors.md` → "Grammar"). Done 2026-11-25: **grammar 0.1**, versioned per decision 032. EBNF syntax, the order in which a selector is classified (number, arithmetic, chain; function / literal / path per part), precedence, whitespace, function and argument rules, and a "Not frozen in grammar 0.1" list for the open points below (all settled by 2026-11-26, so the list is gone and the spec section "Names" took its place). Written against a probe of about 70 selectors through both forms, which found:
  - [x] **`--3` failed with "nested too deeply"** (fixed 2026-11-25). `ArithmeticOperationTokenizer.FoldNegativeNumbers` folded the inner `-3`, then folded the outer `-` into it again (`--3`), and the operand reparsed itself until the depth limit. A number that already starts with `-` is no longer folded, so `--3` is `3`, `---3` is `-3` and `2 - --3` is `-1`. Tests: 10 in `ArithmeticOperationSelectorTests.RepeatedMinus_NegatesOncePerSign_AndRoundTrips`, both forms, with a `ToString()` round trip (8 failed on the old code).
  - [x] **A literal after `|`** (decided and implemented 2026-11-25, **decision 033**). `Age|5` was `5` and `Name|"x"` was `"x"`: the literal silently replaced the piped value, in both forms. Now it's "A literal can't follow '|': it would discard the value before it.", at the literal's position, wherever a chain appears (top level, after a group, in arithmetic, as an argument). A literal at the head still pipes (`5|$FN_MATH_SQRT`). Tests: 36 in `LiteralAfterPipeTests`, both forms (22 failed on the old code).
  - [x] **A non-numeric arithmetic operand was a raw `ArgumentException`** ("Type String is not numeric", no position) for `"a" + 1`, in **both** forms (fixed 2026-11-25). Now it's a `SelectorParseException` at the operator: "'+' needs numeric operands: '"a"' is String.", and "'-' needs a numeric operand: …" for negation, which used to reach `Expression.Negate` and throw `InvalidOperationException`. The parser checks each operation's operands when their type is known (literals in both forms; everything in the generic form, so `Name + 1` now fails when parsed instead of when built). The builder checks again as a backstop for non-generic property operands, reporting against the operation's canonical text (`Age + Name * 2` → `'Name * 2'`, position 5). **Found on the way:** the first version read `Type` on arithmetic operands, which recomputes the declared type down the whole left-deep tree, so a long flat sum overflowed the stack and crashed the test host (caught by `SelectorLimitsTests.WithTheLengthLimitRaised_DeepSelectorsAreStillRejected`). The parser now checks only leaf operands: an arithmetic operand was checked when it was created. Tests: 28 in `NonNumericOperandTests` (all failed on the old code); `NonNumericOperand_ThrowsOnBuild` and `ArithmeticSelector_OnANonNumericOperand_StillFailsWhenBuilt`, which pinned the old behaviour, are replaced by a parse-time check.
  - [x] **A character rule for names** (done 2026-11-26). Anything that wasn't structure used to be read into the name (`Age # 2`, `Inner . Value`), and failed later as "Property … was not found". Now every path part is checked when parsed, in both forms (`PropertySelectorUtils.ValidatePropertyPath`, called from both chain loops): each name is a C# identifier, optionally `@`-escaped. Rejected at the character, with its own message: whitespace, `(` after a name, a name starting with a digit, any other character, and an empty name around `.`. A part that starts like a number but isn't one (`1.`, `.5`, `1e`, `0x10`) is reported as a malformed number, with a hint for a missing digit around `.` or after `e`, which closes most of the "smaller messages" item above. Only the error changes: no .NET property has a name the rule rejects. Tests: 54 in `NameCharacterTests`, both forms (44 failed on the old code; the 10 accepted identifiers, including `_x`, `Né` and `@Inner.@Value`, pass on both).
- [x] **Remove the `QueryShaperServices` static registry** (decision 038; done 2026-11-26). `QueryShaperServices` is deleted, and `AddQueryShaper` registers the `Mapper` and `BaseSearchConfiguration` only in the container. The `IMapper` parameter of `ApplySelect<TIn, TOut>` and the `IBaseSearchConfiguration` parameter of `ApplyBaseFilter(value, configuration)` are required, and `null` throws `ArgumentNullException` naming the parameter. Only `ConfigurationTests` relied on the fallback; every other call site already passed the instance. Tests: in `ConfigurationTests`, the three fallback tests are replaced by four: two containers each keep their own configuration, the configuration passed is the one used after `AddQueryShaper`, and a `null` configuration or mapper throws.
- [x] **Base search lookups must be strings** (decision 040; done 2026-11-26). `FilteringExtensions.CreateBaseSearchBody`, which all three lookup paths go through (`ApplyBaseFilter(lookups, value)`, `BaseSearchConfiguration.Configure<T>(lookups)`, `ConfigureSearch<T>(lookups)`), rejects a lookup whose built type isn't `string` with `ArgumentException` (`searchLookups`): "Search lookups must be strings: 'Quantity' is int on Product." The type is written with `TypeDisplay.Name` (`int?`, `List<string>`), not `Type.Name` (`Nullable`1`). The `ToString()` fallback is gone from all five text helpers; outside the base search it was unreachable, since the filter conditions take the text path only for `string` properties. A configured search fails when configured, so `AddQueryShaper` fails at startup. Ad-hoc lookups are checked when the search is built, which a blank value or an empty lookup list skips. An expression-based search (`Configure<T>((x, s) => …)`) isn't checked. Tests: 29 new in `BaseSearchTests`, replacing `NonStringLookup_IsSearchedAsText`: 13 non-string lookups (numbers, nullable, dates, `Guid`, `bool`, enum, `char`, `List<string>`, a projection over a collection, a function returning `int`) rejected both ad hoc and when configured, with the message; `AddQueryShaper` fails at startup; and string-producing selectors (`COALESCE`, `STR_TOLOWER`) are accepted.
- [x] Add a QueryShaper request contract: a single `QueryRequest { Filters, Order, Page, Search }` that binds from JSON, plus an `Apply(request)` entry point. Per decision 038, `Apply` lives on an injected `IQueryShaper`, designed together with the configuration redesign. **Done 2026-11-27 (decision 041):** `QueryRequest` binds from JSON with no setup; `IQueryShaper` is granular (`ApplySearch`, `ApplyFilters`, `ApplyOrder`, `Map`, `ResolvePage`) and composed (`Apply`, `ApplyPaged`, EF `ApplyPagedAsync`); every request error is a `QueryRequestException` with a path; paging defaults and a size cap in `QueryShaperOptions`. The extensions stay public as the trusted layer. 152 tests in `tests/Steverzag.QueryShaper.Tests/Requests/`.
  - (Before 041:) nothing bound from JSON. It needs System.Text.Json converters for `PropertySelector` (from a string; implicit operators are ignored), `FilterValue` (from `JsonElement`; it has only private fields and constructors), and enum names (`JsonStringEnumConverter`).
  - `FilterNode` (decision 011) gets a converter that tells the two kinds apart by shape: `filters` present → `GroupNode`, otherwise `ConditionNode`, and both present → rejected. No `"type"` discriminator is needed. Built-in `[JsonPolymorphic]` is the alternative, but it requires the discriminator.
- [x] Add a security note and guard rails: a property allow-list, max depth, and a page-size cap, because selectors arrive from untrusted clients. **Done 2026-11-27:** the note is `docs/query-shaper.md` → "Security". (Before that: `SelectorLimits` caps length and depth, `QueryShaperOptions.MaxPageSize` caps the page, and `QueryShaperOptions.MemberFilter` (decision 042) is the allow-list mechanism. `QueryShaperOptions.UnsortableTypes` (decision 045) turns an order on a type the database can't sort into a 400. `QueryShaperOptions.MaxFilters` (decision 046, 2026-11-27) caps the filter tree, groups included. Left: the written security note.)
  - [x] **Hidden members can be detected, and their names leak** (found 2026-11-27 while writing the note, confirmed by a probe). `filter.Parse<T>` reports a hidden member as "Property 'PasswordHash' on 'User' is not allowed.", but a missing one as "… was not found …", so a client can tell that a hidden member exists. And the case-sensitivity hint is computed before the filter runs, so `passwordHash` gets "Property names are case-sensitive: 'PasswordHash'." even when that member is hidden. Proposed: report a hidden member exactly like a missing one, and leave hidden members out of the case hint. Decide whether the explicit "not allowed" message stays available for trusted callers (it helps when debugging rules). **Fixed 2026-11-27 (decision 047):** a hidden member is reported exactly like a missing one, the case hint skips hidden members (checked with the same `MemberContext`, so `Source` rules count), and the reason is kept as the `InnerException`. Tests: 18 in `HiddenMemberDisclosureTests` (13 failed on the old code) and 3 in `MemberFilterRequestTests`; 7 assertions on the old message now check the public message and the inner reason.
  - [x] (Open question) Caps that don't exist yet: the number of `order` entries, the length of `search`, and the number of values in a list condition. Today only the request body size limits them (documented in the note). Decide whether they need options before the preview. **Done 2026-11-27 (decision 048):** `MaxOrders` (10), `MaxSearchLength` (200) and `MaxListValues` (100 per list). Tests: 26 in `RequestCapsTests`. Still unbounded: the length of a single filter value, left to the request size limit.
- [x] **A member filter for the metadata tree, with a portable preset** (raised 2026-11-26; approach agreed 2026-11-26; **done 2026-11-27, decision 042**: `MemberFilter` with `All`/`Portable`/`Except`/`Only`, used by `ExplorePropertiesTree` and by `filter.Parse<T>`, and by `IQueryShaper` through `QueryShaperOptions.MemberFilter`, default `All`. `Portable` was settled by a probe on SQLite, SQL Server 2022 and PostgreSQL 17 (`tests/Steverzag.ProviderTests`, Testcontainers). The probe found that PostgreSQL rounds `Second` instead of truncating it, so `Second` is out, and so are `DayOfWeek` (SQL Server) and `Millisecond` (PostgreSQL). Typed rules (`Hide<T>`, `Only<T>`, `For<T>`) and per-entity `MemberRules<T>` classes collected with `Apply`/`ApplyFromAssembly` added the same day, decision 043. A chain probe then found `Portable` allowed `Date.Hour`, which fails on SQL Server, so presets are one date/time member deep, `MemberContext` is public, and the EF add-on has `ProviderMemberFilters` per provider (decision 044). Function rules and an EF preset are still to do.) The tree lists everything a selector path can reach, which is right for in-memory data. For a database it offers members that don't translate (`DateTime.Ticks`, `Kind`, `Nanosecond`, and the whole `TimeSpan` subtree under `TimeOfDay`). They parse, then fail when the query runs. What translates depends on the provider and its version, and the core can't know it (006: `IQueryable` only, no EF).
  - Add an optional member filter to `ExplorePropertiesTree`. The default stays "everything", so the tree remains accurate about the grammar.
  - Ship a conservative **portable** preset for framework types (`DateTime`, `DateTimeOffset`, `DateOnly`, `TimeOnly`, `TimeSpan`), usable with one argument. Settle its contents with a provider check (as for decision 025) on SQLite, SQL Server and PostgreSQL, not from memory. Likely in: `Year`, `Month`, `Day`, `Hour`, `Minute`, `Second`, `Date`. To check: `DayOfWeek`, `DayOfYear`, `Millisecond`, `Microsecond`, `TimeOfDay`, the `TimeOnly` parts (known not to translate on SQLite). Likely out: `Ticks`, `Kind`, `Nanosecond`.
  - Use the same filter as the rule behind the allow-list item above, so QueryShaper can reject a selector the UI wouldn't have offered. Hiding a member in the tree alone doesn't stop a client from sending it.
  - Later: a matching rule for functions in `FunctionCatalog` (e.g. `MATH_ROUND(x, digits)` on `double` doesn't translate on SQLite, decision 024), and a provider-specific preset from the EF add-on.
  - **Scales up to** a provider capability model (each provider describes what it translates, feeding the tree, the catalog and validation). That's the end state, but it's not needed for `0.1.0-preview`; design the filter so it can become one.
- [x] **Pass filter values as query parameters, not constants** (found 2026-11-23; done 2026-11-25, **decision 028**). The filters embed each client value with `Expression.Constant` (`FilteringExtensions.cs`, including the `In`/`ContainsAny`/`ContainsAll` value lists). The base search does the same (`BaseSearchConfiguration.cs`). EF Core includes constants in its query-cache key and inlines them into the SQL. So `Quantity = 50` and `Quantity = 51` are two separate queries, each compiled from scratch (often a millisecond or more), and the cache grows with every distinct value. That's the biggest per-request cost in QueryShaper, far more than any validation. It also means a high-cardinality filter, such as a search box, never hits the cache.
  - Fix: wrap each client value in a closure-style member access (e.g. a small `ValueHolder<T> { T Value }` passed through `Expression.Property(Expression.Constant(holder), "Value")`), which EF Core turns into a SQL parameter. Fixed values (`0`, `null`, `""` in `IsEmpty`) can stay constants. For value lists, a parameterized `List<T>` makes EF Core 8+ send them as a single JSON parameter (`json_each` on SQLite, `OPENJSON` on SQL Server) instead of inlining every element.
  - Verify: tests that assert `ToQueryString()` contains a parameter (`@__…`) instead of the literal value, plus one that runs the same filter with two different values and checks that EF compiled only one query (count `CoreEventId.QueryCompilationStarting` events through the test context's logger).
  - Optionally measure before/after in `lab/Benchmarks/`. This is not a public API change, but it belongs before the first release.
  - Done: `FilterValue.Parameter` (`Filtering/FilterValue.cs`) wraps each client value in a `FilterValue<T>` holder, and every client value goes through it: the type branches' `Value()` helpers, the enum value, the string methods, `Contains` on string elements, and the base search. `In`/`NotIn` and `ContainsAll` pass the value list as one parameter (`FilterValue.List`). `ContainsAny` used to build `y == v1 || y == v2 || …` (one shape per list length); it's now `collection.Any(y => values.Contains(y))`. The fixed values (`0`, `null`, `""`, `true`/`false`) stay constants.
  - **Bug found on the way: EF Core's SQLite provider gets `TimeOnly` and `TimeSpan` wrong in a JSON list parameter.** It writes the elements as `0:00:00` while the column stores `00:00:00`, so the text comparison never matches and `In` silently returns nothing. Scalar parameters of those types are fine. Lists of `TimeOnly`, `TimeSpan` and `DateTimeOffset` (not in the test model, so unverified) stay inlined, as before. See decision 028.
  - **Also fixed:** `BaseSearchConfiguration.Configure<T>(lookups)` built the search with `""` as a placeholder and then replaced *every* `""` constant with the search parameter, including one inside a lookup. So `Description|$FN_COALESCE("")` turned a null description into the search text, and the row matched any search. The body is now built straight from the search parameter (`FilteringExtensions.CreateBaseSearchBody`), and `ConstantReplacer` is gone.
  - Tests: 43 in `ParameterizedFilterTests` (14 failed on the old code). The SQL has a parameter instead of the literal for numbers, decimals, strings (four methods), `Guid`, `DateTime`/`DateOnly`/`TimeOnly`, enums, `In` (one `json_each` parameter), the collection conditions, and the base search in its three forms. Time lists and `IsEmpty` stay inlined. A number, a string, `In` with two list lengths, and the base search each compile once for different values (counted through `CoreEventId.QueryCompilationStarting`, with a control that a new shape does compile). Plus the empty-string lookup, and, for each of the 26 scalar columns, `In` with every row's own value finds that row. That last check is the one that caught the time-type bug.
- [x] ~~Make the And/Or evaluation order configurable (decision 007 follow-up).~~ **Deferred 2026-11-27** to Phase 6 (decision 007). It isn't a gate: with `LeftToRight` as the default, the switch can be added later without breaking anything.

### Phase 5: Package and release `0.1.0-preview`
- [x] Package metadata (`PackageId`, description, license, README in the package, SourceLink, deterministic builds). **Done 2026-11-27:** shared metadata in `src/Directory.Build.props` (version `0.1.0-preview`, MIT with a root `LICENSE`, repository URL, `.snupkg` symbols, `ContinuousIntegrationBuild` on GitHub Actions; SourceLink comes with the .NET 8+ SDK). Each project has its own `Description`, `PackageTags` and a short package `README.md`. Only `src/` packs (`IsPackable` is off in the root props). The repository was made public and renamed `steverzag/steverzag-dotnet-querying` the same day (decision 039 note), so SourceLink and the README links resolve for everyone.
- [x] Add `CHANGELOG.md` per package, use SemVer, and tag the repository per package (`propertyselectors-v0.1.0`). **Changelogs done 2026-11-27:** `src/<project>/CHANGELOG.md` for each of the three packages (Keep a Changelog; Grammar and API kept separate for PropertySelectors, 032.6; "Breaking" for every break, 032.1), with the `0.1.0-preview` entry marked Unreleased. Each package's `PackageReleaseNotes` links to its changelog. Tags are `propertyselectors-v<version>`, `queryshaper-v<version>` and `queryshaper-entityframeworkcore-v<version>`.
  - [x] At release: date each `0.1.0-preview` entry and tag the published commit with the three tags (done with the publish step below). **Done 2026-11-27:** entries dated 2026-11-27. Each tag marks the commit its package was built from: `propertyselectors-v0.1.0-preview` at `4f42a96`, and `queryshaper-v0.1.0-preview` and `queryshaper-entityframeworkcore-v0.1.0-preview` at `18f6b47` (the `0.2.0-a` fix).
- [x] Publish PropertySelectors first, since it has no dependencies. Publish QueryShaper against the released PropertySelectors version. **Done 2026-11-27:** all three `0.1.0-preview` packages are on nuget.org. The first QueryShaper push was rejected: nuget.org doesn't accept a release label that starts with a digit, so the `0.2.0-0` upper bound became `0.2.0-a` (032.7 note).
- [x] Turn on SDK package validation for each package after its first publish (decision 049.6). Set `EnablePackageValidation` and `PackageValidationBaselineVersion` to the last published version, so a pack fails on a breaking change. Raise the baseline at each release, and suppress an intended 0.x break explicitly (032). **Done 2026-11-27:** both are set in `src/Directory.Build.props` with baseline `0.1.0-preview`, and all three packs validate against the published packages. Restore now downloads the baselines from nuget.org, so don't raise the baseline to a version until nuget.org serves it.
- [x] Declare QueryShaper's PropertySelectors dependency as an explicit version range on the released minor (decisions 032, 039), so packing from the shared repository never depends on an unreleased in-repo version. **Done 2026-11-27:** the package declares `[0.1.0-preview, 0.2.0-a)` (pre-release bounds, see the 032 note), and the EF add-on declares the same range on QueryShaper (032.7 note). A pack-time target in `src/Directory.Build.targets` writes the range over the `>= version` that a `ProjectReference` would produce. Each project sets `PinnedReference`, `PinnedMinVersion` and `PinnedUpperBound`, and the pack fails if the minimum isn't the version it compiles against. Checked with a local-feed consumer of the add-on: it restores all three packages at `0.1.0-preview`.
- [x] Add a samples project: a minimal ASP.NET endpoint that uses QueryShaper end to end. **Done 2026-11-27:** `samples/QueryShaperSample/` (in the solution, so CI builds it; not packable). `POST /products/query` over an in-memory SQLite catalog: `ApplyPagedAsync` into a DTO with aggregate members, SQLite's member filter and unsortable types, a hidden member through `MemberRules<T>`, and request errors as a 400 with the error's `path`. `QueryShaperSample.http` holds 8 requests (3 results, 5 errors), all run against the app. Writing it found four things for the library:
  - [x] **The selector-form search is case-sensitive on SQLite** (and on PostgreSQL; SQL Server follows its collation). `ConfigureSearch<T>(["Name"])` builds `string.Contains`, which EF translates to `instr` on SQLite, so `phone` misses "Fold Phone X". The docs don't say so. Decide: document it as provider behaviour, or offer a case-insensitive option (the core can't use `EF.Functions`, 006). **Done 2026-11-27 (decision 050):** case-insensitive by default, `caseSensitive: true` to opt out, on every lookup-based entry point. Each lookup is `Contains(s) || ToLower().Contains(s.ToLowerInvariant())`, so nothing the old search matched is lost. SQLite folds ASCII only; SQL Server's default collation ignores case even when `caseSensitive` is set. Documented in `query-shaper.md` → "Base search". Tests: 13 in `BaseSearchTests`, 12 in `SearchCaseProviderTests` (three providers). The sample went back to `ConfigureSearch<Product>(["Name", "Description"])`.
  - [x] **`ApplyPaged` with no `order` pages in an undefined order.** EF logs "row limiting operator ('Skip'/'Take') without an 'OrderBy'". The docs tell callers of `Paginate` to order first, but a client request with no `order` reaches this through `IQueryShaper`. Options: document "order the source", or have `ApplyPaged` require an ordered source or a default order. The sample orders by `Id`, which a request's `order` replaces. **Done 2026-11-27 (decision 051):** `ConfigureDefaultOrder<T>`, used alone when a request has no order and as the tie-breaker after one; the EF add-on's `ApplyPagedAsync` falls back to the primary key; a caller-ordered source keeps its order; and with nothing to order by, `ApplyPaged`/`ApplyPagedAsync` throw `InvalidOperationException`. New `IQueryShaper.ApplyForPaging(source, request, fallbackOrder)`. Documented in `query-shaper.md` → "Default order". Tests: 23 in `DefaultOrderTests`, 9 in `DefaultOrderProviderTests` (three providers). The docs examples and the sample dropped their `.OrderBy(p => p.Id)`.
  - [x] **The docs' one-line endpoints return a bare array.** `query-shaper.md` ("Client requests", "Configuration") and the QueryShaper package README return `ApplyPaged`/`ApplyPagedAsync` straight from the endpoint, so the client never gets the counts (a `PaginatedList` serializes as an array). Show the wrapper there, or ship a response type. **Fixed in the docs 2026-11-27:** the six endpoint examples (`query-shaper.md` twice, both package READMEs, and the XML `<example>`s on `IQueryShaper` and `ApplyPagedAsync`) now wrap the page in `new { items = page, page.PageIndex, … }`, as "Pagination" already did, and order the source by `Id` first. Shipping a response type stays open as an option.
  - [x] **An unknown `condition` names a .NET type.** The binding error is "The JSON value could not be converted to System.Nullable\`1[Steverzag.QueryShaper.Filtering.FilterCondition]. (at 'condition' in this filter)". Something like "'Bigger' isn't a condition" would be clearer and wouldn't show the type name. **Fixed 2026-11-27:** the message was a symptom. The sample's global `JsonStringEnumConverter` replaced QueryShaper's own enum converter, which also let numbers through again (decision 041 note). The converter is now also on the request shapes' properties, which outrank the options. Tests: 7 in `JsonBindingTests` (all failed before), under a global converter with and without a camelCase policy. Through the sample, `"Bigger"` now gets "'Bigger' is not a FilterCondition. Use one of: …" and `"condition": 0` is rejected.
  - [x] (Small, found on the way) An order error's path is `$.direction`, not `$.order[0]`: `OrderParametersJsonConverter` doesn't relocate the path the way `FilterNodeJsonConverter` does. And the enum messages say "A OrderDirection" / "is not a OrderDirection". **Fixed 2026-11-27:** both converters relocate a nested error through `JsonText.Relocate`, so an order error's `Path` is `$.order[i]` and the message ends with `(at 'direction' in this order)`. A non-string order `field` now gets "A selector must be a string, not a number." instead of System.Text.Json's "could not be converted to System.String" (found while testing this). `NameOnlyEnumConverter` picks "a"/"an". Tests: `AnInvalidOrder_IsRejected` now checks whole messages (2 new cases), plus `AnOrderError_IsPlacedByThePathToItsOrder_AndTheMessage` (4) and `EnumMessages_UseTheRightArticle`.

### Feedback from the Shapely Shop demo (2026-11-28)
A query-shaper section: see [its roadmap](https://github.com/steverzag/query-shaper/blob/main/docs/ROADMAP.md).

### Feedback from the Shapely Lens demo (2026-12-07)
A query-shaper section: see [its roadmap](https://github.com/steverzag/query-shaper/blob/main/docs/ROADMAP.md).

### Release `0.2.0-preview` ✅ (2026-12-01)

The Shapely Shop fixes, released as one minor bump for all three packages. PropertySelectors and QueryShaper both had
breaks (the `SelectorType` → `PartType` rename, selector errors as `QueryRequestException`, search respecting the
member filter, and the rest listed under **Breaking** in their changelogs), so decision 032 bumps the minor. A
`0.1.0-preview.N` was ruled out: the published QueryShaper's `[0.1.0-preview, 0.2.0-a)` range would have accepted a
breaking PropertySelectors.
- [x] Version `0.2.0` in `src/Directory.Build.props`, shared by the three packages. QueryShaper pins PropertySelectors
  `[0.2.0-preview, 0.3.0-a)`, and the EF add-on pins QueryShaper over the same range.
- [x] Changelogs dated 2026-12-01, each naming its dependency range (and EF Core 9.0.10 for the add-on).
  PropertySelectors' grammar section is "Grammar 0.2", and `property-selectors.md` specifies grammar 0.2.
- [x] Packed against the `0.1.0-preview` baseline with the intended breaks suppressed; 4043 tests passing (2270
  PropertySelectors, 1254 QueryShaper, 519 provider).
- [x] Published to nuget.org in dependency order and tagged at `bedaa04`: `propertyselectors-v0.2.0-preview`,
  `queryshaper-v0.2.0-preview` and `queryshaper-entityframeworkcore-v0.2.0-preview`.
- [x] Package validation baseline raised to `0.2.0-preview` once nuget.org served it, and the `0.1.0-preview`
  `CompatibilitySuppressions.xml` files removed.
- [x] Move the Shapely Shop demo to `0.2.0-preview`, the first consumer of the breaks. **Done 2026-12-01:** all fixes
  held on PostgreSQL with no regressions; new findings N1–N5 are logged under the Shapely Shop section.

### Release QueryShaper `0.3.0-preview` (2026-12-01)

N1, N2, N3 and N5 from the demo's run against `0.2.0-preview`. N1 changes the exception type for a non-nullable
`IsEmpty`, so decision 032 bumps QueryShaper's minor; the EF add-on's range on it moves with it. PropertySelectors has
no changes and stays at `0.2.0-preview` (not republished), so the packages' versions diverge for the first time.
- [x] Shared `VersionPrefix` `0.3.0` in `src/Directory.Build.props`; `Steverzag.PropertySelectors.csproj` overrides it
  back to `0.2.0`. QueryShaper still pins PropertySelectors `[0.2.0-preview, 0.3.0-a)`; the EF add-on pins
  QueryShaper `[0.3.0-preview, 0.4.0-a)`.
- [x] Changelogs: QueryShaper's `[Unreleased]` dated as `[0.3.0-preview] - 2026-12-01`; a `0.3.0-preview` entry for
  the EF add-on (the grouped page caps through `ResolveGroupPage`, and the new range).
- [x] Packed against the `0.2.0-preview` baseline with no suppressions needed (N1's break is behavioural, not API);
  4111 tests passing (2270 PropertySelectors, 1292 QueryShaper, 549 provider).
- [x] Publish QueryShaper, then the EF add-on, and tag `queryshaper-v0.3.0-preview` and
  `queryshaper-entityframeworkcore-v0.3.0-preview`. No PropertySelectors tag. **Done 2026-12-01**, tags at `4728ba5`.
- [x] Raise `PackageValidationBaselineVersion` once nuget.org serves them. It's shared, so PropertySelectors needs its
  own baseline (`0.2.0-preview`) set in its project at the same time. **Done 2026-12-01:** the shared baseline is
  `0.3.0-preview` and `Steverzag.PropertySelectors.csproj` sets `0.2.0-preview`; all three packs validate. When
  PropertySelectors next releases, raise its own baseline (or drop the override if the versions line up again).
- [x] Move the Shapely Shop demo to QueryShaper `0.3.0-preview`: drop its filter recombination (N2) and its
  `Take(5000)` (N3), set `OrderNulls` (N5), and recheck N1's error path. **Done 2026-12-01:** all held up; new N6.

### Release PropertySelectors `0.3.0-preview`, QueryShaper `0.4.0-preview` (2026-12-01)

Null propagation (decision 076, Shapely Shop findings N4 and N6). It changes declared and built types, a grammar change
under decision 032, so PropertySelectors' minor moves (grammar 0.3), and QueryShaper, which pins that minor, moves
too; the EF add-on's range follows QueryShaper. The packages' versions stay apart: PropertySelectors 0.3, the
QueryShaper packages 0.4.
- [x] Shared `VersionPrefix` `0.4.0`; `Steverzag.PropertySelectors.csproj` overrides it to `0.3.0`. QueryShaper pins
  PropertySelectors `[0.3.0-preview, 0.4.0-a)`; the EF add-on pins QueryShaper `[0.4.0-preview, 0.5.0-a)`.
- [x] Changelogs dated 2026-12-01: PropertySelectors `[0.3.0-preview]` (Breaking, Grammar 0.3, API, Fixed),
  QueryShaper `[0.4.0-preview]`, and an EF add-on entry for the new range. `property-selectors.md` specifies grammar
  0.3.
- [x] Packed against the current baselines (PropertySelectors `0.2.0-preview`, the others `0.3.0-preview`) with no
  suppressions: the API only gains members; the type changes are behavioural. 4185 tests passing (2328
  PropertySelectors, 1299 QueryShaper, 558 provider).
- [x] Publish PropertySelectors, then QueryShaper, then the EF add-on, and tag `propertyselectors-v0.3.0-preview`,
  `queryshaper-v0.4.0-preview` and `queryshaper-entityframeworkcore-v0.4.0-preview`. **Done 2026-12-01**, tags at
  `268d82b`.
- [x] Once nuget.org serves them, raise the baselines: the shared one to `0.4.0-preview`, PropertySelectors' own to
  `0.3.0-preview`. **Done 2026-12-01:** all three packs validate.
- [x] Move the Shapely Shop demo to these versions: round its five nullable columns in SQL again (N6), check that its
  optional navigations are declared nullable (`Shipment? Shipment`) so N4 applies, and recheck its maps for
  "Make the destination nullable". **Done 2026-12-01:** N4 and N6 hold up against PostgreSQL, with no regressions
  and no new findings. Its DTOs were already nullable, so no map was rejected, and `Order.Shipment` was already
  `Shipment?`. The five columns round in SQL again (`…|$FN_MATH_ROUND(n)`). With `OrderNulls = Last`, nulls sort after
  values in both directions, and `IsEmpty` counts match direct SQL. Noted, by design: `SelectorContinuations.ChainType`
  is a `System.Type`, so after `Reviews|$FN_ELM_FIRST|Customer.` it reads `Customer`, not `Customer?`; the value
  after it is still treated as possibly null.

### Grammar 0.4: functions by name (decision 077)

Accepted 2026-12-01. `$FN_` tokens are replaced by names with required `()`
(`Reviews|OrderByDescending(CreatedAt)|First()|Stars`); `|` stays. Breaking: PropertySelectors `0.4.0`, QueryShaper
and the EF add-on `0.5.0`.
- [x] Decision 077 with the name table (2026-12-01).
- [x] Grammar 0.4 spec in `property-selectors.md` (Quick look, Grammar, Function catalog table) (2026-12-01).
- [x] A one-off rewrite script (not shipped): `lab/Tools/Rewrite-FunctionTokens.ps1` (2026-12-01). Tokens → names,
  missing `()` added, `STR_LENGTH` → `Length`, `SelectorDefaults` concatenations get `()`; dry run by default, lists
  what needs a person. Dry run: 1,781 rewrites in 124 files. Run it with `-Apply` as the first implementation step,
  then work through its report; delete it after the demo is migrated.
- [x] Parser (2026-12-01): function = identifier + `(` (chains, arithmetic tokenizer, completion's open-function
  detection); `$` reserved everywhere outside quotes, with the old-syntax hint (`LegacySyntax`); `.` before a call
  ("A function can't follow '.'") and after one rejected with the piped form; hints for a missing `()` and for a
  property written as a call (generic form, not under an active member filter); `@Name()` is "an escaped name is
  never a function". 32 tests in `FunctionSyntaxTests`; `ReservedDollarTests` rewritten for 0.4.
- [x] Registry (2026-12-01): names are identifiers (not `true`/`false`); one owner per name whatever the signatures;
  every public `Register`/`RegisterAssembly` loads the built-ins first, and writes go through one lock; a built-in's
  name throws "'Round' is a built-in function. Rename yours, or register it with Replace = true to keep it." unless
  `FunctionOptions.Replace` / `SelectorTokenAttribute.Replace` is set; `Replace` never takes over another app
  registration; names that differ only by case are rejected; registering the same table or types again (also
  `RegisterAssembly` on the library itself) does nothing, and table equality ignores `Replace`. 10 tests in
  `FunctionNameOwnershipTests`; the takeover tests use stand-in built-ins under test-only names (internal
  `RegisterAsBuiltIn`) so the real ones stay intact for parallel tests.
- [x] `SelectorDefaults` holds the names (`FunctionStart`, `ComplexSelectorStart`, `StringLength` removed);
  `ToString()` always writes `()`; `Greatest`/`Least`; `STR_LENGTH` removed (selector and helper deleted); the
  ThenBy message and QueryShaper's "aggregate it" suggestion write `()` (2026-12-01).
- [x] Completions (2026-12-01): `FunctionMatch.Text` is what to write after `|`, `Round()` when nothing is left to
  write or `Round(` when arguments follow; `FunctionCatalog` docs say name, not token.
- [x] Tests rewritten (2026-12-01): the script, then by hand what it listed (bare names that need `()`, positions
  shifted by the shorter names, messages that quote the written text). 2378 PropertySelectors, 1299 QueryShaper and
  558 provider tests pass. `SelectorCompletionTests` compared function counts across two `Next` calls while other
  test classes register functions in parallel (1 in ~10 runs after the change, 0 in 15 before); it now compares the
  built-ins only.
- [x] Docs (2026-12-01): the prose the script listed in `property-selectors.md` (the `Add…` and `Diff…` names, the
  piped/static table, null propagation, errors), "Extending: custom functions" rewritten for names, ownership and
  `Replace`, the metadata section for `FunctionMatch.Text`; `query-shaper.md`'s date differences; XML docs that still
  said "token" or used old names; the date-subtraction error now suggests `DiffHours`, … (it named `DT_DIFFHOURS`).
  The grammar section says "implemented, not yet published".
- [x] Changelogs (2026-12-01): `[Unreleased]` entries in the three packages (PropertySelectors: Breaking, Grammar 0.4,
  API, New function names; QueryShaper: Breaking, pinned by a test that an old-form request is reported at the field
  with the name to write; EF add-on: the range moves). Versions, pins and baselines are left for the release step.
- [x] Found on the way (2026-12-01): `SelectorRegistry.Snapshot()` copied the `ConcurrentDictionary` through LINQ,
  which sizes the array before copying, so `FunctionCatalog.All` / `After` / `Next` threw `ArgumentException` when a
  function was registered on another thread at the same time (about 1 run in 20 of the test suite, whose classes
  register test functions in parallel; `PropertiesExplorerTests`, `SelectorCompletionTests`). Present before 077.
  Now `Entries.ToArray()`, an atomic snapshot: 0 failures in 40 runs. Listed under Fixed.
- [x] Release (below), then move Shapely Shop (its `friendlySelectors.ts` shrinks to `|` ↔ `.` or goes). **Done
  2026-12-02:** no regressions on PostgreSQL (N4–N6 counts match SQL again, 90/90 non-mutating `.http` requests, 54
  demo tests); old-form text is a 400 with the hint at the field's path everywhere, never a 500. The rewrite script
  changed 135 tokens in 15 files; `friendlySelectors.ts` keeps only the `|` ↔ `.` mapping (302 → 97 lines), since a
  function after `.` is rejected. Repros in `ShapelyShop/docs/FINDINGS.md` → "New findings against 0.5.0-preview":
  - [x] **N7. `Max(x)` on a scalar doesn't point to `Greatest`** (error message). `Subtotal|Max(1)` gives "Max must be
    applied to a collection, not a decimal". Grammar 0.3's `MATH_MAX` was commonly called Max, so this is the likeliest
    mistake. Expected: "… For the larger of two values, write 'Subtotal|Greatest(1)'." (`Least` for `Min`).
  - [x] **N8. The old-syntax hint drops the arguments** (error message). `Subtotal|$FN_MATH_MAX(1)` → "Write
    'Greatest()'", itself invalid; `$FN_MATH_ROUND(2)` → "Write 'Round()'", valid but rounds to 0 digits. Expected:
    keep the arguments when `(` follows the token ("Write 'Greatest(1)'").
  - [x] **N9. `FunctionDescriptor.Token` holds a name** (naming). Next to `FunctionMatch.Text` (`Round(`), it reads as
    a leftover of the tokens. Suggested: `Name`, with `Token` as an obsolete alias for a release.
    **Done 2026-12-02 (N7–N9, `[Unreleased]` in the PropertySelectors changelog):** `Max` / `Min` on a single value end
    with "For the larger of two values, write 'Greatest(1)'." (`Least` for `Min`), only when `Greatest` / `Least`
    accept the value; the message keeps "'Max(1)'" without the piped text, and the full selector follows in the
    position suffix. The old-syntax hint keeps the arguments (`Write 'Round(2)'`), or writes `Greatest(…)` when they
    use the old syntax too or the `(` is never closed. `FunctionDescriptor.Name`, with `Token` (get and init) as an
    obsolete alias; package validation passes against `0.4.0-preview` with no suppressions. Tests: 8 in
    `AggregationSelectorTests`, 12 more `ReservedDollarTests` cases, 1 in `FunctionCatalogTests`; 2411 PropertySelectors
    and 1301 QueryShaper tests pass.
  - [x] ~~**Stored selectors can't be rewritten by a script**~~ (doc gap). The demo's saved view held
    `Orders|$FN_AGGR_COUNT`. **Dropped 2026-12-02:** the demo's legacy views are being deleted, so no migration note.
  - Script feedback (no action, script deleted): it read a bare string literal as a lookup, but in request arrays
    (`aggregates: ['$FN_AGGR_COUNT']`) it was a selector, so 12 became `'Count'` instead of `'Count()'`; and in prose
    it wrote `DiffDays()` for functions that need arguments.

### Release PropertySelectors `0.4.0-preview`, QueryShaper `0.5.0-preview` (2026-12-02)

Grammar 0.4 (decision 077). A grammar break under decision 032, so PropertySelectors' minor moves, QueryShaper, which
pins that minor, moves too, and the EF add-on's range follows QueryShaper. The versions stay one minor apart.
- [x] Shared `VersionPrefix` `0.5.0`; `Steverzag.PropertySelectors.csproj` overrides it to `0.4.0`. QueryShaper pins
  PropertySelectors `[0.4.0-preview, 0.5.0-a)`; the EF add-on pins QueryShaper `[0.5.0-preview, 0.6.0-a)` (checked in
  the packed nuspecs).
- [x] Changelogs dated 2026-12-02: PropertySelectors `[0.4.0-preview]`, QueryShaper `[0.5.0-preview]`, and the EF
  add-on `[0.5.0-preview]` with its EF Core version and range. `property-selectors.md` says grammar 0.4 shipped;
  `query-shaper.md`'s status names `0.5.0-preview`.
- [x] Packed against the current baselines (PropertySelectors `0.3.0-preview`, the others `0.4.0-preview`).
  PropertySelectors needs `CompatibilitySuppressions.xml` for the three intended removals (CP0002 on
  `SelectorDefaults.ComplexSelectorStart`, `FunctionStart` and `StringLength`, listed under Breaking); the QueryShaper
  packages validate with none. 4249 tests passing (2390 PropertySelectors, 1301 QueryShaper, 558 provider).
- [x] Publish PropertySelectors, then QueryShaper, then the EF add-on, and tag `propertyselectors-v0.4.0-preview`,
  `queryshaper-v0.5.0-preview` and `queryshaper-entityframeworkcore-v0.5.0-preview`. **Done 2026-12-02**, tags at
  `ec00214`.
- [x] Once nuget.org serves them, raise the baselines: the shared one to `0.5.0-preview`, PropertySelectors' own to
  `0.4.0-preview`, and delete PropertySelectors' `CompatibilitySuppressions.xml`. **Done 2026-12-02:** all three
  packs validate with no suppressions.
- [x] Delete `lab/Tools/Rewrite-FunctionTokens.ps1` once the demo is migrated. **Done 2026-12-02**; it's in git
  history if a saved-text migration ever needs it.

### Release PropertySelectors `0.5.0-preview`, QueryShaper `0.6.0-preview` (2026-12-03)

Grammar 0.5: conditions (decision 079) and `If` / `Switch` (decision 080), from "Before 1.0" below. Additive under
032, but a minor (079.10, and new built-in names under 077.8). QueryShaper pins the new PropertySelectors minor, so it
moves too, and the EF add-on's range follows. Nothing breaks.
- [x] Shared `VersionPrefix` `0.6.0`; `Steverzag.PropertySelectors.csproj` overrides it to `0.5.0`. QueryShaper pins
  PropertySelectors `[0.5.0-preview, 0.6.0-a)`; the EF add-on pins QueryShaper `[0.6.0-preview, 0.7.0-a)` (checked in
  the packed nuspecs).
- [x] Changelogs dated 2026-12-03: PropertySelectors `[0.5.0-preview]`, QueryShaper `[0.6.0-preview]`, and the EF
  add-on `[0.6.0-preview]` (no changes of its own). `property-selectors.md` specifies grammar 0.5; `query-shaper.md`'s
  status names `0.6.0-preview`.
- [x] Packed against the current baselines (PropertySelectors `0.4.0-preview`, the others `0.5.0-preview`); all three
  validate with no suppressions (`FunctionDescriptor.Token` is obsolete, not removed). 4761 tests passing (2668
  PropertySelectors, 1340 QueryShaper, 753 provider).
- [x] Publish PropertySelectors, then QueryShaper, then the EF add-on, and tag `propertyselectors-v0.5.0-preview`,
  `queryshaper-v0.6.0-preview` and `queryshaper-entityframeworkcore-v0.6.0-preview`. **Done 2026-12-03**, tags at
  `b9fecab`.
- [x] Once nuget.org serves them, raise the baselines: the shared one to `0.6.0-preview`, PropertySelectors' own to
  `0.5.0-preview`. **Done 2026-12-03:** all three packs validate with no suppressions.

### Release PropertySelectors `0.6.0-preview`, QueryShaper `0.7.0-preview` (2026-12-03)

Cursor (keyset) paging (decision 081) and the namespaces by scenario (decision 082), both from "Before 1.0" below.
Breaking in all three packages (082 moves types between namespaces; no behaviour change), so each one moves a minor:
PropertySelectors to 0.6, QueryShaper and the EF add-on to 0.7. Grammar unchanged (0.5).
- [x] Shared `VersionPrefix` `0.7.0`; `Steverzag.PropertySelectors.csproj` overrides it to `0.6.0`. QueryShaper pins
  PropertySelectors `[0.6.0-preview, 0.7.0-a)`; the EF add-on pins QueryShaper `[0.7.0-preview, 0.8.0-a)` (checked in
  the packed nuspecs).
- [x] Changelogs dated 2026-12-03: PropertySelectors `[0.6.0-preview]`, QueryShaper `[0.7.0-preview]` and the EF
  add-on `[0.7.0-preview]`. `query-shaper.md`'s status names `0.7.0-preview`.
- [x] Packed (Release) against the current baselines (PropertySelectors `0.5.0-preview`, the others `0.6.0-preview`):
  all three validate, with each package's `CompatibilitySuppressions.xml` covering only the namespace moves (CP0001,
  and CP0002 / CP0006 for members whose signatures name a moved type). 4947 tests passing (2668 PropertySelectors,
  1439 QueryShaper, 840 provider).
- [x] Publish PropertySelectors, then QueryShaper, then the EF add-on, and tag `propertyselectors-v0.6.0-preview`,
  `queryshaper-v0.7.0-preview` and `queryshaper-entityframeworkcore-v0.7.0-preview`. **Done 2026-12-03**, tags at
  `00233fa`.
- [x] Once nuget.org serves them, raise the baselines (the shared one to `0.7.0-preview`, PropertySelectors' own to
  `0.6.0-preview`) and delete the three `CompatibilitySuppressions.xml`. **Done 2026-12-03:** all three packs validate
  with no suppressions.
- [x] Update the Shapely Shop demo to the new packages and namespaces. **Done 2026-12-04.**

### Release PropertySelectors `0.7.0-preview`, QueryShaper `0.8.0-preview` (2026-12-04)

Request variables and tables (decision 083: `SelectorNames` and `:name` in PropertySelectors, `let` and
`TableRequest` in QueryShaper) and the method names of decision 086, shipped together so clients migrate once.
Additive in all three packages (the old names and the `Group*` API stay as `[Obsolete]` forwarders), but released as
minors: PropertySelectors adds grammar (0.6), as 079 did, and QueryShaper's range moves with it.
- [x] Shared `VersionPrefix` `0.8.0`; `Steverzag.PropertySelectors.csproj` overrides it to `0.7.0`. QueryShaper pins
  PropertySelectors `[0.7.0-preview, 0.8.0-a)`; the EF add-on pins QueryShaper `[0.8.0-preview, 0.9.0-a)`.
- [x] Changelogs dated 2026-12-04: PropertySelectors `[0.7.0-preview]`, QueryShaper `[0.8.0-preview]` and the EF
  add-on `[0.8.0-preview]`. `query-shaper.md`'s status names `0.8.0-preview`; `property-selectors.md` names grammar
  0.6.
- [x] Pack (Release) against the current baselines (PropertySelectors `0.6.0-preview`, the others `0.7.0-preview`)
  and check the nuspecs' ranges; no suppressions expected, since everything is additive.
- [x] Publish PropertySelectors, then QueryShaper, then the EF add-on, and tag `propertyselectors-v0.7.0-preview`,
  `queryshaper-v0.8.0-preview` and `queryshaper-entityframeworkcore-v0.8.0-preview`. **Done 2026-12-04**, tags at
  `eb3ef06`.
- [x] Once nuget.org serves them, raise the baselines: the shared one to `0.8.0-preview`, PropertySelectors' own to
  `0.7.0-preview`. **Done 2026-12-04.**
- [x] Update the Shapely Shop demo to the new packages and names (`TableRequest`, `Page`, `Complete`). **Done
  2026-12-04:** passes on PostgreSQL; new findings N10–N12 are logged under the Shapely Shop section.

### Release PropertySelectors `0.8.0-preview`, QueryShaper `0.9.0-preview` (2026-12-05)

Function sets (PropertySelectors) with QueryShaper's in-memory functions and `Previous(n)` / `Next(n)` (decision 088),
named sources and unions (089), `Validate` (087) and the in-memory null fix for string filters. Additive in all three
packages; PropertySelectors' grammar stays 0.6, but it's released as a minor because QueryShaper's range moves with it.
- [x] Shared `VersionPrefix` `0.9.0`; `Steverzag.PropertySelectors.csproj` overrides it to `0.8.0`. QueryShaper pins
  PropertySelectors `[0.8.0-preview, 0.9.0-a)`; the EF add-on pins QueryShaper `[0.9.0-preview, 0.10.0-a)`.
- [x] Changelogs dated 2026-12-05: PropertySelectors `[0.8.0-preview]`, QueryShaper `[0.9.0-preview]` and the EF
  add-on `[0.9.0-preview]`. `query-shaper.md`'s status names `0.9.0-preview`; `property-selectors.md` notes grammar
  0.6 is unchanged.
- [x] Pack (Release) against the current baselines (PropertySelectors `0.7.0-preview`, the others `0.8.0-preview`)
  and check the nuspecs' ranges; no suppressions expected, since everything is additive.
- [x] Publish PropertySelectors, then QueryShaper, then the EF add-on, and tag `propertyselectors-v0.8.0-preview`,
  `queryshaper-v0.9.0-preview` and `queryshaper-entityframeworkcore-v0.9.0-preview`. **Done 2026-12-05**, tags at
  `a974db5`.
- [x] Once nuget.org serves them, raise the baselines: the shared one to `0.9.0-preview`, PropertySelectors' own to
  `0.8.0-preview`. **Done 2026-12-05.**
- [x] Update the Shapely Shop demo to the new packages. **Done 2026-12-05** (on `0.10.0-preview`, see the Shapely Shop section).

### Release PropertySelectors `0.9.0-preview`, QueryShaper `0.10.0-preview` (2026-12-05)

Relations between named sources (decision 090): `SelectorMembers` and `MemberFilter.WithMembers` in PropertySelectors,
`AddRelationMany` / `AddRelationOne` and `MaxRelationDepth` in QueryShaper; plus `FunctionSet.Hint` and the "can't be
used here" message (Shapely Shop finding N13). Additive in all three packages; grammar stays 0.6. PropertySelectors
is released as a minor because QueryShaper's range moves with it; the EF add-on has no changes of its own.
- [x] Shared `VersionPrefix` `0.10.0`; `Steverzag.PropertySelectors.csproj` overrides it to `0.9.0`. QueryShaper pins
  PropertySelectors `[0.9.0-preview, 0.10.0-a)`; the EF add-on pins QueryShaper `[0.10.0-preview, 0.11.0-a)`.
- [x] Changelogs dated 2026-12-05: PropertySelectors `[0.9.0-preview]`, QueryShaper `[0.10.0-preview]` and the EF
  add-on `[0.10.0-preview]`. `query-shaper.md`'s status names `0.10.0-preview`; `property-selectors.md` notes grammar
  0.6 is unchanged.
- [x] Pack (Release) against the current baselines (PropertySelectors `0.8.0-preview`, the others `0.9.0-preview`)
  and check the nuspecs' ranges; no suppressions expected, since everything is additive.
- [x] Publish PropertySelectors, then QueryShaper, then the EF add-on, and tag `propertyselectors-v0.9.0-preview`,
  `queryshaper-v0.10.0-preview` and `queryshaper-entityframeworkcore-v0.10.0-preview`. **Done 2026-12-05**, tags at
  `ab0c02f`.
- [x] Once nuget.org serves them, raise the baselines: the shared one to `0.10.0-preview`, PropertySelectors' own to
  `0.9.0-preview`. **Done 2026-12-05.**
- [x] Update the Shapely Shop demo to the new packages. **Done 2026-12-05** (on `0.10.0-preview`, see the Shapely Shop section).

### Release PropertySelectors `0.10.0-preview`, QueryShaper `0.11.0-preview` (2026-12-06)

Joins (decision 091), the table request's `dataSource` (092), and row sets, blends and conversions (093) in
QueryShaper; the casts (093.13) in PropertySelectors; the `MappedOnly` fix in the EF add-on (Shapely Shop finding
N14). PropertySelectors is additive, with grammar 0.7 for the five cast names. QueryShaper breaks the table request's
JSON and removes `TableRequest.Source` / `Union` and `UnionBranch.Source` (092, upgrade notes in its changelog). The
EF add-on is additive; its range moves with QueryShaper's, since it reads `JoinRow` and calls `QueryTableAsync`.
- [x] Shared `VersionPrefix` `0.11.0`; `Steverzag.PropertySelectors.csproj` overrides it to `0.10.0`. QueryShaper pins
  PropertySelectors `[0.10.0-preview, 0.11.0-a)`; the EF add-on pins QueryShaper `[0.11.0-preview, 0.12.0-a)`.
- [x] Changelogs dated 2026-12-06: PropertySelectors `[0.10.0-preview]`, QueryShaper `[0.11.0-preview]` and the EF
  add-on `[0.11.0-preview]`. `query-shaper.md`'s status names `0.11.0-preview`; `property-selectors.md` names grammar
  0.7.
- [x] Pack (Release) against the current baselines (PropertySelectors `0.9.0-preview`, the others `0.10.0-preview`)
  and check the nuspecs' ranges; QueryShaper's `CompatibilitySuppressions.xml` covers the members 092 removed, and
  nothing else should need a suppression.
- [x] Publish PropertySelectors, then QueryShaper, then the EF add-on, and tag `propertyselectors-v0.10.0-preview`,
  `queryshaper-v0.11.0-preview` and `queryshaper-entityframeworkcore-v0.11.0-preview`. **Done 2026-12-06**, tags at
  `39d62de`.
- [x] Once nuget.org serves them, raise the baselines: the shared one to `0.11.0-preview`, PropertySelectors' own to
  `0.10.0-preview`; delete QueryShaper's `CompatibilitySuppressions.xml`. **Done 2026-12-06.**
- [x] Update the Shapely Shop demo to the new packages and move its requests to `dataSource`. **Done 2026-12-06**
  (see "Against `0.11.0-preview`" in the Shapely Shop section; new findings N15–N18).

### Release QueryShaper `0.12.0-preview` (2026-12-06)
A query-shaper section: see [its roadmap](https://github.com/steverzag/query-shaper/blob/main/docs/ROADMAP.md).

### Release QueryShaper `0.12.1-preview` (2026-12-07)
A query-shaper section: see [its roadmap](https://github.com/steverzag/query-shaper/blob/main/docs/ROADMAP.md).

### Release QueryShaper `0.13.0-preview` (2026-12-07)
A query-shaper section: see [its roadmap](https://github.com/steverzag/query-shaper/blob/main/docs/ROADMAP.md).

### Release PropertySelectors `0.10.1-preview`, QueryShaper `0.14.0-preview` (2026-12-08)

The Shapely Lens findings against `0.13.0-preview` (R2–R5, R11–R17). A minor for QueryShaper: it drops `net9.0`
(decision 094) and a bad describe `depth` is a 400 where it threw; the rest is additive. PropertySelectors gets a
patch for `SelectorMembers.AddUnavailable` (R11). The EF add-on moves to EF Core 10 with QueryShaper's minor and needs
its new `QueryCursorTableAsync` (R17).
- [x] Shared `VersionPrefix` `0.14.0`; PropertySelectors' override `0.10.1`. QueryShaper's range on PropertySelectors
  becomes `[0.10.1-preview, 0.11.0-a)`; the EF add-on pins QueryShaper `[0.14.0-preview, 0.15.0-a)`.
- [x] Changelogs dated 2026-12-08: PropertySelectors `[0.10.1-preview]`, QueryShaper `[0.14.0-preview]` (Breaking,
  upgrade notes from 0.13) and the EF add-on `[0.14.0-preview]`. `query-shaper.md`'s status names `0.14.0-preview`.
- [x] Packed (Release) into `artifacts/` against the `0.10.0-preview` / `0.13.0-preview` baselines, with R2's
  `CompatibilitySuppressions.xml` (PKV006, the dropped `net9.0`) in QueryShaper and the EF add-on, nuspec ranges checked (QueryShaper and the EF add-on `lib/net10.0`, PropertySelectors `lib/net9.0`); tests
  passing in Release (2847 PropertySelectors, 1841 QueryShaper, 1362 provider).
- [x] Publish PropertySelectors, then QueryShaper, then the EF add-on, and tag `propertyselectors-v0.10.1-preview`,
  `queryshaper-v0.14.0-preview` and `queryshaper-entityframeworkcore-v0.14.0-preview`. **Done 2026-12-08**, tags at
  `66f07e6`.
- [x] Once nuget.org serves them, raise the baselines: PropertySelectors to `0.10.1-preview`, the shared one to
  `0.14.0-preview`. **Done 2026-12-08**: the PKV006 suppressions are removed (both baselines are `net10.0` now, and
  validation flags them as unnecessary); all three pack clean against the new baselines.
- [x] Brief the demo's session (`shapely-lens`) to move to QueryShaper + EF `0.14.0-preview` (.NET 10), rerun its 22
  saved reports, and adopt `AddScopedQueryShaper` (dropping `ReportShaper` and `CheckUnion`), the async WebEvents
  source, row set descriptions and `depth: 0`.
  **Sent 2026-12-08** (`docs/demos/shapely-lens-0.14-brief.md`). **Reported 2026-12-08:** no regressions, every item
  adopted, one new finding (R18); see "Against `0.14.0-preview`" in the Shapely Lens section.
- [x] Notify the shop's session (`shapley-shop`) as a regression check, with the EF Core `10.0.14` → `10.0.15` bump.
  **Sent 2026-12-08** (`docs/demos/shapely-shop-0.14-note.md`). **Clean, 2026-12-08:** EF Core (+Relational, Design)
  raised to 10.0.15, Npgsql 10.0.3 still resolves; the C# compiled unchanged; tests 124/124, `.http` 148/148 on
  PostgreSQL. No breaking change applies (describe depth fixed at 1–3 server-side; one context). No new API adopted:
  none replaces hand-written code. No regressions, no new findings (see "Against `0.14.0-preview`" in its FINDINGS.md).

### Release PropertySelectors `0.11.0-preview`, QueryShaper `0.15.0-preview` (2026-12-09)

The `[Unreleased]` work, shipped before the prerelease sprint (owner's call, 2026-12-09). A minor for
PropertySelectors: Grammar 0.8 (`DateTimeOffset("…")`, `ToDateOnly()`; a built-in name can collide with an app's
custom function) and error positions in the non-generic form. A minor for QueryShaper: date literal columns and
`groupBy` keys filled in after reading, `DateTimeOffset` literals in union branches sent at UTC (both partly
Breaking), `IQueryShaper.Limits` (R18). The EF add-on moves with QueryShaper's minor and has no change of its own.
- [x] Shared `VersionPrefix` `0.15.0`; PropertySelectors' override `0.11.0`. QueryShaper's range on PropertySelectors
  becomes `[0.11.0-preview, 0.12.0-a)` (its union fix needs Grammar 0.8's literal); the EF add-on pins QueryShaper
  `[0.15.0-preview, 0.16.0-a)`.
- [x] Changelogs dated 2026-12-09: PropertySelectors `[0.11.0-preview]`, QueryShaper `[0.15.0-preview]` (Breaking,
  upgrade notes inline) and the EF add-on `[0.15.0-preview]`. `query-shaper.md`'s status names `0.15.0-preview`;
  `property-selectors.md`'s grammar section names the release that ships 0.8.
- [x] Packed (Release) into `artifacts/` against the `0.10.1-preview` / `0.14.0-preview` baselines, package validation
  clean, nuspec ranges checked (QueryShaper and the EF add-on `lib/net10.0`, PropertySelectors `lib/net9.0`); tests
  passing in Release (2978 PropertySelectors, 1868 QueryShaper).
- [x] Provider tests in Release (SQLite, SQL Server, PostgreSQL in containers): 1500 passing, none skipped
  (2026-12-09).
- [x] Commit, then publish PropertySelectors, then QueryShaper, then the EF add-on, and tag
  `propertyselectors-v0.11.0-preview`, `queryshaper-v0.15.0-preview` and
  `queryshaper-entityframeworkcore-v0.15.0-preview`. **Done 2026-12-09** (release commit `37fbf0b`).
- [x] Once nuget.org serves them, raise the baselines (PropertySelectors to `0.11.0-preview`, the shared one to
  `0.15.0-preview`), repack clean, and update section 2's snapshot. **Done 2026-12-09:** all three pack clean against
  the new baselines, no suppressions needed.
- [x] Brief the demos' sessions (`shapely-lens`, `shapely-shop`) as a regression check: Lens reruns its 22 saved
  reports and can replace its `DescribeSources(depth: 1)[0].Fields.Limits` read with `IQueryShaper.Limits` (R18).
  **Sent 2026-12-09** (`docs/demos/shapely-lens-0.15-brief.md`, `docs/demos/shapely-shop-0.15-note.md`).
  **Shop clean, 2026-12-09:** no regressions, no new findings (see "Against `0.15.0-preview`" in the Shapely Shop
  section). **Lens reported 2026-12-09:** no regressions, R18 and every item adopted, two new findings (R19, R20);
  see "Against `0.15.0-preview`" in the Shapely Lens section.

### Prerelease sprint (opened 2026-12-09)

A review of both libraries before the production release, done theme by theme. **Everything here is open for
discussion:** the themes are the agenda, and the items under each are starting points found in the code and the
docs, not decisions. Each item that leads to a change gets its own decision in `decisions.md`. A theme is closed when
each of its items is decided, built or dropped. Themes 1–6 were raised by the owner; 7–11 were added for
consideration.

Before starting: the `[Unreleased]` work (PropertySelectors Grammar 0.8 with `DateTimeOffset("…")` and `ToDateOnly()`;
QueryShaper's date literal columns and keys, `DateTimeOffset` union slots at UTC and `IQueryShaper.Limits`) either
ships as its own preview first or ships with the sprint's breaking changes. **Decided 2026-12-09: it ships first**
(see "Release PropertySelectors `0.11.0-preview`, QueryShaper `0.15.0-preview`" above).

**1. Leftovers: remove what's obsolete or unused.**
Since every package is still `0.x`, removing these is allowed (decision 032's grammar contract and the upgrade notes
still apply: each removal is listed under **Breaking**, with notes back to the release that obsoleted it).
- [x] The `$FN_` token syntax: `LegacySyntax` (the old token → name table) and `SelectorDefaults.LegacyFunctionStart`.
  Decide whether a `$FN_` selector still gets a hint ("write `Average()`") or is just an unknown token.
- [x] `FunctionCatalog`'s obsolete token member (Grammar 0.4) and `MemberFilter`'s obsolete completion methods.
- [x] QueryShaper's obsolete API: the `Group*` family (`GroupRequest`, `GroupedQuery` and its types, the
  `Aggregating` forwarders, `IQueryShaper`'s group members, `Paginate…Grouped` and the EF add-on's async one), the
  old `Apply…` names (decision 086) in filtering, ordering and paging, and the `IQueryShaper` members that moved to
  `IQueryShaperPipeline`. About 45 `[Obsolete]` members across the three packages.
  **Done 2026-12-09 (decision 095, owner: "remove them all"):** every `[Obsolete]` member and type in the three
  packages is gone, and so is the `$FN_` hint (`$` stays reserved, with the generic error at the same position;
  `LegacySyntax.cs` becomes `ReservedSyntax.cs`). `IQueryShaper`'s `Search` / `Filter` / `Order` / `Query` lose their
  forwarding default bodies; `Complete`'s default throws `NotSupportedException`; `QueryShaperPipeline.For` throws for
  a shaper without `IQueryShaperPipeline`. The grouped planner's two wordings became the table's. Tests: the
  obsolete-only files removed (`GroupedRequestTests`, `GroupedRequestProviderTests`, `ObsoleteNamesTests`,
  `ObsoleteNextTests`, the `Token` test), `GroupPageSizeTests` and the mixed ones moved to the table API, the old
  syntax cases folded into `ReservedDollarTests`. 2960 PropertySelectors, 1824 QueryShaper and 1476 provider tests
  pass. Package validation passes with `CompatibilitySuppressions.xml` in each package (CP0001 / CP0002 for the
  removals only). Changelogs `[Unreleased]` with old → new tables.
- [x] Code that's no longer reached: a sweep for internal types and members with no callers outside their tests,
  test helpers kept for removed features, and `CompatibilitySuppressions.xml` entries that the removals make
  unnecessary.
  **Done 2026-12-09:** the unused-code analyzers (IDE0051/52/60, IDE0005, CA1812/1823) on a scratch copy of `src`
  and `tests`, plus a scan for names declared in `src` and used nowhere else. Removed: the date selectors'
  `CreateDateComponentAccess` and its helper (date parts go through member access), `InMemorySplit.Step`'s unused
  `type` parameter, and 24 unnecessary `using`s in 20 files. Kept as test hooks: `MemberFilter.AllowedMembers` and
  `SelectorRegistry.RegisterAsBuiltIn` (only tests call them). Checked and in use: the JSON converters (attributes),
  `DefaultQueryShaperFactory` (DI), `ParameterHolder<T>` (reflection), the row and key slots (read by name in
  expressions). No unused private members, no leftover test helpers, no older suppression entries. All tests pass
  (2960, 1824, 1476). `SelectResult` / `SelectValue` stay (the trusted `SelectValues` returns them): for theme 4.
- [x] The docs: upgrade notes and old-name mentions in `property-selectors.md`, `query-shaper.md` and the package
  READMEs. Decide whether upgrade notes older than the last preview move to the changelogs only.
  **Done 2026-12-09 (095.5):** the upgrade notes stay in the changelogs; `query-shaper.md` drops "From
  `GroupRequest`" and the `aggregates` cap mention, `property-selectors.md`'s `$` rule no longer quotes the hint, and
  the EF package description names `PageAsync`, `CursorPageAsync` and `TableAsync`. The READMEs had no old names.

**2. Library concerns: what belongs where.**
Clear limits for PropertySelectors, QueryShaper core and the EF add-on, and the changes that follow from them.
- [x] PropertySelectors builds expressions and knows nothing about databases (section 1). But today it decides what
  to offer from provider translation: `ToDateOnly()` refuses `DateTimeOffset` and there's no `ToTimeOnly()` because
  some providers can't translate them; new functions are added only if SQLite, SQL Server and PostgreSQL run them (the
  📌 item in Phase 3). The Shapely Shop's check of `0.15.0-preview` shows the cost: all its timestamps are
  `DateTimeOffset`, so `ToDateOnly()` is of no use to it. Decide: does PropertySelectors offer what .NET can express, with the provider limits enforced
  by a guard (the pinned `UnsupportedFunctions` proposal), or does it stay limited to what every provider runs?
  **Decided 2026-12-09 (decision 096), to build:** PropertySelectors offers what .NET can express; the app decides
  what it exposes. `MemberFilter` gets function rules over `FunctionContext(Name, PipedType, IsBuiltIn)`, operators
  included (symbol as name, left operand's type as piped type); a hidden one is a plain parse error, left out of
  `Complete`, `FunctionCatalog.After` and the descriptions. The EF add-on's presets hide built-ins only, built from a
  probe. `Replace` becomes an override per name and piped type (the built-in keeps the other types). Names for
  theme 4.
- [x] Provider-specific code in the EF add-on: `ValueOverflow.IsSqlServerOverflow`, the `DateDifferenceInterceptor`
  that finds SQL Server's functions by reflection, `UseDoubleRoundingAsDecimal`, `UseDateDifferenceTranslation`. Is
  defensive code that recognizes one provider's exceptions the add-on's job, or the app's? Where's the line between
  "make EF Core work" and "patch a provider"?
  **Decided 2026-12-09 (decision 097), to build:** the add-on makes what the libraries build run, and reports what
  they build failing; `ValueOverflow` stays. The four interceptors (accent search included) and their `Use…` methods go: their fallbacks
  become provider versions of the conflicting built-ins, built at parse time and carried by the preset (only our
  expressions are touched). A preset combines with the shaper's filter, so a blend over databases on different
  providers parses each side with its own (per store since 099, not per source).
- [x] Which providers are supported: `ProviderNames` (SQLite, SQL Server, PostgreSQL by package name) and the
  `Provider*` presets (member filters, unsortable types, unsupported conditions). Decide what "supported" promises,
  what an unknown provider gets (no presets? the strictest?), and whether presets belong in per-provider packages.
  **Decided 2026-12-09 (decision 098), to build:** one preset object per provider (filter, function rules and
  versions, unsortable types, unsupported conditions, accent folding, overflow hook), on the shaper or a source.
  Supported = preset from the probe + provider tests; with it, everything runs right or is a 400. Unknown provider: no
  preset, no promise. `MemberFilter.Portable` goes. A package per EF provider (SQLite, SQL Server, PostgreSQL now),
  provider-neutral base add-on; for databases with several EF providers, the most used one, others through a
  published probe and test kit (theme 6).
- [x] QueryShaper core vs. the EF add-on: what in core quietly assumes EF Core (translation rules, `UnsortableTypes`
  defaults, row sets and blends read in memory)?
  **Decided 2026-12-09 (decision 099), to build:** core has no hidden EF assumption (its docs follow 097/098). In
  memory the app's rules apply, not the provider preset. Presets go on a store (`Store`, working name: sources one
  query engine reads together, a `DbContext`, a list or another provider), not on each source (amends 097.5); unions
  and joins need one store, and its preset checks the whole query; blend sides use their store's.
- [x] What's the app's concern and documented only (see the "Config over request fields" and "No API for one-liners"
  rules in memory).
  **Checked 2026-12-09:** request fields are only query content (app-wide behavior is in `QueryShaperOptions`), no
  package touches hosting (HTTP, logging, caching), and every option is a guard rail or app-wide behavior. **Docs
  added (owner's choice):** "What the libraries leave to you" in `query-shaper.md` (HTTP, who's asking, saved reports
  with `Validate`, uploads, export and caching, endpoint contracts, client types) and "What's left to you" under
  Limits in `property-selectors.md`. When 097 and 099 are built, add two rows: your own LINQ's translation on a
  provider (097's line), and the right preset per store (099: a misregistered store isn't detected). Shapely Lens'
  R1 (`MappedOnly(model)` chained per `DbContext` on the shaper's filter): **decided (099.6)**, it moves to the
  store's preset, each store narrowed by its own model.

**Theme 2 closed 2026-12-09:** decisions 096–099, all to build.

**3. Revisit type decisions.**
Implementation choices about types made along the way, to confirm or change while breaking is still cheap.
- [x] Why an `int` slot becomes `long` in a union (decision 089: `int` → `long` widening), and the general rule for
  a union's or blend's column type.
  **Confirmed 2026-12-09 (no change to the code):** one slot per family of values (089.4–5), so integers are `long?`;
  the column *is* a `long` for everything the request does with it, and the JSON is the same. Reporting the narrowest
  type while storing `long` was rejected (it would mispredict overflow and casts), and so were more slot kinds. Docs:
  one shared table, "Column types of unions and blends" in `query-shaper.md`, linked from Unions and Blends.
- [x] Why tables order by column index, and whether a client should order by column name.
  **Decided 2026-12-09 (decision 100), to build:** a table order takes `column` (the index) or `field` (a selector
  parsed as a column: per row, or a key / per group with `groupBy`), so a table can order by a value it doesn't show,
  as a `QueryRequest` can. Additive. Named columns were set aside (theme 4 if ever wanted).
- [x] `DateTimeOffset` union slots read back at UTC (the `[Unreleased]` fix): is losing the offset acceptable?
  **Accepted 2026-12-09 (docs only):** it affects only a literal in a union column; a `DateTimeOffset` is an instant,
  and the offset survives only where the provider stores it (not PostgreSQL). One line in "Column types of unions and
  blends".
- [x] Date differences as `double` (decision 065) and complete months/years as `int` (066), against `TimeSpan`
  (decision 027).
  **Confirmed 2026-12-09 (no change):** with 096 the provider argument no longer decides, but the types still fit:
  reports need numbers (averages, filters, charts), a `double` is plain JSON where a `TimeSpan` is a string to
  parse, and `TimeSpan` has no filter form. Possible later, additive and guarded per provider (096): a
  `TimeSpan`-returning difference or `End - Start` as an operator, if durations as values are ever needed.
- [x] `decimal` on SQLite stored as text, and `UseDoubleRoundingAsDecimal`: what the libraries promise about
  numeric precision.
  **Decided 2026-12-09 (decision 101), to build:** the numeric promise (`decimal` exact where the engine computes in
  decimal; on SQLite rounding in `double` and the rest a 400 through the preset; `double` is IEEE; no silent loss
  when combining types), and `Round` rounds a half away from zero everywhere, in memory too (breaking at midpoints
  in memory).
- [x] Nullability rules: lifting nullable keys (090), `bool?` in conditions (079), casts that declare no type until
  built.
  **Decided 2026-12-09 (decision 102), to build:** the rules are confirmed; the gap (unannotated optional navigations
  declared non-nullable, a 500) is closed with a "can be null" hint on the member filter, filled by the EF add-on
  from the store's model (099.6).
- [x] Literal types: `42` vs `5L` vs `9.99m`, and which numeric type wins in arithmetic and `Coalesce`/`If`.
  **Decided 2026-12-09 (decision 103), to build:** literal forms confirmed; common types follow C#'s promotion
  (below `int` → `int`, `uint` with signed → `long`, `ulong` with signed and `decimal` with `double` / `float` are a
  400 with a cast hint), and a numeric literal takes the other operand's type (`Price * 1.1` stays valid).

**Theme 3 closed 2026-12-09:** decisions 100–103 to build; items 1, 3 and 4 confirmed (docs only).

**4. API coherence.**
The same feature should look the same wherever it's reachable.
- [ ] **After 1.0 (owner, 2026-12-18).** The trusted layer (`IQueryable` extensions, `Linq`) should do everything the request layer (`IQueryShaper`)
  does: list each request feature and its trusted equivalent, and fill the gaps (or decide a gap is on purpose). Not a blocker for 1.0: gaps can be filled without breaking anyone.
- [x] Generic vs. table methods: the same feature with two contracts (`Query<T>` / `QueryTable`, `Page` /
  `Table`, `CursorPage` / cursor tables, `DescribeFields` / `DescribeColumns`). Check each has the same options,
  errors and async forms. Orders are aligned by decision 100 (a table order can name a `field`). **Method (owner,
  2026-12-09):** start theme 4 with a feature matrix: each request feature (search, filters, `let`, `groupBy`,
  `having`, columns, order, page, cursor, joins, `Previous`/`Next`, in-memory functions) against each place a request
  can be (grid, table, grouped table, union branch and top layer, blend side and top layer, row set, trusted layer):
  supported, refused on purpose, or missing without a reason. Then walk the gaps one by one.

  **The matrix (2026-12-09, from the request types, `query-shaper.md` and the trusted extensions).** ✓ supported,
  ✗ refused on purpose, **G** a gap to discuss, – doesn't apply.

  | feature | grid | table | grouped table | cursor table | union branch | union top | blend side | blend top | row set | trusted layer |
  |---|---|---|---|---|---|---|---|---|---|---|
  | `search` | ✓ | ✓ | ✓ | ✓ | (the request's, per branch) | ✓ | ✓ | ✗ search each side | ✓ every column | ✓ `WhereSearch` |
  | `filters` | ✓ | ✓ | ✓ | ✓ | ✓ | ✓ | ✓ | ✓ | ✓ | ✓ `Where` |
  | `let` | ✓ | ✓ | ✓ | ✓ | ✗ use the request's | ✓ | ✗ use columns / request | ✓ | ✓ | ✗ C# variables (105) |
  | `groupBy` / `having` | ✗ DTO map | – | ✓ | 104 | ✗ the request groups | ✓ | ✓ | ✓ | ✓ | ✓ `GroupBy` / `Having` |
  | columns | ✗ DTO map | ✓ | ✓ | ✓ | ✓ named | ✓ | ✓ named | ✓ | ✓ | ✓ `SelectValues` |
  | order by field | ✓ | 100 | 100 | 100 | ✗ the request orders | 100 | ✗ read whole | 100 | 100 | ✓ `OrderBy` |
  | page by number | ✓ | ✓ | ✓ | – | – | ✓ | ✗ read whole | ✓ | ✓ | ✓ `Paginate` |
  | cursor | ✓ `CursorPage` | – | 104 | ✓ | – | later (104.5) | – | ✗ in memory, stable | ✗ in memory, stable | 105 `CursorPaginate` |
  | named source / joins | ✗ DTO, no `dataSource` | ✓ | ✓ | ✓ source; joins 104 | ✓ | – | ✓ | – | ✗ blend instead | ✗ write LINQ |
  | `Previous` / `Next` | ✗ no columns | ✓ columns | ✓ columns | ✗ rows before the page | ✗ use the union's (106) | ✓ columns | ✗ use the blend's (106) | ✓ columns | ✓ columns (106.3) | ✗ C# after reading (105) |
  | in-memory functions | ✗ | columns | columns | ✓ | ✗ use the union's (106) | columns | ✓ (106) | ✓ everywhere | ✓ everywhere | – |
  | sync form | ✓ | ✓ | ✓ | ✓ | ✓ | ✓ | ✗ async only | ✗ async only | ✗ async only | ✓ |

  **Cursor gap decided 2026-12-09 (decision 104), built 2026-12-10 (4g):** grouped tables and joins get cursors (stable paging);
  row sets and blends refused on purpose; cursors on unions are later work (a branch tag plus each branch's key).
  **Trusted-layer gap decided 2026-12-09 (decision 105), built 2026-12-10 (4g):** a trusted keyset method; no trusted `let` or
  `Previous` / `Next`, on purpose.
  **Open cells decided 2026-12-09 (decision 106), built 2026-12-10 (4g):** union branches refuse neighbors and in-memory functions
  with a clear 400; blend sides refuse neighbors, allow in-memory functions; neighbors stay columns-only (106.3).
  **Matrix closed 2026-12-09:** no gaps left; the async-only cells go to the sync vs. async item.
- [x] Sync vs. async: every core entry point that reads has an EF add-on async form (and the reverse). **Decided
  2026-12-09 (decision 107), to build:** the pairs are complete; when the client chooses what's read (a
  `dataSource`), only async forms exist; sync stays where the app passes its own `IQueryable<T>`.
- [x] PropertySelectors: generic vs. non-generic forms (decision 016), `Parse` overloads (names, sets), and where they
  behave differently (errors at build time in the non-generic form, the optional item in Phase 3). **Decided
  2026-12-09 (decision 108), to build:** PropertySelectors keeps both forms (non-generic for runtime types, docs
  state the trade-off); QueryShaper builds generic only (the trusted `OrderBy` takes `PropertySelector<T>`).
- [x] Naming: methods, options, enums and result types read the same way across both libraries (decision 086 for
  verbs), and the working names still open (`IQueryShaper.Limits`, `Relevance()`, …) get their final names.
  **Decided 2026-12-09 (decision 109, 11 points), to build:** `SelectorPolicy`, `ExceptFunctions` / `OnlyFunctions`,
  `Override`, `Store`, `ProviderPreset` with a static class per package and `o.ProviderPreset`, packages `.Sqlite` /
  `.SqlServer` / `.PostgreSql`, `CursorPaginate`, released working names kept, `WithRules` /
  `WithRulesFromAssembly`, `CursorTablePage` / `CursorTableQuery`, `MemberExplorer`.

**Theme 4 closed 2026-12-09:** decisions 104–109, all to build.

**5. API verbosity.**
Make the common cases short without adding API for one-liners.
- [x] The setup path: what an app writes from `AddQueryShaper<T>()` to a first working endpoint, measured against
  the demos (Shapely Shop, Shapely Lens) and the sample. Includes, from 099: how a store gets its preset and its model
  (`MappedOnly`) at startup with less code than a context from `IServiceScopeFactory` in `Configure`. **Decided
  2026-12-09 (decision 110), to build:** `preset.MappedOnly<TDbContext>()` reads the model from DI once;
  `NavigationsOf` folds in.
- [x] The namespaces an endpoint has to import (decision 086's "namespaces by scenario"). **Decided
  2026-12-09 (decision 111):** 082 holds; the sprint's new types placed by it.
- [x] Builders and overloads that take many parameters (search, cursor paging, describe calls). **Checked
  2026-12-09, no change:** the reads take the minimum; the EF add-on supplies `uniqueKey` / `fallbackOrder`; the
  rest are real choices with defaults.
- [x] What the demos wrote as helpers around the libraries, as candidates (each checked against "no API for
  one-liners"). **Decided 2026-12-09:** 112 (`PaginatedList.Items`), 113 (the catalog through the policy,
  `IQueryShaper.Policy`), 114 (`QueryShaperFunctions.InMemory`); the exception handlers and description projections
  stay the app's.

**Theme 5 closed 2026-12-09:** decisions 110–114, all to build.

**6. Future scaling.**
How the projects grow without redesign: more providers, more data sources.
- [x] A non-relational source such as Elasticsearch: does it go through `IQueryable` (a LINQ provider), through its
  own package that reads the same `QueryRequest`, or not at all (decision 006: the core uses only `IQueryable`)? What
  in the request model would have to be source-neutral (the filter tree, conditions, selectors) and what stays
  `IQueryable`-only? **Decided 2026-12-09 (decision 115):** its own package, someday; the contracts stay in
  a `Contracts/` folder guarded by an architecture test, ready to move to an `Abstractions` package by type forwarding.
- [x] More EF Core providers (MySQL, Oracle, Cosmos): what adding one costs today (presets, probes, provider tests)
  and how to make that a recipe. **Decided 2026-12-09 (decision 116):** tests assert against the preset, data
  quirks are fixture properties, probes draft the preset; the recipe is documented.
- [x] Package layout: one EF add-on vs. per-provider packages; the repository split (decision 039) and the versioning
  model (037). **The layout is decided by 098 (theme 2):** a provider-neutral EF add-on plus a package per EF
  provider. Open here: versioning those packages and the repository split. Also from 098: publish the probe and the
  provider test kit, so a third party can build and verify a preset. **Decided 2026-12-09 (decision 117):** the EF family
  versions in lockstep (major follows EF Core); the split stays as 039; the kit is published as
  `Steverzag.QueryShaper.EntityFrameworkCore.Specification.Tests`.
- [x] Extension points for third parties: custom functions, function sets, `IQueryShaperPipeline`. Are they enough
  to build a provider package outside this repository? **Decided 2026-12-09 (decision 118):** yes today; our
  provider packages are built on public API only, and provider versions use the apps' registration API.

**Theme 6 closed 2026-12-09:** decisions 115–118.

**7. Errors (added for consideration).**
- [x] One rule for what's a 400 (the request's fault), what throws (the app's fault) and what can still reach the
  database as a 500. List the known 500s left (provider gaps such as the SQLite overflow found in the Shapely Shop
  section) and the exception types each library throws. **Decided 2026-12-09 (decisions 119, 120):** request,
  app and data errors; data errors are a 400 through the preset's hook; division by zero is `null` everywhere.
- [x] Message style and error paths across both libraries: one format, and no hidden member or type name leaked. **Decided
  2026-12-09 (decision 121):** only the libraries' own messages reach a client; the style is documented.

**Theme 7 closed 2026-12-09:** decisions 119–121.

**8. Security and limits (added for consideration).**
- [x] The guard rails as a whole: selector length and depth, request size, aggregates, joins, row sets, blends. Are
  the defaults safe for a public endpoint? **Decided 2026-12-09 (decision 122):** blends opt-in, smaller in-memory
  defaults, `MaxColumns`; every limit stays configurable.
- [x] A fuzzing or property-based pass over the parser and the request binder (no crash, no unbounded work). **Decided
  2026-12-09 (decision 123):** CsCheck property tests on both, a `Fuzz` category before releases.
- [x] What the member filter promises, written down as the trust model in one place. **Decided 2026-12-09 (decision
  124):** a "Trust model" section opening Security; `MaxValueLength` closes the one hole.

**Theme 8 closed 2026-12-09:** decisions 122–124.

**9. Grammar freeze (added for consideration).**
- [x] The selector grammar (0.8 at the `[Unreleased]` work) becomes 1.0's contract (decision 032): review it whole,
  reserved words and names included (a built-in collides with an app's custom function of the same name), before it
  can't change. **Decided 2026-12-09 (decisions 125, 126):** an app's function shadows a built-in (no
  `Override`), so new built-ins never break an app; rejected text is the future space; both forms stay; grammar 1.0 =
  0.8 plus the sprint's changes.

**Theme 9 closed 2026-12-09:** decisions 125–126.

**10. Performance (added for consideration; widened by the owner 2026-12-09).**
Look for improvements, not only measure: check that the practices already in use are the best available, cut
reflection where possible, and go through every trick in the book.
- [x] A baseline first: benchmarks in `lab/Benchmarks` over the hot paths (parsing, expression building, request
  binding and validation, describing, completion, in-memory functions, row sets and blends), kept as a baseline to
  compare releases against (overlaps section 6's "Published benchmarks"). Allocations measured, not only time.
  - **Done 2026-12-10:** `lab/Benchmarks/Baseline` (43 benchmarks, CPU only, no database; see its README), results
    in `lab/Benchmarks/Results/2026-12-10-baseline`. Findings for the inventories:
    - **Describing is the outlier:** `DescribeFields` / `DescribeSources` take ~2.6 ms and allocate ~1.5 MB per call,
      and throw and catch 128 exceptions doing it (completion throws 2–3). Exceptions as control flow on a per-call
      path; cut them first.
    - **In-memory reads have a fixed cost of ~7–9 ms per request** (1,000 rows ≈ 8 ms, 10,000 ≈ 11–17 ms): the
      LINQ-to-objects query is compiled on every read. On EF this is EF's cached work, but row sets, blends and
      in-memory functions run in memory in production too. Look at `Compile(preferInterpretation)`, or caching the
      compiled shape by its key (127's rule allows it only for keys the app defines).
    - **Parsing and building are cheap next to a database round trip:** a selector parses in 0.5–7 µs (20 µs with
      its expression for arithmetic), a request binds in 2–9 µs and builds in 9–76 µs. 127's "no plan cache" holds.
- [x] (step 6c) Reflection: inventory every `GetMethod` / `GetProperty` / `MakeGenericMethod` / `Type.GetType` /
  `Activator` / attribute scan on a per-call path; cache what's left (static `MethodInfo` fields, per-type caches),
  or replace it (`nameof`-based lookups resolved once, generic static caches `Cache<T>`, source generators where a
  type is known at compile time).
- [x] Caching: what's cached today (compiled factories in `SelectorRegistry`, …) and what isn't (parsed selectors,
  built expressions per `(type, text)`, member lookups, describe results). Bounds and eviction for caches keyed by
  client text, so a cache can't be filled by a client.
  - **Decided 2026-12-10 (decision 127):** no cache keyed by client text (none exists today); a test checks client
    values stay parameters for EF's query cache; documented. To build.
- [x] (step 6d) Expression trees: `Expression.Constant` vs. parameters and EF's query cache (literals are parameters in
  conditions, decision 079; check the rest), closures that make EF compile a new query per call, and
  `Compile()` (or `Compile(preferInterpretation)`) on in-memory paths.
- [x] (step 6e) Parsing and text: spans instead of substrings, `SearchValues` / `FrozenDictionary` / `FrozenSet` for lookup
  tables (the function registry, keywords), `StringComparer` choices, `string.Create`, interpolated handlers in
  error messages built only on the error path.
- [x] (step 6e; in-memory compile kept, 6b) Allocations on per-row paths: in-memory functions (`Previous` / `Next`), filled-in literal columns, row sets
  and blends (pooled buffers, `ArrayPool`, avoiding boxing of row values, LINQ-to-objects in loops).
- [x] (step 6f) JSON: the request converters (`Utf8JsonReader` paths, no intermediate `JsonDocument` where it can be avoided),
  and `System.Text.Json` source generation for the request and description types.
- [x] (step 6f) Async: `ValueTask` where results are often synchronous, `ConfigureAwait(false)` in library code,
  no sync-over-async.
- [x] (step 6g) Database side: the SQL each feature produces (paging counts, cursor predicates, unions, joins, grouped tables)
  checked for indexes it can use and round trips it can save (one query for page + count where the provider allows).
- [x] AOT and trimming for PropertySelectors (section 3's "AOT/trim-friendly in the long run"): what blocks it
  (reflection over the root type, `MakeGenericMethod`, `Compile()`), and the annotations
  (`DynamicallyAccessedMembers`, `RequiresDynamicCode`) that would at least make the limits explicit.
  - **Decided 2026-12-10 (decision 128):** no AOT promise for 1.0 (QueryShaper can't by design; PropertySelectors'
    blocker is `MakeGenericMethod` over run-time types); both libraries' entry points annotated; a source generator
    stays long-run. To build.
- **Theme 10 design points closed 2026-12-10:** decisions 127–128. The rest of the theme is work, not design: the
  baseline in `lab/Benchmarks` is taken before 096–128 are built, then each inventory runs with the build, measured
  against it; a finding that changes behavior or API comes back as a decision.

**11. Docs as a product (added for consideration).**
- [x] `property-selectors.md` and `query-shaper.md` have grown with each release. Decide the shape for 1.0: a short
  getting-started, a reference, and recipes; the package READMEs; the comparison and positioning pages from section 6.
  - **Decided 2026-12-10 (decision 129):** short READMEs; per library getting started, guides, reference and
    concepts; plain markdown in the repo for 1.0. To build.
  - **Decided 2026-12-10 (decision 130):** the functions reference is generated from `FunctionCatalog`, a test fails
    when the committed page is stale; provider notes stay prose. To build.
  - **Decided 2026-12-10 (decision 131):** changelogs stay per package; one `docs/upgrading-to-1.0.md` for the
    sprint's breaks across the three packages; decisions and roadmap stay as design history. To build.
- **Theme 11 closed 2026-12-10:** decisions 129–131. **All eleven themes closed: 096–131 decided, none built.**

**Build order (agreed 2026-12-10).** Each step builds on the one before; tick a step when it's built and tested.
- [x] 1. Benchmark baseline in `lab/Benchmarks`, taken before anything changes (127, theme 10). **Done 2026-12-10**
  (results and findings under theme 10's first item).
- [x] 2. Removals and renames: sync reads (107), generic selectors only (108), naming pass (109, 111, 112). Old → new
  rows start collecting in `docs/upgrading-to-1.0.md` (131).
  - **Done 2026-12-10**: 107, 108, 109.1, 109.9, 109.10, 109.11 and 112; rows in `docs/upgrading-to-1.0.md`, entries in the
    three changelogs. Core (1823), PropertySelectors (2960) and provider tests (1476:
    SQLite, SQL Server, PostgreSQL) pass.
  - Left to later steps: 109.2, 109.4, 109.5, 109.6 and 109.7 name types that don't exist yet and are built with them
    (steps 3–4); 109.3 (`Replace` → `Override`) is skipped, as 125 removes the flag; the `ProviderMemberFilters` and
    `MappedMemberFilters` class names go with the presets (step 3); the markdown docs (`property-selectors.md`,
    `query-shaper.md`, the EF README) and 108.1's note on the non-generic form go with step 7.
- [x] 3. Structure: `Contracts/` folder and architecture test (115), presets per provider package and
  `MappedOnly<T>` (109.5, 110), provider tests against the preset and the `…Specification.Tests` kit (116–118).
  Built in four parts, each reviewed before the next:
  - [x] 3a. `Contracts/` folder and `Architecture/ContractsTests` (115, with 115.6–8 settled in the build).
    **Done 2026-12-10**: core (1826), PropertySelectors (2960) and provider tests (1476) pass.
  - [x] 3b. The preset type, packages `.Sqlite` / `.SqlServer` / `.PostgreSql` with their presets classes (098,
    109.5, 109.6), and the `InternalsVisibleTo` check (118). **Done 2026-12-10**: the type is the core's `QueryPreset`
    and `o.QueryPreset` (118.4–7, working names); core (1827), PropertySelectors (2960) and provider tests (1472, the
    removed `For` tests out) pass. The provider tests picked a preset through a temporary `TestPresets` until 3d.
    Left to step 4: `SelectorPolicy.Portable` (098.4) and the provider code still found by reflection
    (`ProviderNames`, now internal, serves the interceptors 097 removes).
  - [x] 3c. `MappedOnly<TDbContext>()`, `NavigationsOf` folded in (110, with 110.5–8 settled in the build).
    **Done 2026-12-10**: core (1834), PropertySelectors (2960) and provider tests (1472) pass.
  - [x] 3d. Provider tests against the fixture's preset, no `Provider` enum, the `…Specification.Tests` kit (116, 117).
    **Done 2026-12-10**: the fixture declares `Name`, `Preset`, data quirks and, until presets carry function rules,
    the gaps the interceptors cover (116.6–9); the kit is `src/Steverzag.QueryShaper.EntityFrameworkCore.Specification.Tests`
    with the recipe in its README (116.4); `tests/Steverzag.ProviderTests` is a fixture and subclasses per provider plus
    `PresetConsistencyTests`. Core (1834), PropertySelectors (2960) and provider tests (1472) pass. Left to step 4:
    the probes' draft preset (116.3), and turning the gap properties into preset content (097).
- [x] 4. Behavior: errors and leak test (119–121), safe defaults and limits (122, 124), shadowing (125), division by
  zero (120), cursor tables and trusted cursor (104–106), catalog and policy (113–114), the 096–103 items.
  Built in seven parts (agreed 2026-12-10), each reviewed before the next:
  - [x] 4a. Function and operator rules on `SelectorPolicy` (`ExceptFunctions` / `OnlyFunctions` over
    `FunctionContext`), shadowing per piped type with no `Replace` / `Override` flag, the catalog through a policy,
    `IQueryShaper.Policy`, `QueryShaperFunctions.InMemory` (096, 109.2, 125, 113, 114).
    **Done 2026-12-10** (096.8–12 settled in the build): PropertySelectors (2986), QueryShaper (1841) and provider
    tests (1472) pass. Left to 4b: the presets' function rules, including a way to see an aggregate's argument type
    (096.8).
  - [x] 4b. Preset content: provider versions of built-ins replace the four interceptors, accent folding on the preset,
    `Round` half away from zero, `SelectorPolicy.Portable` and the reflected `ProviderNames` gone, the fixture's gap
    properties become preset rules, the probes draft the preset (097, 098.4, 101, 116.3).
    **Done 2026-12-10** (097.6–11, 098.7, 101.3, 116.10–11 settled in the build): `SelectorPolicy.RewriteBuiltIn` and
    `And`, `QueryPreset.FoldAccents` (names confirmed), the presets' versions and folds, `PresetDraftProviderTests`.
    PropertySelectors (3001), QueryShaper (1847) and provider tests (1340, the gap-property tests out) pass. Left: an
    app's default orders and tiebreakers are parsed without the policy, and aggregate argument types (096.8) stay open;
    the markdown docs go with step 7.
  - [x] 4c. Stores with one preset each, the app's rules in memory, the "can be null" hint from the store's model
    (099, 102).
    **Done 2026-12-10** (099.7–11, 102.4–6 settled in the build; 091's join pair amended): `builder.Store(name, preset,
    …)`, the app's rules in memory, `SelectorPolicy.MayBeNull` filled by `MappedOnly` (names `StoreBuilder`,
    `MayBeNull`, confirmed). Fixed on the way: a joined table dropped the function rules and the preset's versions.
    PropertySelectors (3007), QueryShaper (1876) and provider tests (1340) pass.
  - [x] 4d. Grammar semantics: C#'s numeric promotion with literals taking the other operand's type, division by zero
    gives `null` (103, 120).
    **Done 2026-12-10** (103.6–10, 120.4–6 settled in the build): promotion in arithmetic, `Coalesce`, `If`, `Switch`,
    `Greatest`, `Least`; literals adapt at parse and when built; the cast hint is `ToDouble()` (`ToDecimal()` takes
    integers only); a division by a non-zero literal keeps its type. Kit: `DivisionProviderTests`. Fixed on the way:
    `Tiny + Tiny` failed when built. PropertySelectors (3058), QueryShaper (1876) and provider tests (1352) pass.
  - [x] 4e. Errors: data errors are 400s through the preset's hook and the in-memory .NET exceptions, only the
    libraries' messages reach a client, with the leak test (119, 121).
    **Done 2026-12-10** (119.5–9, 121.5–8 settled in the build): `DataError`, `QueryPreset.RecognizeDataError` and
    `IQueryShaperPipeline.DataErrorOf` (names confirmed); dates out of range are 400s too; SQL Server's numbers in its
    preset; only the libraries' messages reach a client, with `MessageLeakTests`. Kit: `DataErrorProviderTests`.
    Fixed on the way: a list value printed its .NET type name. PropertySelectors (3058), QueryShaper (1917) and
    provider tests (1358) pass.
  - [x] 4f. Limits: blends opt-in, smaller in-memory caps, `MaxColumns`, `MaxValueLength` (122, 124.2; the trust
    model section goes with step 7).
    **Done 2026-12-10** (122.6–9, 124 settled in the build): blends off until `MaxBlendSides` is set, 10,000 rows a
    side and 20,000 joined; `MaxAggregates` → `MaxColumns`; `MaxValueLength` (1,000). PropertySelectors (3058),
    QueryShaper (1923) and provider tests (1358) pass.
  - [x] 4g. Tables and paging: table order by `field`, cursors on grouped tables and joins, trusted `CursorPaginate`,
    neighbors and in-memory functions in union branches and blend sides (100, 104–106).
    **Done 2026-12-10** (100.6–9, 104.7–10, 105.4–7, 106.4–5 settled in the build): `TableOrder.Field` (`Column` now
    `int?`); cursors on grouped tables and joins; `CursorPaginate` / `CursorPaginateAsync` with `ForCursor`
    (working name); clearer 400s for in-memory functions in union branches and neighbors in blend sides. Cursors on
    unions are a Phase 6 item. PropertySelectors (3058), QueryShaper (1962) and provider tests (1373) pass.
- [x] 5. Hardening: CsCheck property tests (123), the EF parameter test (127), AOT annotations (128).
  Built in four parts (agreed 2026-12-10), each reviewed before the next:
  - [x] 5a. The EF parameter test (127.2). **Done 2026-12-10** (127.4–5 settled in the build):
    `ParameterProviderTests` in the kit, 26 cases per provider; provider tests (1451) pass. Date literals in a
    condition (`At > DateTime("…")`) stay constants, by 079.7's rule on function arguments (owner, 2026-12-10).
  - [x] 5b. CsCheck parser properties (123.2). **Done 2026-12-10** (123.5–6 settled in the build): `ParserPropertyTests`,
    with sweeps of 100,000 cases a property that found six parser bugs, fixed and kept as regular tests.
    PropertySelectors (3087), QueryShaper (1962) and provider tests (1451) pass.
  - [x] 5c. Binder and shaper properties, the `Fuzz` category, failing seeds as regression tests (123.3–4).
    **Done 2026-12-10** (123.7–9 settled in the build): `RequestPropertyTests`, `[FuzzFact]` and the `Fuzz` category
    (`$env:FUZZ=1; dotnet test --filter Category=Fuzz`); one bug found and fixed (an empty filter field). PropertySelectors
    (3087, 6 fuzz skipped), QueryShaper (1967, 1 fuzz skipped) and provider tests (1451) pass.
  - [x] 5d. AOT annotations and a trimming-analyzer check (128.2). Done 2026-12-11: 19
    annotations on the entry points (class-level on static entry classes, method-level on the conversions,
    `WithRulesFromAssembly`, `CursorPaginate`, `ForCursor`, `CursorPaginateAsync`; `[DynamicallyAccessedMembers]` on
    `PropertySelector<T>` and `MemberExplorer<T>`), `TrimmingAnnotationTests` in both suites, `lab/TrimCheck`; 128.4–6 record it.
    PropertySelectors (3098), QueryShaper (1976) and provider tests (1451) pass.
- [x] 6. Performance inventories (theme 10), each measured against the baseline.
  Built in seven parts (agreed 2026-12-11), each reviewed before the next; `--filter "*Baseline*"` rerun after each:
  - [x] 6a. Exceptions as control flow: describing and completion stop throwing on the normal path.
    **Done 2026-12-11:** describing threw 128 per call, now 0 (completion parsed operands ending in `.`/`|`;
    `Coalesce`'s resolver threw in the catalog, now an internal `OfferedAfter` check, parse messages unchanged).
    DescribeFields 1.53 ms → 1.10 ms, 1.86 MB → 1.76 MB against the commit before (the 2026-12-10 baseline: 2.64 ms,
    1.53 MB; steps 2–5 made describing faster but heavier). Test `Describing_ThrowsNoExceptions_OnTheNormalPath`.
    Left: completing a half-typed name (`Customer.Co`) still throws once (needs a non-throwing parse; 9–24 µs a call).
    For later parts: the rest of describing's cost is per-field catalog work (`FunctionCatalog.After`, member parses).
    PropertySelectors (3098) and QueryShaper (1977) pass; provider tests not run on SQL Server/PostgreSQL (Docker down).
  - [x] ~~6b. In-memory compilation: no compile on every in-memory read (`Compile(preferInterpretation)` or a cache
    keyed by what the app defines, 127); a behavior change comes back as a decision.~~ **Skipped 2026-12-11 (owner):**
    not worth the friction for 1.0. Measured: each new `EnumerableQuery` costs ~3–5 ms to compile and JIT (work over
    1,000 rows is 0.3–0.6 ms), and a page compiles twice (count + rows). Only in-memory reads pay it (row sets, blends'
    in-memory step, in-memory sources); EF reads don't. Options left for after 1.0, none breaking: read once in
    `ForPage` for in-memory sources (count from the list; EF readers would still pay ~0.3 ms for `Count()` on it), or
    interpret below ~2,000 rows (needs an own Queryable→Enumerable rewriter). Revisit if a demo shows the latency.
  - [x] 6c. Reflection: per-call lookups moved to static `MethodInfo` fields or per-type caches.
    **Done 2026-12-11:** profiled with `dotnet-trace` over the CPU benchmarks (describe dominated). Built, no behavior
    change: `SelectorRegistry`'s sorted snapshot cached behind a version bumped on every registration (it copied and
    sorted the registry per call, under the dictionaries' locks); `TypeLookups` caches keyed by type only (nullable
    underlying type, `Nullable<T>`, `IEnumerable<T>`, a name → property table per type, so never keyed by client
    text). Allocations: DescribeFields 1,760 → 1,158 KB, CompleteFunction 38.6 → 28.3 KB, QueryFull 26.0 → 22.7 KB,
    parsing `Total` 1,104 → 688 B (times noisy on the short job; full run when step 6 closes). Test
    `After_ListsAFunctionRegistered_AfterTheCatalogWasRead`. The remaining `MakeGenericMethod` calls are on cached
    definitions, which the runtime caches; left. **Not done (owner, option b):** caching `FunctionCatalog.After` per
    (policy, type), which would freeze function rules that read ambient state; describing stays ~1.1–1.6 ms.
    PropertySelectors (3099) and QueryShaper (1977) pass; provider tests not run (Docker down).
  - [x] **Revisit describing and completion (owner, 2026-12-11).** The owner wants to look again at what they're for
    and how much belongs in the library: member completion (057, 069, 075, 086) reads as a UI concern. To discuss
    after step 6.
  - [x] 6d. Expression trees: constants vs. parameters outside conditions, closures that make EF compile per call. Done 2026-12-11: no closure makes EF compile per call (provider test `AnotherValue_CompilesNoNewQuery`, counted with `QueryCompilationStarting`); the five literals that stay constants under 079.7 are pinned in `AConstant_CompilesPerValue`. Found a SQL Server bug: a client decimal was sent as a `decimal(18,2)` parameter and rounded (`Amount < 10.504` missed rows). Fix (decision 132): `SelectorPolicy.InlineValuesOf(params Type[])` with an allowlist (`InlinableTypes`, `decimal` only), `SqlServerPresets.Default` inlines `decimal` (`DecimalLiteralProviderTests`). The kit's `WithPrivateQueryCache` now shares one uncapped cache per fixture type (one EF service provider per provider; a cache shared across providers leaked the model between them). Later: widen the kit probe to SQL Server `datetime`/`datetime2(n)` and `real` (132 consequence).
  - [x] 6e. Text and per-row allocations: frozen lookup tables, spans over substrings, boxing in row sets and blends. Done 2026-12-11: a table's count no longer reads the order or the row values (in memory it sorted and projected every row: 10k-row computed table 2,752 → 241 KB, in-memory table 2,773 → 343 KB per call); order keys typed, not boxed to `object`; the search term lowered once per request, not per row; `FoldAccents` returns ASCII text as is and folds the rest in a stack buffer (frozen table); row-set list presized. Not done: parser spans (allocations spread thin, ~5 KB per parse, no type over 8%); frozen tables elsewhere (read per parse, not per row). `GroupByKeys` (public, 21 object slots, 62–77% of grouped, row-set and blend allocations in memory, ~260 B per row) kept as is (owner, 2026-12-11): in-memory only, EF translates it to plain SQL.
  - [x] 6f. JSON and async: `JsonDocument` steps, STJ source generation, `ConfigureAwait(false)`. Done 2026-12-11: every await in QueryShaper and the EF package (44, plus one `await foreach`) uses `ConfigureAwait(false)`, kept by CA2007 as an error in the packaged libraries (`src/libraries.globalconfig`, not the test kit); no sync-over-async found. JSON: binding is ~9 µs / 8.7 KB for the full benchmark request and the cursor's `JsonDocument` is read once per request and disposed: nothing to change. Documented, converters kept (owner, 2026-12-11): an app can't list `QueryRequest`/`TableRequest` in its own source-generated `JsonSerializerContext` (the converters are internal, so the generated code doesn't compile; at run time they read internal shapes through the app's options); binding needs the reflection resolver.
  - [x] 6g. Database side: the SQL per feature (paging counts, cursor predicates, unions, joins), against the
    provider tests. Built 2026-12-11, approved 2026-12-11 (owner): read the SQL of paging, counts, filters, `In`, grouped/having, neighbor columns, relations, joins, unions and cursors on all three providers. One fix (decision 133): a condition field compared with true/false is the bare condition, not `CASE … END = @p` / `(cond) = @p`, so an index can serve it. Left as is (133 consequence): group-key casts, grouped cursor in `HAVING`, the second `LIKE` of a case-insensitive search.
  - Step 6 benchmark run 2026-12-11 (`lab/Benchmarks/Results/2026-12-11-step6`, full job, vs `2026-12-10-baseline`): describe about 3× faster; in-memory computed/in-memory tables 72–91% less allocated; binding up to 31% less. The run caught two step-6 regressions, fixed: reflection lookup of `Queryable.OrderBy` per order key (6e, now cached) and literal adaptation of comparisons with nothing to adapt (6d, now skipped). Building and selector classes rerun after the fixes. Condition-selector parsing still allocates about 11% more than baseline: the decimal adaptation of 6d, kept.
  - Describing and completion scope revisited 2026-12-11: kept as is (owner). `Complete` lists what can follow the text up to its last `.` or `|` (or inside a function argument); a half word comes back as `Partial` for the UI to match, the library doesn't narrow by it (057).
- [x] 7. Docs (129–131), last, so they describe the final API.
  Built in four parts (agreed 2026-12-11), each reviewed before the next. Layout: one folder per product,
  `docs/property-selectors/` and `docs/query-shaper/`, each with `getting-started.md`, `guides/`, `reference/` and
  `concepts/`; the old guides are deleted once their content has moved. Done now, not after the repository split
  (039): the folders move with their product at the split, and `docs/upgrading-to-1.0.md` goes with QueryShaper.
  **Built 2026-12-11 (owner asked for 7a–7d in one go); approved 2026-12-11 (owner).**
  - [x] 7a. Generated functions reference (130): `docs/property-selectors/reference/functions.md`, written from
    `FunctionCatalog.All` (one table per category); the generator and the staleness test live in the PropertySelectors
    test project, not `lab/`, so they move with the library (amends 130.1, owner 2026-12-11). Provider notes
    hand-written beside it. **Built, awaiting review:** `tests/Steverzag.PropertySelectors.Tests/Docs/FunctionReference.cs` and
    `FunctionReferenceTests` (`$env:UPDATE_DOCS=1; dotnet test --filter FunctionReferenceTests` rewrites the page; the
    failure names the first differing line). Fixed on the way: the page listed the test-only built-ins other tests
    register through `RegisterAsBuiltIn` when the suite ran in a certain order; it now lists `BuiltInFunctions.All`'s
    names only. Provider notes in `reference/function-notes.md`.
  - [x] 7b. PropertySelectors pages from `property-selectors.md`: getting started; guides (custom functions and
    function sets, metadata and completion for UIs, member filters); reference (grammar, constructs, casts, null
    propagation, limits, errors); concepts (dot and pipe resolution). **Built, awaiting review:** README, getting-started; guides
    `selector-policies`, `custom-functions`, `names-and-members`, `ui-metadata`; reference `grammar`, `functions`,
    `function-notes`, `errors-and-limits`; concepts `how-selectors-resolve`, `null-propagation`.
  - [x] 7c. QueryShaper pages from `query-shaper.md`: getting started (ASP.NET + EF); guides (report builder, cursor
    paging, public endpoint checklist, adding a provider); reference (request JSON, options and limits with defaults,
    provider notes); concepts (trust model 124, kinds of error 119, what is cached 127). Includes the leftovers sent
    to step 7 (4f's trust model section, 108.1's non-generic note). **Built, awaiting review:** README (with `IQueryShaper` at a glance),
    getting-started; guides `configuration`, `describing-fields`, `rules-per-caller`, `cursor-paging`,
    `report-builder`, `trusted-code`, `adding-a-provider`, `public-endpoint-checklist`; reference `requests`,
    `options-and-limits`, `providers`; concepts `trust-model`, `errors`, `ordering-and-paging`, `caching`. 108.1's note
    is in `property-selectors/concepts/how-selectors-resolve.md` ("The two forms"). The old page's "Possible settings"
    idea (field access) moved to Phase 6.
  - [x] 7d. The seven package READMEs in the short form (129.1); a 1.0 entry in each changelog linking to
    `docs/upgrading-to-1.0.md` (131); the guide checked against steps 2–6; links into the old anchors fixed (ROADMAP,
    decisions, `docs/demos`). **Built, awaiting review:** READMEs rewritten (absolute links to the new pages); each `[Unreleased]` opens
    with a line linking the guide; the guide gains a "Behavior" table (121 messages, 132 SQL Server decimals, 106
    blend-side neighbors, 133 bare condition fields, `ConfigureAwait(false)`, 128 trimming annotations) and drops its
    "incomplete" banner; XML docs that named the old pages point at the new ones; the root README, the sample README
    (.NET 10, preset, no response wrapper), ROADMAP's two clickable links and the report-builder kickoff brief point at
    the new pages. Left as history on purpose: the plain-text mentions of `query-shaper.md` / `property-selectors.md`
    in ticked ROADMAP items, decisions, released changelog entries and the 0.14/0.15 demo briefs. Deleted
    `docs/property-selectors.md` and `docs/query-shaper.md`. A link check over the new pages, anchors included, finds
    nothing broken. PropertySelectors (3114), QueryShaper (1982) pass; the solution builds with no warnings; provider
    tests not rerun (only XML doc text changed there).
  - At the split: links between the two products' pages (QueryShaper → grammar, functions reference) become absolute
    URLs. Keep the list here as the pages are written:
    - `docs/query-shaper/` → `property-selectors/`: `README.md`, `concepts/trust-model.md`, `guides/configuration.md`,
      `guides/describing-fields.md`, `guides/public-endpoint-checklist.md`, `guides/report-builder.md`,
      `guides/rules-per-caller.md`, `reference/options-and-limits.md`, `reference/providers.md`,
      `reference/requests.md`.
    - `docs/property-selectors/` → `query-shaper/`: `README.md`, `getting-started.md`.
    - `docs/upgrading-to-1.0.md` (goes with QueryShaper) → `property-selectors/README.md`.
- [ ] 8. Demo updates through the shapely-shop and shapely-lens sessions.
  The demos read the published packages, so the sprint ships first as a last preview (owner, 2026-12-11; 1.0 waits
  for the demos' findings).
  - [x] 8a. Release PropertySelectors `0.12.0-preview`, QueryShaper and the EF family `0.16.0-preview` (the four new
    packages `.Sqlite`, `.SqlServer`, `.PostgreSql` and `.Specification.Tests` start there). Shared `VersionPrefix`
    `0.16.0`, PropertySelectors' override `0.12.0`; QueryShaper pins PropertySelectors `[0.12.0-preview, 0.13.0-a)`,
    the EF add-on pins QueryShaper `[0.16.0-preview, 0.17.0-a)`, the provider packages and the kit depend on the EF
    add-on's own version (117). Changelogs dated 2026-12-11; `grammar.md` names the release that first ships grammar
    1.0. Package validation against `0.11.0-preview` / `0.15.0-preview` passes once `CompatibilitySuppressions.xml` is
    regenerated with the sprint's removals and renames (55 entries: CP0001/CP0002, plus CP0006 for
    `IQueryShaperFactory.Create(SelectorPolicy)` and CP0008 for `PaginatedList<T>` no longer a list, 112). Packed
    (Release) into `artifacts/`, ranges checked in the nuspecs. Tests in Release: PropertySelectors 3114 (6 fuzz
    skipped), QueryShaper 1982 (1 skipped), provider tests 1568 on SQLite, SQL Server and PostgreSQL. One
    PropertySelectors run failed one test on a cold build (11 s against the usual 1 s) and five reruns passed;
    suspect: `ParserPropertyTests`' 1-second budget per parse.
  - [x] 8b. Commit, then publish PropertySelectors, QueryShaper, the EF add-on, then the three provider packages, and
    tag `propertyselectors-v0.12.0-preview`, `queryshaper-v0.16.0-preview` and
    `queryshaper-entityframeworkcore-v0.16.0-preview` (the provider packages share the EF family's tag). **Done
    2026-12-11** (release commit `a619f93`). The `.Specification.Tests` kit is held back (owner, 2026-12-11): nobody
    uses it yet, and holding it keeps its API free to change; it ships with 1.0, in lockstep (117).
  - [x] 8c. Once nuget.org serves them, raise the baselines (PropertySelectors to `0.12.0-preview`, the shared one to
    `0.16.0-preview`, which the three provider packages now inherit), drop the suppression files, repack clean.
    **Done 2026-12-11:** all seven pack with no errors or warnings; the kit still has no baseline.
  - [ ] Publish the `.Specification.Tests` kit with 1.0 (the `adding-a-provider` guide and its README point to it).
  - [x] **8e. Another preview** (owner, 2026-12-11), for the demos' 0.16 findings and the C# semantics review
    (134–143): PropertySelectors `0.13.0-preview`, QueryShaper and the EF family `0.17.0-preview`, packed 2026-12-11.
    All 7 pack; PropertySelectors needs no suppressions, QueryShaper 6 and the EF add-on 4, all from `Page<T>`
    (136). Ranges `[0.13.0-preview, 0.14.0-a)` and `[0.17.0-preview, 0.18.0-a)`. Release tests: PropertySelectors
    3114, QueryShaper 1996, provider tests 1592. The kit is packed, not published.
  - [x] 8f. Published (owner, 2026-12-11); baselines raised to `0.13.0-preview` and `0.17.0-preview`, suppressions
    deleted; all 7 repack clean.
  - [x] 8g. Demo recheck: briefs `docs/demos/shapely-shop-0.17-brief.md` and `shapely-lens-0.17-brief.md` sent
    2026-12-11 (startup checks of 134 and 137, `Round` (138), `Page<T>`); reports in 2026-12-11: no regressions; findings N24–N26, R23–R25 logged in the demo sections.
  - [x] 📌 **Revisit (owner, 2026-12-11): how rounding half away from zero, and built-ins like it, are kept equal
    across .NET and each database.** The owner wants to be fully aware of how this is managed. Today (101, 134, 135):
    the built-in `Round` is `Math.Round(…, AwayFromZero)`; each preset rewrites it to a form EF translates
    (`Math.Round(x, d)`, which the databases round away from zero, but .NET to even); 135 keeps the built-in where EF
    computes in .NET (no row read) and keeps presets off in-memory sources. To review: every preset rewrite whose .NET
    meaning differs from the database's (SQLite's decimal math as `double`, date differences, accent folding, …),
    where each one can still run in .NET, and whether the kit proves each equal to the built-in.
    Frame agreed 2026-12-11 (owner): PropertySelectors' built-ins mean what C# means, except documented safety rules;
    the presets adapt them per database. Inventory and order: [csharp-semantics-review.md](csharp-semantics-review.md).
    **Done 2026-12-11:** decisions 138 (`Round` is C#'s), 139 (`CountDistinct` kept), 140 (cast truncation to PostgreSQL's
    preset), 141 (checked casts), 142 (`double` / 0 is null), 143 (casts not offered). Unreleased.
  - [ ] **Configuration rethink (owner, 2026-12-12):** decision 144 (stores required and bound to their context,
    sources and relations in the store builder, handles or lambdas for relation targets). Breaking, so
    another preview before 1.0. Three parts:
    - [x] Stores and sources (2026-12-15): `Store` / `StoreBuilder<TDb>`, `db`-only factories, required presets,
      `InStore`; 137's check gone.
    - [x] Handles and relations (2026-12-15): both relation forms in the store, checks at registration, the cross-store
      and startup checks gone; binding a store's own database picks the store for direct reads (144.17).
    - [x] Docs (2026-12-15): guides, changelog, upgrade guide.
  - [x] **N24=R24 after 144 (owner, 2026-12-12: own step, built after 144 so nothing is touched twice).** **Done
    2026-12-15 (decision 145):** every check at host start, none added to the end of `AddQueryShaper`. What 144
    leaves lazy: `MappedOnly<TDb>()` (EF model from DI), 134's checks that depend on it, the `ignoreAccents` check.
    Proposal: checks needing no DI at the end of `AddQueryShaper`; the rest via `ValidateOnStart` (in
    `Microsoft.Extensions.Options`), so a generic host fails at `StartAsync`; without a host, first resolve,
    documented. Needs its own decision.
  - [x] Then the rest of the 0.17 findings: N25 (146), N26 (147), R25, the `Policy` XML nit, NU1605 vs NU1109 (2026-12-16).
    Lens's away-from-zero ask became 148.
  - [x] **148: an app's own functions**, one lambda per type, with a preset's override where a database differs. Written
    2026-12-16.
    - [x] PropertySelectors: `SelectorFunction`, and a policy that carries it (2026-12-16).
    - [x] QueryShaper: `AddFunction`, in every request position and in the app's own selectors (2026-12-16).
    - [x] A preset's `OverrideFunction` (was `WithVersion`), and the startup checks (2026-12-16).
    - [x] Provider tests, docs, and the rounding advice corrected (2026-12-16).
  - [x] **8h. Another preview** for 144–148 and the 0.17 findings (2026-12-16): PropertySelectors
    `0.14.0-preview`, QueryShaper and the EF family `0.18.0-preview`. Ranges `[0.14.0-preview, 0.15.0-a)` and
    `[0.18.0-preview, 0.19.0-a)`. Suppressions: QueryShaper 10 (stores, relations, the `grouped` and `let` arguments),
    none elsewhere. Release tests: PropertySelectors 3170 (6 skipped), QueryShaper 2102 (1 skipped), provider tests 1622.
    Benchmarks in `lab/Benchmarks/Results/2026-12-16-preview`: allocations within 6% of `2026-12-11-step6`; times lower, but
    from a quieter machine, so no speedup is claimed. The kit is packed, not published.
  - [x] 8i. Published and tagged (owner, 2026-12-16); baselines raised to `0.14.0-preview` and `0.18.0-preview`,
    suppressions deleted; all 7 repack clean.
  - [ ] 8j. Demo recheck: briefs `docs/demos/shapely-lens-0.18-brief.md` and `shapely-shop-0.18-brief.md` written 2026-12-16,
    their steps tried on throwaway copies (Lens 259/260, the one failure pins R9; shop 124/124). Lens's stores were missing
    from its code again. Sent 2026-12-16. **Both reports in 2026-12-16: no regressions** (Lens 277/277, 22 saved reports and 30
    `.http` the same; shop 124/124, `.http` 148/148, 156 vendor checks). Both stores use the app's whole context as their
    database. Findings, in each demo's `docs/FINDINGS.md`. All built 2026-12-16 (N28 as decision 149: a hint in the error, not a preset picked by row type):
    - [x] **N27** (bug, 0.17 too; the shop wants it before 1.0): a comparison (`1 > 0`) or a literal `let` as the only `groupBy` key is a
      500 on an EF source (`GroupBy(o => @p)`).
    - [x] **N28** (rough edge): a store with a preset and no `o.QueryPreset`: unbound shapers have no rules and nothing says so. Asks for
      a startup warning.
    - [x] **N29** (message): `Subtotal|Round(50 + 49)` on PostgreSQL blames a cast.
    - [x] **R26** (docs): the `RoundAway` recipe in `configuration.md` needs its `double` overload: `2.5|RoundAway(0)` is a 400.
    - [x] **R27** (docs): the changelog's `Price|Round(50 + 49)` is a 400 only where it runs in .NET.
    - [x] **R28** (bug, minor): grouped completion inside `Count(` offers the aggregates.
    - [x] **R29** (message): `RoundAway(-1)` in memory is reported as "Round()'s digits".
    - [x] **R30** (docs): "Several databases" doesn't mention making the context the store's database.
  - [x] **8k. Stack overflow on an invalid nested argument** (found 2026-12-16, from a CI failure of 2026-12-11): the registry parsed a
    failed argument again inside the `catch`, which keeps the failed parse on the stack, so ~12 nested calls (~80 characters)
    ended the process on a 1.5 MB stack, through a QueryShaper filter too. The second parse and the per-level rethrows
    are outside their `catch` now. Tests: `SelectorLimitsTests.AnErrorInNestedArguments_DoesNotExhaustTheStack`, two more
    shapes in `ParserPropertyTests`. The CI failure itself was `SelectorLimitsTests` raising the global limits in parallel with
    the property tests; it runs alone now.
  - [x] 8m. Maps and default orders took the preset of their type's only store when no store was picked (134). Now the same rule as the
    client's selectors: the picked store's, otherwise `o.QueryPreset` (150, owner 2026-12-17). Breaking, so the next release is `0.19.0-preview`.
  - [x] **8l. Patch preview** for 8k and the 0.18 findings (packed 2026-12-16, not published): PropertySelectors `0.14.1-preview`,
    QueryShaper and the EF family `0.18.1-preview`. Ranges `[0.14.1-preview, 0.15.0-a)` and `[0.18.1-preview, 0.19.0-a)`: the
    higher minimums matter, since NuGet takes the lowest version a range allows. No suppressions. Release tests:
    PropertySelectors 3179 (6 skipped), QueryShaper 2105 (1 skipped), provider tests 1670. The packed packages refuse the crashing
    text in a throwaway app. Parser speed: same as `0.14.0-preview` in alternating runs, same allocations.
  - [x] 8n. Published (owner, 2026-12-16); baselines raised to `0.14.1-preview` and `0.18.1-preview`; all 7 repack clean.
  - [x] 8o. Deprecate the versions with the crash on nuget.org (owner; done by 2026-12-18).
  - [ ] 8p. Demo recheck: briefs `docs/demos/shapely-lens-0.18.1-brief.md` and `shapely-shop-0.18.1-brief.md` written 2026-12-16, tried on
    throwaway copies (package bump only, all tests pass). Sent 2026-12-16. Both reports are in.
    Lens's (2026-12-16): 283/283, 22 reports identical, `.http` 33 the same on both versions, crash fixed, R26–R30 closed. Built, unreleased:
    - [x] **R31** (bug, wider than reported): a value that names a field but is always the same (`Id / 0`, `If(1 > 0, 1, Id)`,
      `Flag || 1 > 0`) was a 500 as the only column on all three databases, and as a key or an order on SQL Server. EF simplifies it
      to a constant; `ConstantValues` now finds it while planning.
    - [x] **R32** (minor): a column that reads no row and can't be computed fails at its path.
    Shop's is in (2026-12-16): 124/124, `.http` 148/148, 156 vendor checks, crash and N27, N29 fixed; nothing severe for 1.0. Built, unreleased:
    - [x] **N30** (regression from N27's fix): `Now()` / `Today()` as a `groupBy` key read the app's clock, and the same column the database's.
    - [x] **N31** (message): the missing-preset hint names the type `WithContext` needs, and leaves it out where binding wouldn't pick
      the store (a store that reads its database out of a larger context).
  - [x] **8q. Patch preview** for N30, N31, R31 and R32 (packed 2026-12-17, not published): QueryShaper and the EF family
    `0.18.2-preview`; PropertySelectors stays at `0.14.1-preview`. Ranges `[0.14.1-preview, 0.15.0-a)` and `[0.18.2-preview, 0.19.0-a)`. No
    suppressions. Release tests: PropertySelectors 3179 (6 skipped), QueryShaper 2106 (1 skipped), provider tests 1724. The packed
    packages read `Id / 0` alone and group by `If(1 > 0, 1, Id)` and `Today()` in a throwaway app.
  - [x] 8r. Published (owner, 2026-12-17); the QueryShaper family's baseline raised to `0.18.2-preview`; all 7 repack clean.
  - [ ] 8s. Demo recheck: briefs `docs/demos/shapely-lens-0.18.2-brief.md` and `shapely-shop-0.18.2-brief.md` written 2026-12-17, tried on
    throwaway copies (package bump only, all tests pass). Sent 2026-12-17. Both reports are in (2026-12-17): no regression but N32, all earlier findings fixed, nothing severe for 1.0. Lens 291/291, 22
    reports identical; shop 124/124, `.http` 148/148, 1,890 requests compared on both versions.
    - [x] **N32** (regression of 0.18.1, as in 0.18.0): rows in memory read the clock once per row. Once per query now (`ClockOnce`). Unreleased.
    - [x] **N33** (message): precise errors for a value that reads no row. Unreleased.
    - [x] **R33** (bug, wider than reported): `Sum` / `Min` / `Max` of a value that is always `null` was a 500 on SQL Server in every part of a
      request, and on PostgreSQL for `Sum`, and for `Min` / `Max` in `having`. A rule in the core (`NullAggregates`, 120.7; owner). Unreleased.
      After 1.0, on SQL Server: `Max(If(Flag, Id / 0, Id / 0))` and `Max(DateOnly("2000-01-01"))`.
  - [x] **8t. Preview** for decision 150 and N32, N33, R33 (packed 2026-12-17, not published): QueryShaper and the EF family
    `0.19.0-preview` (one behavior break); PropertySelectors stays at `0.14.1-preview`. Ranges `[0.14.1-preview, 0.15.0-a)` and
    `[0.19.0-preview, 0.20.0-a)`. No suppressions. Release tests: PropertySelectors 3179 (6 skipped), QueryShaper 2113 (1 skipped), provider
    tests 1748. The packed packages checked in a throwaway app: R33, N32, and a map in and out of a store.
  - [x] 8u. Published (owner, 2026-12-17); the QueryShaper family's baseline raised to `0.19.0-preview`; all 7 repack clean.
  - [ ] 8v. Demo recheck, meant as the last before 1.0: briefs `docs/demos/shapely-lens-0.19-brief.md` and `shapely-shop-0.19-brief.md` written
    2026-12-17, tried on throwaway copies (package bump only: Lens 291, shop 124 pass). Sent 2026-12-17. Awaiting the reports (Lens from R34, shop from N34).
    Lens's is in (2026-12-17): 296/296, 22 reports identical, R33 fixed, no regression. It would hold 1.0 for R34. Reproduced here on the three
    databases; not built:
    - [x] **R34** (built 2026-12-17, 151; bug, old): over rows in memory, a value .NET can't compute for one row is a 500: `Substring` past the end of the text (the three
      databases return the text there is), `Replace` of an empty text, decimal overflow and dates out of range. A null argument
      (`Substring(0, Number / 0)`) is a 500 on the databases too, and so are a negative length, `Sqrt` of a negative and `Log(0)` on
      SQL Server and PostgreSQL. Memory now gives what the databases agree on, else a 400 (owner).
    - [x] **R35** (built 2026-12-17, 153; bug, wider than reported): `Max` / `Min` of a `bool` is a 500 on SQL Server and PostgreSQL, and of a `Guid` on PostgreSQL.
    - [x] **R36** (built 2026-12-17; minor): `Lines|Max(Quantity / 0)` as a key was a 500 on SQL Server: a key already settled to `null` was sent to it.
    - [x] **R37** (built 2026-12-17): a blend with only constant columns was a 400 that names `JoinRow`. Rows in memory need no key, so it works now.
    - [x] Overflow of a whole number in memory is a 400 (found here, built 2026-12-17, 154).
    - [ ] Noticed, after 1.0: literals multiplied inside a value a database computes (`Number + 2000000000 * 2`) wrap, since EF computes them in C#.
    Shop's is in (2026-12-17): 124/124, `.http` 148/148, 156 vendor checks, N32 and N33 fixed, no regression over 6,700 requests compared on
    both versions; nothing it would stop 1.0 for. Reproduced here on the three databases; not built:
    - [x] **N34** (built 2026-12-17; bug, wider than reported): `Average` of an always-`null` `decimal`, `double` or `float` is a 500 on PostgreSQL and SQL Server.
      R33's rule (`NullAggregates`) left `Average` out.
    - [x] **N35** (built 2026-12-17, 152; bug, wider than reported), PostgreSQL: a date filter value works with `Z` or without it, depending on the column, and the other form
      is a 500. A plain `DateTime` (`timestamptz`) needs `Z`: `"2026-11-20"` fails. `.Date` of a `DateTimeOffset` needs none. Both work now (owner).
    - [x] **N36** (docs, done): each side of a blend reads its own clock.
  - [x] **8w. Patch preview** for R34 to R37, N34 to N36 and the overflow (packed 2026-12-17): QueryShaper and the EF family
    `0.19.1-preview`; PropertySelectors stays at `0.14.1-preview`. Ranges `[0.14.1-preview, 0.15.0-a)` and `[0.19.1-preview, 0.20.0-a)`. No
    suppressions. Release tests: PropertySelectors 3179 (6 skipped), QueryShaper 2152 (1 skipped), provider tests 1884. The packed
    packages checked in a throwaway app: R34, N34 and the overflow.
  - [x] 8x. Published (owner, 2026-12-17); the QueryShaper family's baseline raised to `0.19.1-preview`; all 7 repack clean.
  - [x] 8y. Demo recheck, the last before 1.0: briefs `docs/demos/shapely-lens-0.19.1-brief.md` and `shapely-shop-0.19.1-brief.md` written
    2026-12-17, tried on throwaway copies (package bump only: Lens 296, shop 124 pass). Sent 2026-12-17. Awaiting the reports (Lens from R38, shop from N37).
    Lens's is in (2026-12-17): 296/296, 4,280 requests compared, R34 to R37 fixed, no regression, nothing it would stop 1.0 for. Reproduced
    here and built 2026-12-17 (owner: all three before 1.0), unreleased:
    - [x] **R38** (bug, minor): on SQL Server, a written negative length (`Number|Substring(0, -1)`) is a 500 on a column with a maximum length
      (`nvarchar(20)`): error 536. On `nvarchar(max)`, the kit's column, it's 537, which the preset knows. 536 added, and such a column in the kit.
    - [x] **R39** (bug, minor): on SQL Server, a `decimal` that fits the server's type but not .NET's is a 500 (`SqlTypeException`). A 400 on the others.
    - [x] **R40** (friction, minor): in memory, a value out of range in a filter, `having`, order or key had the list's path, without the index. `RequestPart` marks each part while planning; `CheckedValues` reads it.
    - The known limit on literals covers aggregates too: `Max(2000000000 * 2)` wraps on the three databases.
    Shop's is in (2026-12-17): 124/124, `.http` 148/148, 6,700 requests compared, N34 to N36 fixed; N37 would stop 1.0. Reproduced here; not built:
    - [x] **N37** (built 2026-12-17, 155; regression of 0.19.1, from N35's fix), PostgreSQL: a filter on `.DateTime` of a `DateTimeOffset` inside `Max`, `If`, `AddDays`, or with
      `In` on a nullable one, is a 500 in every form. EF casts it back to `timestamptz` in some places and not in others, so no single kind is right.
      `UtcDateTime` is the same time there and never fails: reading `.DateTime` as it, in filters, fixed all 52 failing cases of a grid of
      about 850 and changed no other result.
    - [x] **N38** (rough edge, built 2026-12-18, 157): `NaN` and infinity, computed in memory or from literals only, can't be written by `System.Text.Json`: a 500 in the app.
      Now a 400 at its part, as on SQL Server and PostgreSQL; SQL Server's `Pow(0, -1)` (8134) too. Left: SQLite's own infinity, literals inside a database's value.
    - [x] **N39** (rough edge, built 2026-12-18), PostgreSQL: a date it can hold and .NET can't (`CreatedAt|AddYears(9000)`) is a 500 (`InvalidCastException`).
      Now a 400 (`DateOutOfRange`): the preset's `RecognizeDataError` knows Npgsql's read failure (an `InvalidCastException` over `ticks`).
    - [x] **N40** is R40.
    - [x] **N41** (found here and built 2026-12-17, 155.5; old, not in the demos), PostgreSQL: a cursor ordered by `UtcDateTime`, or by `.DateTime` of a nullable
      `DateTimeOffset`, was a 500.
    - [x] **N42** (found here and built 2026-12-17, 156; old, wrong values), PostgreSQL with a session time zone other than UTC: a column or key with `.DateTime` of
      a nullable `DateTimeOffset`, or inside `Max` or `First()`, was off by the zone's offset. EF casts it to `timestamptz`, which reads it in the session's zone.
      Such columns and keys are now a UTC `DateTime`; a required one had no `Z`, and `UtcDateTime` was a `DateTimeOffset`.
  - [x] **8z. Patch preview** for N37 to N42 (packed 2026-12-18): QueryShaper and the EF family `0.19.2-preview`; PropertySelectors
    stays at `0.14.1-preview`. Ranges `[0.14.1-preview, 0.15.0-a)` and `[0.19.2-preview, 0.20.0-a)`. No suppressions. Release tests:
    PropertySelectors 3179 (6 skipped), QueryShaper 2184 (1 skipped), provider tests 2000. The packed packages checked in a throwaway app: N38.
    The PostgreSQL package has a Breaking entry (156): a demo on PostgreSQL reads `.DateTime` columns with `Z`.
  - [x] 8z.1. Published (owner, 2026-12-18); the QueryShaper family's baseline raised to `0.19.2-preview`; all 7 repack clean.
  - [x] 8z.2. Demo recheck for 1.0: briefs `docs/demos/shapely-lens-0.19.2-brief.md` and `shapely-shop-0.19.2-brief.md` written 2026-12-18,
    tried on throwaway copies (package bump only). Shop 124 pass. Lens 311 of 315: its 4 `NonFiniteNumberTests` expect `NaN` written as
    `null` and get 157's 400, as the brief explains; Lens decides. Sent 2026-12-18. Awaiting the reports (Lens from R41, shop from N43).
    Lens's is in (2026-12-18): clean, nothing it would stop 1.0 for. 319/319 after re-pinning the 4 tests; 22 saved reports and the `.http`
    file unchanged; 4,280 requests compared: no 500 left, 240 with R40's precise path, 8 from 500 to 400 (R38, R39), 72 from 200 to 400, all a
    computed `NaN` or infinity (157). Lens accepts 157 and keeps writing `NaN` in the data as `null`. Reproduced here; not built:
    - [x] **R41** (friction, minor; built 2026-12-18, owner: before 1.0): `Exp(1000)` and `Pow(n, 999)` overflow with the `Overflow` message, which names casts and arithmetic
      the request doesn't have. In memory, `Exp`, `Pow`, `Sum` and `Average` name themselves; in the database the message names `Exp()` and `Pow()`, and the hint lists those calls.
    Shop's is in (2026-12-18): no regression, nothing it would stop 1.0 for. 124/124, `.http` 148/148, vendor checks 156/156, 3,116 crash-set
    requests with no 500; paired grids identical but for 157's and N40's more precise 400s. N37: a new grid of 5,276 requests, all right in UTC
    and in Mexico City (on 0.19.1, 3,552 were 500s). 156 and N42 confirmed for columns, keys, `Max`, `First()`, `let`, blends, unions and
    order; the UI's `new Date(value)` now shows `.DateTime` columns right. N38, N39 fixed. Not checked: N41 (no cursor endpoint). Reproduced here; not built:
    - [ ] **N43** (bug, minor, not a regression; wider than reported; owner: after 1.0): a literal-only `NaN` or infinity inside an aggregate is a 500 on all three
      databases: `Max(Sqrt(0 - 1))`, `Sum(…)`, `Min(Log(0))`, `Average(Exp(1000))`. EF computes the literal in C# and sends `NaN` untyped
      (PostgreSQL) or as a column name (SQL Server, SQLite). Same cause as 154's and 157's limit on literals inside a database's value; a filter
      `Sqrt(0 - 1) > 0` is a 200 with no rows.
    - [x] **N44** (docs, done 2026-12-18): 157's limit "`NaN` comes back as it is" means a 500 from System.Text.Json with default options. Said so in
      `concepts/errors.md` (the limit on literals inside a database's value, which wasn't there) and in 157, with N43's aggregates. `shapely-lens` and `shapely-shop` (both on PropertySelectors `0.11.0-preview` / QueryShaper
    `0.15.0-preview`): the upgrade guide `docs/upgrading-to-1.0.md` covers every change since; Lens must set
    `MaxBlendSides` for its blends (122). Findings logged in their ROADMAP sections.
    **Sent 2026-12-11** (`docs/demos/shapely-lens-0.16-brief.md`, `docs/demos/shapely-shop-0.16-brief.md`), tailored from a
    read of each demo: Lens moves to two stores (Sales, Events) and sets `MaxBlendSides`; the shop to
    `PostgreSqlPresets.Default.MappedOnly<AppDbContext>()` and `page.Items`. Awaiting their reports (shop from N22, Lens
    from R21; R19 still open).
- [ ] **9. Release 1.0.0** (owner, 2026-12-18: straight to `1.0.0` for both libraries, no rc; the EF base, provider packages and kit go to `10.0.0`, following EF Core as 037.2 and 117.1 say). First a walk-through of points the owner raises:
  - [x] 9a. `decimal` and `double` (2026-12-18). A PostgreSQL probe found its `Round` on a `double` kept 15 significant digits; now through the
    value's text (158, unreleased). A value just below a half rounds as written (`2.675` → 2.68): kept and documented (owner).
  - [ ] 9b. The repository split (039) comes before 1.0, since the packages carry their repository (URLs, SourceLink, README links) for good.
    Order: split, QueryShaper on a PropertySelectors package reference, PropertySelectors 1.0.0, then QueryShaper and its family 1.0.0.
    Names (owner, 2026-12-18): `steverzag/property-selectors` and `steverzag/query-shaper`. History: each keeps its own files' (039.2).
    `lab/` goes to `query-shaper` as it is; `SelectorBenchmarks` becomes a benchmarks project of `property-selectors` (owner, 2026-12-18).
    Docs (owner, 2026-12-18; amends 039.2): each repository gets the whole `decisions.md` and `ROADMAP.md`, then each copy is cleaned of what
    doesn't concern its product. Numbers stay as they are; new decisions go on from 160 (`PS-160`, `QS-160`). `docs/demos/` and
    `upgrading-to-1.0.md` go to `query-shaper`, `csharp-semantics-review.md` to `property-selectors`. A decision cleaned out of a copy
    leaves a one-line stub with its title and a link to the other repository, so every cited number resolves.
    This repository (owner, 2026-12-18): stays public (the previews and SourceLink point here); after the split, a README that points to the
    two new ones, CI removed, then archived on GitHub (owner).
    Defaults (owner, 2026-12-18): each repository keeps its own product's tags, names unchanged; a copy of `ci.yml` on its own solution
    (query-shaper's runs the provider tests through Testcontainers); validation baselines carry over (`0.14.1-preview`, `0.19.2-preview`; the kit
    has none until 1.0); `Steverzag.PropertySelectors.sln` and `Steverzag.QueryShaper.sln`, each with its own `Directory.Build.props` and URLs.
    **Prepared 2026-12-18:** history filtered with `git filter-branch`, files and links split, suites pass in both; next, the owner creates the
    GitHub repositories and pushes, then 1.0.0.
  - [x] 9c. Survey of similar libraries again (2026-12-18; kept out of the docs, owner). One change for 1.0: PropertySelectors targets `net10.0`
    (159, unreleased); `net9.0` went out of support on 2026-11-10.
  - [x] 9d. PropertySelectors `1.0.0` (released 2026-12-18): `VersionPrefix` `1.0.0` with no suffix, changelog dated, validation passed against
    `0.14.1-preview` (PKV006 suppressed for `net9.0`); 3179 tests pass. Tagged `propertyselectors-v1.0.0` at `78f943d` and on nuget.org. Once
    nuget.org served it, `PackageValidationBaselineVersion` raised to `1.0.0` and `CompatibilitySuppressions.xml` dropped. QueryShaper then moves to it.

### Before 1.0 (wanted for the production release)

Items wanted before the production release, discussed 2026-12-02. Each one needs a decision before it's built; the
points below are the recommendations from the discussion, not yet accepted.

- [x] **Condition selectors (PropertySelectors).** A complex selector, like arithmetic, whose result is `bool`:
  `5 > 4`, `Price > Cost`, `Price > Cost || (A && B)`. Operators: `==`, `!=`, `<`, `>`, `<=`, `>=`, `&&`, `||`, and
  unary `!`, with nested groups.
  - **Decided and implemented 2026-12-03 (decision 079); released in PropertySelectors `0.5.0-preview`.** Settled on top of the recommendations
    below: an enum compares with a member name in quotes; `null` is a literal now; a `bool?` operand of `&&` / `||` /
    `!` is rejected with a hint (`X == true`); literals that are operands in a condition are built as parameters
    (moved here from Phase 6's "Query optimization"; function arguments and plain arithmetic keep constants). The
    arithmetic tokenizer and parser now read the whole expression grammar; the nodes are `ConditionSelector<T>` /
    `ConditionSelector` in `ConditionSelectors/`. Docs: "Conditions" in `property-selectors.md`, the grammar, the
    PropertySelectors changelog.
  - Tests: 146 in `ConditionSelectorTests` (values, precedence, nulls, `bool?`, enums, type rules, syntax, `||` vs
    pipe, parameters, `ToString()`, limits), 7 in `SelectorCompletionTests`, 26 on SQLite in
    `ConditionSelectorFilterTests` (rows, C# null semantics, enum names, parameters in the SQL, `IS NULL`), 28 per
    provider in `ConditionSelectorProviderTests` (database rows = in-memory rows on SQLite, SQL Server and PostgreSQL,
    including nullable comparisons). One existing test case changed: `Name||Amount` was an empty step, now `Name| |Amount`.
  - **Follow-ups, done 2026-12-03.** A public `OperatorCatalog.After(type)` (`OperatorMatch`: `Text`, `OperatorKind`)
    lists the operators a selector accepts after a value. `SelectorContinuations.Operators` offers them after a whole
    operand while typing, without comparisons that would chain and with `&&` / `||` once the expression is a `bool`.
    `FieldDescription.Operators` and `QueryDescription.Operators` show them in `DescribeFields`. `query-shaper.md` has
    a "Condition fields" section on when to use one instead of the `FilterNode` tree. Tests: 41 in
    `OperatorCatalogTests` (by type, completions in and out of conditions, inside arguments, every offered operator
    parses, member filter), 2 in `QueryDescriptionTests`, and 3 more on SQLite (order, `groupBy` and a mapped `bool`
    column from a condition).
  - **`||` vs the pipe: longest match.** Two adjacent pipes are never valid today (they'd leave an empty step), so the
    tokenizer reads `||` as OR and a lone `|` as the pipe, as C# does with `|` / `||`. `| |` (with a space) stays an
    empty step and an error; `A|||B` reads as `||` then `|B` and fails. Additive under 032.3, once a test pins `||` as
    rejected today. The work is in the places that read `|` greedily: `ArithmeticOperationTokenizer.ReadChain` and
    `PipeFollows` (it looks past whitespace, so `Cost || X` would continue the chain), the analyzer that routes a
    selector to the arithmetic parser, and the completion boundary characters (`SelectorContinuations`). Keywords
    (`and`/`or`) were set aside: they collide with identifiers and would be a second spelling.
  - **One expression parser:** extend the arithmetic parser rather than add a separate one, since comparisons mix
    with arithmetic (`Price * 1.21 > Cost + 5`). Precedence as in C#, loosest first: `||`, `&&`, `==`/`!=`,
    `<`/`>`/`<=`/`>=`, `+`/`-`, `*`/`/`, unary `-`/`!`, then the operand, a whole chain (the pipe binds tighter than
    any operator). New nodes: comparison, logical and not (or one `ConditionSelector` with kinds). Each one is a
    generic/non-generic pair, like arithmetic (decision 078 kept that pattern).
  - **To decide:**
    - Comparison types: numbers widen as in arithmetic; dates against the same date type; `bool`, `Guid` and enums
      against their own type. Strings: only `==`/`!=` (C# has no `<` on strings; `Compare()` covers ordering).
      Whether an enum compares with a string literal (`Status == "Active"`), as QueryShaper's filters already parse.
    - Nulls: a `null` literal (`ShippedAt == null`; additive, `null` is a property lookup today). Nullable
      comparisons follow C# (`int? > int` is `bool`, false on null), which EF keeps in SQL; pin it with a provider
      test. `&&`/`||` on a `bool?` operand: reject with a hint (`X == true`) rather than convert silently.
    - Reject chained comparisons (`a < b < c`) and a single `=` (hint: `==`).
    - String equality is ordinal in memory and follows the collation in SQL: document it.
    - `ToString()`: canonical spacing and only the parentheses precedence needs. `SelectorLimits` depth counts
      logical nodes; completions offer operators after an operand.
    - Versioning: additive under 032, but large enough for a minor with its own grammar section.
    - Literals a client sends in a condition should be parameters, not constants (see Phase 6, "Query
      optimization").
  - **QueryShaper:** a condition is a `bool` field: mapped (`ForMember(d => d.IsProfitable, "Price > Cost")`),
    ordered, grouped, filtered with `Equals true`. It's a second way for a client to filter, outside the `FilterNode`
    tree; fine for trust (operands are still selectors under the member filter and limits), but the docs should say
    which to prefer. `DescribeFields` and `FunctionCatalog.After(typeof(bool))` should show it.
  - **Follow-ups it enables (separate items):** `Where(cond)` on a collection
    (`Lines|Where(Quantity > 5)|Sum(Quantity * UnitPrice)`), `Any(cond)` / `All(cond)` and a `Count(cond)` overload
    (conditional aggregates for reports). Their condition reads on the element, like an ordering key. `CASE WHEN` is
    the next item, `If` / `Switch`.

- [x] **Conditional values: `If` and `Switch` (PropertySelectors).** SQL's `CASE WHEN`, as two functions (agreed
  2026-12-02), one per SQL form. Functions rather than new syntax: a ternary (`a ? x : b`) needs `:`, which is
  reserved for chain aliases (031.2), and nests badly; SQL keywords (`case when … end`) collide with identifiers. As
  functions they fit the registry (variadic signatures, as `Coalesce`), completions and `FunctionCatalog`, and are
  additive under 032.
  - **Decided and implemented 2026-12-03 (decision 080); released in PropertySelectors `0.5.0-preview`.** The optional else gives null (lifted to
    nullable); `Switch`'s matches are any operand `==` accepts, literal matches as parameters; a piped `If` is allowed,
    with the piped value as the first condition. Code in `ConditionalSelectors/`; `FunctionCategory.Conditional`. Docs:
    "Conditional values" in `property-selectors.md`, the PropertySelectors changelog.
  - Tests: 61 in `ConditionalSelectorTests` (both forms: values, unification, no else, nesting, per-element aggregates,
    null subjects, `bool?` hint, errors, parameters, `ToString()`, catalog), 8 on SQLite in
    `ConditionalSelectorFilterTests` (filter, custom sort, buckets, `CASE` in the SQL, mapped columns, 010.9), 37 per
    provider in `ConditionalSelectorProviderTests` (select, order, group by and where agree with memory on SQLite, SQL
    Server and PostgreSQL). The provider probe found nothing specific to `CASE`: SQL Server groups by a `CASE` with
    parameters; SQLite can't order by a `decimal` result; PostgreSQL orders nulls last (073).
  - **`If(cond1, value1, cond2, value2, …, [else])`**, the searched form (like Excel's `IFS`):
    `If(Price > 100, "High", "Low")`, `If(Price < 10, "Cheap", Price < 100, "Mid", "Premium")`,
    `If(IsActive, Name, "—")`. Builds nested `Expression.Condition`, which EF translates to `CASE WHEN`. An even
    argument count means no else: the result is null when nothing matches, as in SQL, and a value type is lifted to
    nullable (076).
  - **`Value|Switch(match1, value1, …, [else])`**, the simple form (C#'s switch expression, SQL's `CASE x WHEN`):
    `Status|Switch("Open", 1, "Pending", 2, 3)`. Sugar for `If(Status == "Open", 1, …)` without repeating the subject;
    the piped value is its first argument (016). It needs its own name because a piped `If` would read the piped value
    as its first condition. Matching uses the condition selectors' `==` rules.
  - **Order of work:** `If` can ship before condition selectors, taking conditions that are already `bool` (`bool`
    properties, `Contains()`, `StartsWith()`, `IsNullOrEmpty()`), and gains comparisons when they land. `Switch`
    depends on their `==`, so it comes after.
  - **To decide:**
    - Result type: the values unify as in `Coalesce` (numbers widen, `int` with `decimal` gives `decimal`); mixing a
      string and a number is an error; nullable if any value is nullable or there's no else.
    - The else: optional (null when nothing matches, as in SQL and 076) is the lean.
    - What `Switch` matches: literals only at first (simpler type checks, covers the common use), or any selector. A
      null piped value goes to the else.
    - Readability of the pairs: nothing in the text groups a condition with its value. A `cond => value` form was
      considered and set aside (a new token for one function); one pair per line in the docs and `ToString()` may be
      enough.
    - Limits: a long `If` nests one level per pair, so `SelectorLimits` depth applies; decide whether to also cap the
      argument count or leave it to the length limit.
    - Provider probe on SQLite, SQL Server and PostgreSQL: `CASE` in select, where, order by and group by (SQL Server
      is strict about grouping by an expression), mixed value types, and the no-else case.
  - **QueryShaper:** buckets for reports (`groupBy: If(Price < 10, "Cheap", Price < 100, "Mid", "Premium")`), a custom
    sort order (`Status|Switch("Open", 1, "Pending", 2, 3)`, a common grid request that today needs a database
    column), conditional aggregates through per-element aggregates (063: `Lines|Sum(If(Returned, 0, Quantity))`, which
    covers part of the `Where` / `Count(cond)` follow-ups above), and mapped columns
    (`ForMember(d => d.Tier, "If(Orders|Count() > 10, \"Gold\", \"Standard\")")`).

- [x] **Cursor (keyset) pagination (QueryShaper).** Paging by index and size (`Skip`/`Take`) reads and discards every
  earlier row on a deep page, and repeats or skips rows when the data changes between calls. A cursor is the order
  values of the last row seen; the next page starts strictly after them, so an index takes the database straight
  there and the pages don't shift. For infinite scroll, feeds, exports and syncs; page numbers stay for grids that jump
  to "page 7 of 40".
  - **Decided and implemented 2026-12-03 (decision 081); released in QueryShaper `0.7.0-preview`.** As recommended below, with two changes
    found while building it: nullable keys are supported rather than rejected (a string's type can't say whether its
    column allows null, so rejecting would have ruled out every string order); a cursor places nulls where `OrderNulls`
    says, or last when unset. And the core's "declared unique last field" is the configured default order. API:
    `ApplyCursorPaged` (core), `ApplyCursorPagedAsync` (EF add-on, always ends with the primary key),
    `IQueryShaper.ApplyForCursor`, `CursorPage<T>`, `PageRequest.After`. Docs: "Cursor paging" in `query-shaper.md`.
  - Tests: 99 in `CursorPaginationTests` (SQLite and in memory), 29 per provider in `CursorPaginationProviderTests`.
  - **Open, found on the way:** a cursor is readable base64 JSON, so it shows the default order's and primary key's
    values even when the member filter hides them (documented). A protected cursor (signed or encrypted) is a
    possible later option. Also later: `before`, an optional total count, grouped requests by cursor.
  - **Builds on the stable order.** Keyset needs a complete order ending in a unique key; the default order and its
    tie-breakers already give that. The next page, for `CreatedAt desc, Id asc`, is
    `CreatedAt < @c OR (CreatedAt = @c AND Id > @id)`, generalized to n keys with each key's direction (EF doesn't
    translate row-value comparisons), plus a redundant `CreatedAt <= @c` so an index can be used. Values are
    parameters. Fetch size + 1 rows for `hasMore` instead of a `COUNT`.
  - **To decide:**
    - API: separate methods, not an option, since the mode is a per-endpoint choice: `ApplyCursorPaged` (core) and
      `ApplyCursorPagedAsync` (EF add-on). In the request, `page: { size, after: "…" }`; `index` with `after` is a 400
      at `page`.
    - The cursor: opaque text (base64url of JSON) with the last row's order values and a fingerprint of the order it
      was made for. A cursor with a different order is a 400 at `page.after`. Filters may change between calls (the
      usual convention), to confirm.
    - Signing: not needed for security, since the values are parameters checked against each key's type and
      tampering only moves the start, like a different filter. Possibly an option (ASP.NET Data Protection), not the
      default.
    - Exact round trips: `DateTime` / `DateTimeOffset` precision and kind (read back from the database, so already at
      its precision), `double` in a round-trip format, `decimal` exact. Tests on the three providers.
    - Nullable order keys, the hard part: a null breaks `<` / `>` and the null position changes the condition. Lean:
      (a) reject a nullable key in cursor mode with a clear error first; (b) later, `IS NULL` branches that follow
      `OrderNulls` (required then, since each database places nulls differently).
    - Computed keys (`Reviews|Average()`): they work, but no index helps them. Lean: allow and document.
    - The order values come out alongside the result: the result is the mapped DTO and the keys may not be in it, so
      the query returns each row's key values next to the DTO (in effect `Select(x => new { Item = map(x), Keys = … })`)
      to build the next cursor. The main implementation detail.
    - Previous page: `before` (reverse the order, take, flip in memory) or forward only. Lean: forward first.
    - Response: items, `nextCursor` (null at the end), `hasMore`; no total count by default (avoiding it is part of
      the point), possibly an optional one. Relates to "A standard response type" in section 6: one per paging mode.
    - Grouped requests: possible over the group keys; later, grids and lists first.
  - Among similar libraries, Hot Chocolate (Relay connections) and OData (`$skiptoken`) have it; Gridify and Sieve
    don't.

- [x] **Namespaces by scenario (all three packages).** Raised 2026-12-03: a Shapely Shop endpoint needed six QueryShaper
  `using`s, because the namespaces followed the folders. **Decided and implemented 2026-12-03 (decision 082); released in
  PropertySelectors `0.6.0-preview` and QueryShaper `0.7.0-preview`.** QueryShaper: what a request uses in `Steverzag.QueryShaper`; the trusted extensions in
  `Steverzag.QueryShaper.Linq`, so an endpoint isn't offered them; startup setup in `Steverzag.QueryShaper.Configuration`;
  `AddQueryShaper` and the EF add-on's `Use…` options in the Microsoft namespaces callers already import. PropertySelectors
  was already split by scenario; `Extensions` merges into the root, `MetaData` becomes `Metadata`, and the
  function-description enums move from `Registration` to the root. Breaking in all three packages; no behaviour change.
  Docs: "Namespaces" in `query-shaper.md`, the three changelogs.
  - Left: `SelectorsMetaDataTree` keeps its spelling (a type rename, set aside in 082).

- [x] **Method names say what they return (all three packages)** (accepted 2026-12-04, decision 086). `Query` /
  `QueryTable` for a checked query that hasn't run; nouns for a result that has (`Page`, `CursorPage`, `Table`, each
  with `Async` in the EF add-on); the building blocks lose `Apply` (`Search`, `Filter`, `Order`); the trusted `Linq`
  layer uses LINQ's verbs (`Where`, `OrderBy`, `GroupBy`, …); the paging plumbing moves
  to `IQueryShaperPipeline`; `Next` (completion) becomes `Complete`. Obsolete forwarders, all removed before 1.0 with
  the `Group*` API. Ship with the `TableRequest` move so clients migrate once.
  - [x] Owner review of the names and the four open points (2026-12-04: nouns, `Complete`, LINQ verbs for the
    trusted layer (first `Unchecked…`, dropped the same day), removal before 1.0).
  - [x] Rename the unreleased table methods directly: `QueryTable`, `Table`, `TableAsync` (2026-12-04).
  - [x] The rest of the mapping with `[Obsolete]` forwarders, `IQueryShaperPipeline`, docs and upgrade notes
    (2026-12-04; `ObsoleteNamesTests` and `ObsoleteNextTests` cover the forwarders).
  - [x] Released with the table request in PropertySelectors `0.7.0-preview` and QueryShaper `0.8.0-preview`
    (2026-12-04).

### After 1.0

- [x] **Package validation in CI, and releases from tags** (2026-12-19). CI built and tested but never packed, and
  package validation runs only on pack, so a breaking change against `1.0.0` passed CI. `ci.yml` now packs after the
  tests and uploads the packages; checked by making a public constant internal, which failed the pack with `CP0002`.
  New `release.yml` on `propertyselectors-v*` tags: it checks the tag is on `main`, matches the packed version and has
  a dated changelog entry, then builds, tests and packs; after approval in the `nuget` environment it pushes to
  nuget.org through Trusted Publishing and creates the GitHub Release. Steps, intended breaks and recovery in
  [RELEASING.md](RELEASING.md). First used for `1.1.0` (2026-12-23).
- [x] **Filters on collections: `Where`, `Any`, `All`, `Count(cond)`, and `$` for the element** (decision PS-160,
  agreed 2026-12-19). `Lines|Where(Returned)|Sum(Quantity)`, `Tags|Any(Name == "x")` (`EXISTS`),
  `Lines|All(Quantity > 0)`, `Lines|Count(Returned)`, `Orders|Any()`; `$` names the element inside an element-scoped
  argument (`Tags|Any($ == "x")`, `Lines|Sum($.Quantity * $.UnitPrice)`). The existing scope rule holds: the four
  functions read their condition on the element, like the orderings and `Sum(arg)`. Out of scope: `All()` with no
  condition, the outer row inside a condition (chain aliases, 031.3), `Take`/`Skip`/`Distinct` (wish list item 2).
  - Code: the functions, `$` in the lexer and the chain parser, the element-scope check, `FunctionCategory.Filtering`,
    completion for `$`.
  - Docs: the scope rule stated in general in "Argument scope", `$` in the grammar, the function reference.
  - Tests: both forms, types, errors and hints, `ToString()`, completion, policies; translation on SQLite, SQL Server
    and PostgreSQL in the QueryShaper provider suites (`EXISTS`, filtered aggregates, `Count(cond)` per group).
  - Built 2026-12-19: 3303 tests and the fuzz run pass; package validation against `1.0.0` passes. Released in
    `1.1.0`.
- [x] **Part of a collection: `Take(n)`, `Skip(n)`, `Distinct()`, `DistinctBy(key)`** (decisions 163 and 164, wish list item 2).
  `Reviews|OrderByDescending(CreatedAt)|Take(3)|Average(Stars)`.
  - Built 2026-12-22: 3405 tests and the fuzz run pass; package validation against `1.0.0` passes. In a scratch app on EF
    Core 10, ten shapes translate on SQLite, SQL Server and PostgreSQL, and SQLite's results match memory's;
    `DistinctBy` translates on none, and
    `Take(Size)`, a count read from the row, fails on SQLite. Released in `1.1.0`.
- [x] **The row inside a per-element argument: `$root`** (decision 165, wish list item 30). `Lines|Any(Quantity > $root.Total)`.
  - Built 2026-12-22: 3451 tests and the fuzz run pass, with `$root` in the fuzz grammar; package validation against `1.0.0`
    passes. Released in `1.1.0`. `$parent` and aliases (031.3) stay open.
- [x] **A `Guid` compared with text** (decision 166, wish list item 25). `Id == "3f2504e0-…"`.
  - Built 2026-12-22: 3478 tests and the fuzz run pass, with `Guid` text in the fuzz literals; package validation against
    `1.0.0` passes. In a scratch app on EF Core 10, six shapes translate on SQLite, SQL Server and PostgreSQL with the id as a
    parameter, and SQLite's rows match memory's. Released in `1.1.0`.
- [x] **A value in a list: `In(…)`** (decision 167, wish list item 3). `Status|In("Open", "Pending")`.
  - Built 2026-12-22: 3534 tests and the fuzz run pass, with `In` in the fuzz grammar; package validation against `1.0.0` passes.
    In a scratch app on EF Core 10, six shapes translate on SQLite, SQL Server and PostgreSQL, and SQLite's rows match
    memory's. Released in `1.1.0`.
- [x] **A value for each element: `Select(value)`** (decision 169, wish list item 24). `Lines|Select(Quantity * Price)|Distinct()|Count()`.
  - Built 2026-12-22: 3616 library and 78 analyzer tests and the fuzz run pass, with `Select` in the fuzz grammar; package
    validation against `1.0.0` passes. In a scratch app on EF Core 10, 16 shapes translate on SQLite, SQL Server and PostgreSQL,
    and SQLite's results match memory's. Released in `1.1.0`. `SelectMany` stays open.
- [x] **Parsing without exceptions, and error codes: `TryParse`** (decision 170, wish list items 5 and 7).
  - Built 2026-12-22: 3685 library and 78 analyzer tests and the fuzz run pass, with a property that `TryParse` agrees with `Parse` and no
    error is `Other`; package validation against `1.0.0` passes.
    Released in `1.1.0`.
- [x] **A literal that doesn't fit, in the non-generic form** (found with 170). `Big == -1` on a `ulong` and `Price > 1e30` on a
  `decimal` were refused in the generic form and built in the non-generic one. Fixed 2026-12-22: both refuse them, with
  a fuzz property that compares the forms. The matches of `Switch`, which both forms took, are refused too.
  Released in `1.1.0`.
- [x] **Enums in arithmetic** (decision 171; found by the fuzz property above). Refused in both forms with a cast as a hint, and
  `ToInt()` and `ToLong()` take an enum. Built 2026-12-22, released in `1.1.0`.
- [x] **`Abs`** (decision 172, wish list item 27). Built 2026-12-22, released in `1.1.0`.
- [x] **The remainder operator, `%`** (decision 173, wish list item 26). Built 2026-12-22, released in `1.1.0`.
- [x] **Release PropertySelectors `1.1.0`** (2026-12-23). Tagged `propertyselectors-v1.1.0` at `dec2f01` and published to nuget.org
  by the release workflow; 3786 library and 78 analyzer tests pass. Once nuget.org served it,
  `PackageValidationBaselineVersion` raised to `1.1.0`.
- [x] **QueryShaper on `1.1.0`** (work in its repository; carried over from the items above; done, owner, 2026-12-23). Provider tests for the new
  functions, `$`, `$root` and `Guid` text; its presets hide `DistinctBy` or rewrite it (164); `TryParse` in place of its
  `catch` blocks (170).
- [x] **Collections in `In`** (decision 174, wish list item 31). `Status|In(:allowed)`, `City|In(Cities)`. Built 2026-12-23; not released yet.
  No list literal in the text: `In("Open", "Pending")` covers it, and it can be added later without a break.
- [x] **Result type checked at parse: `Parse<T, TResult>`, `TryParse<T, TResult>`** (decision 175, wish list item 6). Built 2026-12-23; not
  released yet.
- [x] **Members a selector reads: `SelectorExpressions.GetMemberReads`** (decision 176, wish list item 9). Built 2026-12-23; not released
  yet.
- [x] **Windows and other cultures in CI** (decision 177, wish list item 18). Done 2026-12-24: a Windows job, and both test projects under
  `tr-TR` and `de-DE`.
- [x] **A collection joined into text: `Tags|Join(", ")`** (decision 178, wish list item 28). Built 2026-12-24; not released yet.
- [x] **A `decimal` compared with any `double`** (decision 179, wish list item 32). `Price < Score`. Built 2026-12-25; not released yet.
- [x] **A value as text in a format: `Created|Format("yyyy-MM")`** (decision 180, wish list item 29). Built 2026-12-26; not released yet.
- [x] **Comparing selectors: compare `ToString()`, not the records** (decision 181, wish list item 11). Documented 2026-12-26, no code change.
- [x] **Mutation testing with Stryker.NET** (decision 182, wish list item 20). First baseline 2026-12-26: 88.34%, no bug found. See
  [MUTATION-TESTING.md](MUTATION-TESTING.md).
- [ ] **Limits per policy** (parked by the owner, 2026-12-22, until an app needs it; wish list item 8). Sketch, not decided:
  `policy.WithLimits(maxLength, maxDepth)`, where a limit not set follows `SelectorLimits`. To settle: whether a policy can raise the
  global limits or only lower them, and whether a second call replaces the first. To check: `Switch` and `In` read their piped text
  again when built, with no policy active, so a raised limit might not reach them.
- [ ] **Arguments that take only a literal** (to discuss). The owner's rule (167.6) is that an argument takes any selector.
  Exceptions today: `ElementAt`'s index and the text of `DateTime`, `DateTimeOffset`, `DateOnly` and `TimeOnly`.

### Phase 6: Later
- Source generator for selector discovery (trimming/AOT).
- **Move to the 1.0 versioning model** (decision 037): align `Steverzag.QueryShaper.EntityFrameworkCore`'s major with EF Core's, multi-target PropertySelectors and QueryShaper core on every supported .NET, and record in the add-on's CHANGELOG which core versions each add-on major pins.
- Additional providers (beyond EF Core), and a projection/`Select` DSL.
- **Cursors on unions** (decision 104.5): a branch tag plus each branch's key as the unique key. Until then a union
  read by cursor is a 400 at `dataSource.union` ("not yet").
- **Field access in selectors (idea, not decided).** Moved here 2026-12-11 from `query-shaper.md`'s "Possible settings"
  when that page was split (step 7). Selectors read only public properties: a public field, a `ValueTuple`'s `Item1`
  or a struct's public field is "not found" (decided 2026-11-25). A setting, off by default, would let both forms read
  public fields too, with the declared type taken from the field, the same way in both forms. It would belong to
  PropertySelectors (a global setting like `SelectorLimits`), exposed through QueryShaper's configuration. Off by
  default: EF Core translates mapped properties, so a field mostly helps in-memory queries, and it widens what a
  client can reach.
- **Joins and unions between database sources (QueryShaper).** Moved here from "Before 1.0" on 2026-12-03: the
  direction isn't clear yet. What stands:
  - **Works today:** QueryShaper takes any `IQueryable<T>`, so the server can build a join into a row type (`from o in
    db.Orders join w in db.WarehouseStock on o.Sku equals w.Sku select new OrderStockRow { … }`) or a union mapped to
    one DTO (`db.Orders.Select(… FeedItem …).Concat(db.Reviews.Select(… FeedItem …))`) and shape it; EF puts the
    filter, order and page on top as a subquery. Navigations (`Lines|Sum(Quantity)`) already let a client decide per
    request whether to join, along relations the model declares. Not yet probed on the three providers: inner and
    left joins, `Concat` / `Union`, with filters, order, paging, grouping and base search on top; watch search on a
    DTO, the default order on a source with no key, and EF's limits on set operations.
  - **The open need (2026-12-03):** one endpoint serving reports that need a join (Products with Orders) and reports
    that don't (Products only), letting the client choose, for tables the model doesn't relate.
  - **Fixed whatever the design:** the server decides which tables can be joined and passes each one's queryable
    (with its row restrictions, e.g. the tenant); a request never names an arbitrary table.
  - **Option A, `ApplyJoin(source, other, leftSelector, rightSelector)`:** the server joins when the request opts in
    (`if (request.Joins has "orders") source = source.ApplyJoin(db.Orders, …)`). Issues: the row type changes, and each
    combination of optional joins is a different type, so the request runs non-generic and the result is dynamic rows
    rather than a mapped DTO; field names on the pair need aliases (`Left.Left.Name` otherwise); a to-many join gives a
    row per order, not per product; keys chosen by the client could join any columns (cost), so keep them in server
    configuration.
  - **Option B, virtual navigations:** the server declares a relation the model doesn't have, e.g.
    `c.Relate("Orders", db.Orders, p => p.Sku, o => o.Sku)`, and selectors use it like a navigation
    (`Orders|Sum(Quantity)`), built as `db.Orders.Where(o => o.Sku == p.Sku)`. The source keeps its type (mapper, DTOs
    and descriptions unchanged), the client joins only by naming it, and keys stay on the server. Doesn't give flat
    product × order rows; needs a PropertySelectors hook that resolves a member name to a supplied expression (no EF
    dependency). To probe: translation of that correlated subquery on the three providers.
  - Also considered: named sources the client picks by name (`"source": "productSales"`), each built on the server.
  - **Joins: decided 2026-12-05 (decision 090).** Option B first, as relations to registered sources
    (`AddRelationMany`, `AddRelationOne`, one-to-one included, keyed by row type, written as members, only on a
    shaper bound with `WithContext`; CRM case: contacts and their web visits, form submissions, communications).
    Joins in the request (A′, a typed `JoinRow<TLeft, TRight>` nested left-deep, `inner` / `left`) recorded as the
    next step.
    - [x] Settle 090's open points (a–f, 2026-12-05): member syntax, nullable keys lifted at registration,
      `MaxRelationDepth`, bound shapers only (DTO maps and base search later), registration by row type with typed
      lambdas, names.
    - [x] Provider probe (090.8). **Done 2026-12-05:** passes on all three (090 probe note), 29 cases per provider in
      `RelationProviderTests`; one-to-one is one subquery per member. `MaxRelationDepth` defaults to 3.
    - [x] PropertySelectors: `SelectorMembers` (090.7, f). **Built 2026-12-05, released in `0.9.0-preview`:** attached with
      `MemberFilter.WithMembers`, seen by rules as stand-in properties, depth cap `WithMaxDepth` (090 amendments); 55
      cases in `SelectorMembersTests`.
    - [x] QueryShaper: `AddRelationMany` / `AddRelationOne`, member filters through relations, descriptions
      (`RelationKind`) and completion. **Built 2026-12-05, released in `0.10.0-preview`:** 22 SQLite tests in `RelationTests`.
    - [x] Provider tests of the real API on SQL Server and PostgreSQL. **Done 2026-12-05:** 14 cases per provider in
      `RelationRequestProviderTests` (42 in all), each comparing the database with LINQ to objects; a different
      restriction value reuses the compiled query.
    - [x] Settle joins in the request (A′), decision 091 (2026-12-05): request shape (`join` list with
      `relation`, `as`, `kind`; aliases rewritten to the nested pair), joins multiply as in SQL, relations and
      collection navigations, one-to-one allowed, rules per side, paging and search, joins in union branches (not
      after a union), `MaxJoins` 3 per source, the probe's scope.
    - [x] Provider probe (091.g). **Done 2026-12-05:** passes on all three (091 probe note), 25 cases per provider in
      `JoinProviderTests`; real `INNER` / `LEFT JOIN`s, and the pair is a struct (a class pair gets 076's null guard,
      which EF can't translate).
    - [x] Names (091.h). **Accepted as proposed 2026-12-06:** `join`, `relation`, `as`, `kind`, `JoinRow` (struct,
      `Steverzag.QueryShaper.Linq`, hidden like `UnionRow`), `MaxJoins`.
    - [x] Build: the `join` list on the table request and union branches, alias rewriting with errors in the client's
      text, `JoinRow`, `MaxJoins`; docs and CHANGELOG. **Done 2026-12-06, released in QueryShaper `0.11.0-preview`** (091 build note): 45 tests in
      `JoinTests`, 15 cases per provider in `JoinRequestProviderTests`.
    - [x] Settle the table request's data source, decision 092 (2026-12-06): `dataSource` (`TableDataSource`) holds
      `source`, `join` and `union`; branches nest their own; a plain break of `source` / `union`.
    - [x] Descriptions and completion with aliases (091.c): `Complete` / `CompleteWithInMemory(TableDataSource,
      prefix)`, `DescribeSource(TableDataSource, from, depth)` with `FieldDescription.Join`. **Done 2026-12-06,
      released in `0.11.0-preview`** (092 build note): 15 tests in `JoinTests`.
    - [x] Build 092: `source`, `join`, `union` under `dataSource` (request and branches), tests, docs, CHANGELOG
      upgrade notes (0.9 / 0.10 JSON before and after). **Done 2026-12-06, released in `0.11.0-preview`**; QueryShaper's
      `CompatibilitySuppressions.xml` covers the removed members until the baseline rises.
    - [x] Completion of a grouped table's columns with joins (092 build note): `grouped: true` on the data-source
      `Complete` overloads, so `Average(r.` offers the side's fields. **Done 2026-12-06, released in `0.11.0-preview`.**
    - [x] Release: QueryShaper minor with joins and `dataSource`; the EF add-on's QueryShaper range rises with it (it
      now reads `JoinRow`). In QueryShaper `0.11.0-preview` (2026-12-06), with 093; the suppressions file and Shapely
      Shop's move to `dataSource` are in that release's list.
  - **Unions: decided 2026-12-04 (decision 089).** For a report builder with no data source fixed per report: the
    server registers named sources (with their row restrictions), and a table request names one source or a `union`
    of them, each branch filling the same aliased columns; `Concat` into a fixed class with typed, nullable slots
    (like `GroupByKeys`, no runtime types). Joins stay open as above.
    - [x] Provider probe (089.10): `Concat` of three sources into one slot class, with a constant column, widened
      integers and `null` slots, then filter, group, count, order and page, on SQLite, SQL Server and PostgreSQL.
      **Done 2026-12-04:** passes on all three (089 probe note); unused slots never reach the SQL, the wide class
      compiles once per shape, an enum by name becomes a `CASE`. 12 tests per provider in `UnionProviderTests`.
    - [x] When the request supplies branch literals: check a parameter inside a set operation's projection. **Done
      2026-12-04:** string, decimal, bool and date literals as parameters translate on all three providers, and
      other values reuse the compiled query (089 probe note); 19 tests per provider in `UnionProviderTests` now.
    - [x] Found by the probe (general bug): in LINQ to objects, string filter conditions on a `null` string throw
      `NullReferenceException` (`CreateEqualsExpression` and siblings in `FilteringExtensions.cs` call the method on
      the value). Databases treat it as no match; memory should too. **Done 2026-12-05:** each one is guarded with
      `value != null &&`, so `null` never matches and the negations (`NotEquals`, `DoesNotContain`, …) match it, as
      all three providers do; 8 more tests per provider in `UnionProviderTests` check memory against the database.
      The base search had the same gap per lookup; guarded too (2 more per provider, 3 in `BaseSearchTests`).
    - [x] Owner choices (2026-12-04, 089.11): enums by name, integer + `decimal` widens to `decimal`, sources in
      app-wide configuration, tables only.
    - [x] Settle 089's remaining points (2026-12-04, 089.12): filters per branch; branch index + source key as hidden
      tiebreakers (cursor on a union a 400 at first); base search per branch with each source's configuration;
      20 slots per type (`MaxUnionColumns` 20), `MaxUnionBranches` 10. Names accepted as proposed: `source`,
      `union`, `UnionRow`, `MaxUnionColumns`, `MaxUnionBranches`.
    - [x] How a singleton shaper reaches the request's `DbContext` (2026-12-05, 089.14): `shaper.WithContext(context)`, a
      per-request derived shaper; sources register as `AddSource<TContext>`.
    - [x] Named sources: registration, `"source"` on the table request, `WithContext<TContext>`, the source catalog
      description. **Done 2026-12-05** (089 named sources note): `AddSource("Leads", (AppDb db) => …)`,
      `WithContext(db).TableAsync(request)`, `DescribeSources()` / `DescribeSource(name)`; 15 tests. The
      `AddSource<TContext, T>` signature was confirmed by the owner (14's `AddSource<AppDb>` form can't infer the source type).
    - [x] Unions: the slot class, type settling across branches, aliases, per-branch checks, filters and base search
      per branch, the hidden tiebreakers in reserved members (089.12), `MaxUnionColumns` / `MaxUnionBranches` in
      `QueryLimits`; docs and CHANGELOG. **Done 2026-12-05** (089 unions note): aliases rewritten to slots before
      parsing, every branch also sets its key slots (EF otherwise evaluates a literal-only branch on the client); 27
      unit tests, 9 per provider, passing on all three.
- **Request variables and one report request** (decided 2026-12-03, decision 083). Named selectors on the request
  (`"let": { "total": "Sum(Quantity)" }`, used as `:total`), a literal or an aggregate, over the filtered rows by
  default or `"over": "all"`; and one report request with optional `GroupBy` returning `Columns` + `Rows`, for custom
  reports built in a UI, next to `Apply<TIn, TOut>` for prebuilt ones.
  - [x] PropertySelectors: the name-resolution hook (`:name` resolves to an expression the caller supplies), shared
    with the chain aliases of 031.3 and virtual navigations (Option B above). **Done 2026-12-04, released in PropertySelectors `0.7.0-preview`** (083
    implementation note): `SelectorNames` (`AddValue`, `Add(name, expression)`, `Add<TRow, TValue>`), passed as
    `names.Parse<T>` / `filter.Parse<T>(text, names)`; a reference is written like a property and can be piped onward.
    Additive; package validation passes. Docs: "Caller-supplied names" in `property-selectors.md`. Left: completions
    don't offer names.
  - [x] QueryShaper: `let` on `QueryRequest` and the report request; literals as parameters; aggregates read once per
    scope before the cursor and the page; `filtered` variables rejected in filters. **Done 2026-12-04 for
    `QueryRequest`, released in QueryShaper `0.8.0-preview`** (083 amendment note): aggregates are subqueries computed once (plans checked on the
    three providers) instead of a query read first; literals keep their own type; `MaxVariables`. The report request
    gets `let` with the next item. Deferred: variables in maps, server variables, variables from variables.
  - [x] The report request: per-row columns without `GroupBy`, the grouped rules with it; replaces `GroupRequest`
    (obsolete first, upgrade notes). **Done 2026-12-04, released in QueryShaper `0.8.0-preview`** (083 table note): `TableRequest` /
    `QueryTable` / `Table(Async)` returning `TablePage` (renamed by 086) (`Table*` names, one `columns` list, order by
    column, `MaxAggregates` caps the columns); `let` in both modes; the `Group*` API is `[Obsolete]`, with upgrade
    notes in the CHANGELOG and `query-shaper.md`. Additive. Left: tables by cursor.
  - [ ] Settle the open points left in 083: missing variables on the DTO path, server variables. (Names, rules per
    mode, guard rails and paging were settled with the table request; literal types and empty sets with `let`.)
- **Values from neighbor rows, `Previous(n)` / `Next(n)`** (decided 2026-12-03, decision 084; reshaped 2026-12-04,
  decision 088). Compare a row with the rows around it (percent change from the previous quarter), computed in memory
  after reading, since EF doesn't translate `LAG`/`LEAD`. Built as QueryShaper's in-memory functions, on a general
  function-set mechanism in PropertySelectors.
  - [x] PropertySelectors: `SelectorRegistry.Set<TKey>()` returning a `FunctionSet` (`Register`, `RegisterAssembly`;
    the key interface marks types, and the main scan skips them); `filter.Parse<T>(text, names, sets)` in both forms;
    `filter.CompleteWith<T>(prefix, sets)`, each `FunctionMatch` with its `Set` (`null` for the main registry); the
    name clash rules (088.1–5). **Done 2026-12-04, released in PropertySelectors `0.8.0-preview`** (088 implementation note): also
    `CompleteWith(Type, …)`; a marked type registered before its set exists moves to the set; null handling kept on
    the parsed selector. Additive; package validation passes against `0.7.0-preview`. Docs: "Function sets" in
    `property-selectors.md`. Release as a PropertySelectors minor before QueryShaper depends on it.
  - [x] QueryShaper: the in-memory set (`IInMemoryFunctionSelector`) and `AddInMemoryFunction(…)`, wrapping `Bind` in
    a marker with `HandlesNull = true`; the visitor split into hidden database values and an in-memory part; division
    by zero gives `null` (088.6–7). **Done 2026-12-04, released in QueryShaper `0.9.0-preview`** (088 QueryShaper note): also
    `AddInMemoryFunctions(assembly)`; each function keeps its own `HandlesNull`.
  - [x] QueryShaper: `Previous(n)` / `Next(n)` (across rows, closed to app developers); report table columns only (not
    DTO maps for now); read `p` rows before and `q` after the page; require an order. Reach capped by
    `QueryShaperOptions.MaxNeighborOffset` (12).
  - [x] `IQueryShaper.CompleteWithInMemory`: plain and in-memory suggestions (088.10).
  - [x] Only the report readers compute them; reading the raw rows throws `NotSupportedException` when present.
    Readers go through `TableQuery.ForPage(page)`.
  - [x] Settle the open points in 084 (2026-12-04, 088.11): grouped tables default to the group keys' order;
    `Previous` on a cursor-paged table is a 400 for now; a DTO map member using an in-memory function fails at
    registration.
  - [x] Build 088.11: the keys as default order for grouped tables with in-memory functions; the cursor 400; the
    registration check in the mapper. The cursor 400 waits for cursor-paged tables, which don't exist yet.
  - [x] Release: PropertySelectors minor first, then move QueryShaper's pin and release it. PropertySelectors
    `0.8.0-preview` and QueryShaper `0.9.0-preview` (2026-12-05).
  - [ ] Later: DTO map members (hidden values projected next to the item, as `CursorRow<T>`; writable members).
- **Order base search results by relevance** (decided 2026-12-04, decision 085). Best match first: per lookup, a
  server-set weight times the match quality (exact, starts with, a word starts with, contains), as portable `CASE`
  expressions. Explicit only (`"field": "Relevance()"`, name open).
  - [ ] Weights in the search configuration; the score built with the filter's case and accent folding, from the
    visible lookups only.
  - [ ] The reserved order field; a 400 without a search text, or for an expression search with no score.
  - [ ] Cursor fingerprint includes the search text when ordering by relevance.
  - [ ] Provider probe: the summed `CASE` in `ORDER BY` with paging and cursor, on SQLite, SQL Server and PostgreSQL.
  - [ ] Expression search with a score expression (any number type), the extension point for provider full-text.
  - [ ] Full-text recipes in the docs: PostgreSQL (tested on `postgres:17`); SQL Server after a probe of ranking
    through a mapped function, on an image with `mssql-server-fts`; SQLite stated as not supported.
- **Word-by-word base search** (split from 085, 2026-12-04). `red pen` finding "Pen, red", and ranking by how many
  words match. To settle: every word or any word, quoted phrases, how it interacts with relevance weights.
- **Row sets and blends of data sources: decided 2026-12-06 (decision 093).** Data the database doesn't hold (a
  sheet the user uploads), and data from other contexts or databases, joined with database reports. Each data source
  is computed to its final rows, then joined in memory (as Looker Studio's blends), with a table request on top.
  Takes up the entry below.
  - [x] Confirm 093's write-up proposals (cursor 400 on a blend, the top layer's default order, `search` a 400 on
    the top layer) and the working names. **Done 2026-12-06** (093.11): all accepted, names kept.
  - [x] QueryShaper: the Parse family (`ParseInt`, `ParseLong`, `ParseDecimal`, `ParseDouble`, `ParseDate`) and
    `Format` as in-memory functions. **Built 2026-12-06**, released in QueryShaper `0.11.0-preview`. A cast failing in an in-memory read as a 400 at
    the column moved to the casts item (no casts exist yet).
  - [x] QueryShaper: row sets (093.2–4): `AddRowSets`, `RowSet`, `TextRow`, `rowSet` in `TableDataSource`, the
    in-memory set on everywhere for row sets, `CompleteAsync` / `DescribeSourceAsync`, the two options. **Built
    2026-12-06**, released in `0.11.0-preview`, with `QueryTableAsync` and `CompleteWithInMemoryAsync` (names to confirm); the EF
    add-on's `TableAsync(request)` calls `QueryTableAsync`.
  - [x] QueryShaper: blends (093.5–10, 12): `blend` in `TableDataSource`, the side type, the hash join (`inner`, `left`,
    `right`, `full`), sides into `UnionRow` joined as `JoinRow`, alias rewriting, the three options. Docs: one side
    is one query; the composite context for several databases. **Built 2026-12-06**, released in `0.11.0-preview`; a side's `groupBy`
    names its key columns (093.12); the side type is `BlendSide`; `JoinKind` gains `Right` and `Full`.
  - [x] PropertySelectors: the casts (`ToInt`, `ToLong`, `ToDecimal`, `ToDouble`, `ToText`), after a provider probe
    of text to number on SQLite, SQL Server and PostgreSQL; a minor of its own. Then in QueryShaper: a cast that fails
    during an in-memory read (a row set's "n/a"|ToDecimal()) is a 400 at the column (093.7).
    - **Probe run 2026-12-06** (`CastProbeProviderTests`, report only; EF Core 9, SQLite, SQL Server 2022, PostgreSQL 17).
      Text to number: `int.Parse` and the other `Parse` methods translate nowhere; `Convert.ToInt32/ToInt64/ToDecimal/ToDouble(string)`
      translate on SQL Server (`CONVERT`) and PostgreSQL (`::int`), **not on SQLite**. Bad text is a database error mid-read
      on both, but they disagree at the edges: SQL Server reads `""` as 0 (int, float), PostgreSQL reads `"0x1F"` as 31, and
      SQL Server's `ToDecimal` is `decimal(18, 2)`. Number to integer: PostgreSQL rounds (`2.7` gives 3, `2.5` gives 2 on
      a double, 3 on a decimal), SQL Server, SQLite and .NET truncate; overflow is a database error, an `OverflowException`
      on SQLite, and silent in .NET (`(int)9000000000L` wraps, a double saturates). Number to decimal: SQL Server casts to
      `decimal(18, 2)` (`0.123456789` gives `0.12`), SQLite to TEXT. Number to text: integers, `bool` ("True") and decimal
      columns agree; a double doesn't: SQL Server keeps 6 significant digits (`1234567.891` gives `"1.23457e+006"`).
      `Convert.ToX(number)` doesn't translate on SQLite; the C# casts do everywhere.
    - **Built 2026-12-06** (093.13), released in PropertySelectors `0.10.0-preview`: no text to number; `ToInt`/`ToLong` truncate everywhere and are checked;
      `ToDecimal` from integers; `ToText` from integers, decimal and bool. `CastProviderTests` pins them on the three
      providers; in QueryShaper an in-memory overflow is a 400 where the cast is written.
  - [x] Release: QueryShaper minor after the PropertySelectors minor, with the casts: PropertySelectors
    `0.10.0-preview` and QueryShaper `0.11.0-preview` (2026-12-06).
- **Joins and unions with in-memory collections** (discussed 2026-12-02, after "Joins and unions between database
  sources" above; taken up by decision 093's blends and row sets). Use case: join database rows with a spreadsheet read into an `IEnumerable`. On EF 9 (what
  the repo targets), a local list of primitives translates since EF 8 (`skus.Contains(o.Sku)`, sent as one JSON
  parameter: `OPENJSON`, `json_each`, a PostgreSQL array), but a list of objects or tuples doesn't, so a join with
  `List<SheetRow>` or a `Concat` with a local collection fails. Recheck on each EF version we move to. Options:
  - **Two-step join (works in the core today):** filter the database by the sheet's keys (`Contains`), load the
    matches, join with the sheet in memory, and run the rest of the request in memory through `.AsQueryable()`: the
    same request and selectors run on LINQ to Objects. Loading is bounded by the sheet. Costs: filters and orders on
    sheet columns run after loading, no database paging, and strings and nulls compare differently in memory than in
    SQL. Document it as a pattern, possibly with a small helper.
  - **A temporary table:** bulk-insert the sheet and join in SQL. Everything stays in the database, but it's
    provider-specific, needs write permissions and a transaction, and can't live in the core (006). If built, it goes
    in the EF add-on or its own package.
  - **EF support:** use it when EF translates lists of objects.
- **Configurable And/Or evaluation order** (deferred 2026-11-27, decision 007). The proposal is `FilterEvaluationOrder { LeftToRight, AndBeforeOr }`, with `LeftToRight` (today's behaviour) as the default. To settle first:
  - Where the default lives: `QueryShaperOptions`, as decision 041.8 says, not `IQueryShaper`.
  - An optional parameter on the public extension methods.
  - Whether a request may state its own order, since a server-wide switch makes the same JSON mean different things on different servers.

  Run `FilterNodeLogicTests` under both modes; only the ordering tests should differ.
- **Base search over every string property, as an explicit opt-in** (discussed 2026-11-23). Proposed: `ConfigureSearch<T>()` with no lookups searches every public string property of `T`, and `ConfigureSearch<T>(except: u => u.PasswordHash)` leaves named ones out. The property list is built and checked once at registration, and a type with no string properties throws then, at startup, not on the first search. An unconfigured type still throws (010.8).
  - Rejected for now: making "all string properties" the implicit default for unconfigured types. Search values come from untrusted clients, so every string field, including hashes, tokens and internal notes, would become searchable and could be guessed one character at a time from whether rows come back. Search results would also change whenever a string property is added. The core can't see EF metadata (006), so `[NotMapped]` properties, computed getters and converted columns would only fail on the first search. And an OR of `LIKE '%x%'` across every column is a costly default. If an implicit default is ever wanted, make it a global setting that is off unless an app turns it on.
  - Do it after the Phase 4 guard rails (property allow-list) and D4 settle the configuration approach. The `except:` list should use the same mechanism as the allow-list.
- **Possible enhancement: date-aware base search** (decision 040). When the search text reads as a date or a part of one (`2026`, `2026-11`, `2026-11-26`), date lookups match the range it covers (`Created >= 2026-11-01 && Created < 2026-12-01`); otherwise they're skipped. An explicit opt-in per lookup, since 040 makes base search lookups strings only. To settle first: accepted formats and culture, time zones for `DateTimeOffset`, which date types take part, and a provider check that the ranges translate.
- **Synthetic functions** (deferred 2026-11-25, decision 020). The goal is a function defined by composing existing selectors and registered under its own `$FN_` token, so callers can reuse a selector chain by name. The empty `SyntheticFunction` stub (an internal record deriving from `PropertySelector`, in `src/Steverzag.PropertySelectors/SyntheticFuncions/`, first added 2026-03-22 with the arithmetic selectors) was deleted while it had no design. Recover it from git history if useful (it is present in `f98d935`). To settle before building it:
  - Who defines one and where: in code at startup, through `SelectorRegistry` (decision 016/019 style signature tables), or from configuration.
  - Parameters: whether a synthetic function takes arguments that are substituted into its body, and how they are typed (decision 018).
  - Interaction with the Phase 4 grammar freeze (D7), function metadata for UIs, and the security guard rails, since a definition expands into arbitrary selectors.
- **Experiment: aliases for chain values** (decision 031.3). Arguments resolve against the root (031.1), so an argument can't refer to a value inside the chain, such as the current phone in `Phones|$FN_ELM_FIRST|…`. Idea: name a step and start an argument from it, e.g. `Phones|$FN_ELM_FIRST:a|Id|$FN_MATH_MIN(:a|Id - 1)`, with `:` reserved for it before the freeze. To settle in the experiment: syntax, scope of a name, name rules, the ordering element scope, declared types in the generic form, `ToString()`, the selector limits (030.1), and whether EF translates the repeated subexpression well.
- Benchmarks published in the docs, and an optional docs site.
- **Query optimization** (discussed 2026-12-02). Idea: an EF add-on option (working name `OptimizedFor(dbContext)`)
  that finds optimization opportunities in a shaped query, the way a hand-written report resolves a lookup first
  (the lifecycles, then leads by lifecycle id) instead of joining.
  - **Measure first.** Benchmark QueryShaper against hand-written EF on the same queries (`lab/Benchmarks`), timing
    separately: building the expression (request checks, selector parsing; the wrapper's own cost), EF's query
    compilation (first run vs cached) and the SQL. Expected: the wrapper adds microseconds and the SQL milliseconds,
    so the optimizations worth building change the SQL. Overlaps "Published benchmarks" in section 6.
  - **Already fine:** filter values are parameters (`ParameterHolder.Parameter` in `FilteringExtensions`), so
    requests that differ only by value share EF's compiled query and the database plan.
  - **Watch: selector literals are constants** (`Expression.Constant`, `ValueSelectors/Implementations.cs`). Harmless
    for today's literals (`Round(2)`), but with condition selectors and `If` / `Switch` (see "Before 1.0") a client
    sending `Price > 137`, `Price > 138`, … makes a new compiled query and a new SQL statement per value, filling EF's
    query cache and the database's plan cache. Parameterize client literals there, at least through QueryShaper.
  - **Resolving a lookup in advance.** A condition on a navigation that always applies (every link above it in the
    filter tree is an AND, under decision 007's order), such as `Product.Owner.Email == "owner@email.com"`, is
    resolved by its own query (`SELECT Id FROM Owners WHERE Email = @p`), and the main query filters by the foreign
    key (`OwnerId IN (42)`) without the join.
    - When it wins: the lookup can be cached across requests (a small reference table, likely the real gain in the
      lifecycles pattern); many joins (fewer give the planner better plans); no match (skip the main query: empty
      result, count 0); a bad plan (parameter sniffing). When it doesn't: with an index on `Owners.Email` the
      database already runs the join this way, and two queries add a round trip and don't see the same snapshot.
    - Correctness: needs EF's model to map the navigation to its foreign key, so it lives in the EF add-on (006).
      Equality and in-list on an always-applied branch only (not OR, `IsEmpty` or to-many navigations, which EF
      already turns into `EXISTS`). Several matches (a non-unique email) become `Contains`. A value reused in the
      result comes from the lookup row, never from the filter (a case-insensitive collation matches `"OWNER@x"` to
      `"owner@x"`); rewriting the mapper's projection is the most fragile part. A cached lookup can be stale, so it's
      opt-in per lookup.
  - **In steps:** (1) explicit lookups declared by the app, e.g. `ResolveLookup<Product>(p => p.Owner, cache:
    TimeSpan.FromMinutes(10))`: "turn conditions on `Owner.*` into `OwnerId` before querying", predictable and the
    app decides when it pays; (2) diagnostics: a log or analysis mode that points at always-applied conditions that
    join ("consider a lookup"); (3) automatic rewrites (`OptimizedFor`) only if the benchmarks show they consistently
    win. A library that second-guesses the database's planner wins some cases, loses others, and the user can't see
    why.
  - **One-to-one relations as a left join** (added 2026-12-05, from decision 090's probe). A one-to-one relation
    (`AddRelationOne`) is built as one correlated subquery per member: `Contact.Email` and `Contact.Source` in one
    row are two `TOP(1)` / `LIMIT 1` lookups on the target's key, and EF doesn't merge them. Cheap on a page (50 rows,
    100 key lookups); costly when it runs for every row before the page: grouping by a one-to-one value ("visits by
    `Contact.Source`" over 1M visits), filtering or ordering on one, and several members of one relation. SQL Server's
    optimizer may decorrelate the subqueries; PostgreSQL and SQLite run them per row. Not checked: the probe had nine
    rows and read no plans.
    - The option: one left join per one-to-one relation, however many members a request uses. The relation API
      doesn't change (090 keeps its design); only how QueryShaper builds a one-to-one relation does.
    - Correctness: the target key must be unique, or a join multiplies rows where `TOP(1)` didn't. Core can't know
      that; the EF add-on can, from the model (primary key or unique index), so it lives there (006), with subqueries
      as the fallback.
    - Measure first: a volume probe (around 100k visits, 20k contacts) comparing subqueries with a left join for a
      group by a one-to-one value, a filter on one, and two members, reading the plans on SQL Server and PostgreSQL.
      Build it only if the join clearly wins.
  - **Other SQL-level options, cheaper and more certain:** paging's `COUNT` (skip it, or count only on the first page;
    on large tables it costs about as much as the page), and `AsSplitQuery` for maps with collections (EF add-on).
- **Split into one repository per product for production** (decision 039): PropertySelectors in one, QueryShaper and its EF add-on in the other, each keeping its own history; QueryShaper moves to a package reference; `decisions.md` and the product docs split along the same line. Decide where `lab/` lives at that point.

## 5. Open decisions (owner: you)

| # | Decision | Recommendation |
|---|---|---|
| D1 | Product/package names and namespace root | ✅ **Decided (005):** `Steverzag.PropertySelectors`, `Steverzag.QueryShaper`, `Steverzag.QueryShaper.EntityFrameworkCore`. |
| D2 | Target framework(s) | ✅ **Decided (037):** the preview ships on `net9.0`, as today. From 1.0, a hybrid: the EF add-on's major follows EF Core's major and targets what it targets; PropertySelectors and QueryShaper core keep independent SemVer and multi-target every supported .NET; only the newest major gets fixes. |
| D3 | EF Core coupling | ✅ **Decided (006):** the core uses only `IQueryable`. EF Core-specific code lives in `Steverzag.QueryShaper.EntityFrameworkCore`. |
| D4 | `QueryShaperServices` static ambient registry | ✅ **Decided (038):** remove it for the preview; `ApplySelect`'s `IMapper` and `ApplyBaseFilter`'s `IBaseSearchConfiguration` become required (callers inject them). Direction: one injected `IQueryShaper` entry point, designed with the configuration redesign and `QueryRequest`. An opt-in static default can be added later if asked for. |
| D5 | Should `$VAL_*` specifiers start with `$SPEC_`? | ✅ **Settled by 017:** neither. `$VAL_*:` is removed in favour of plain literals, and `SpecifierStart` goes with it. |
| D6 | Monorepo vs. two repositories | ✅ **Decided (039):** one repository for the preview; one repository per product for production (1.0). |
| D7 | When a function takes its subject from the pipe (dependent) or from an argument (static) | ✅ **Decided and implemented (016, 2026-11-24).** Every function with a subject accepts the piped form, with the 015 rule (the piped value is the first argument): `Price\|$FN_MATH_ROUND(2)` ≡ `$FN_MATH_ROUND(Price, 2)`. The static form stays where it exists and isn't added to dependent functions; that direction waits on typed arguments. Doesn't depend on typed function arguments. Decide before the grammar freeze. |
| D8 | QueryShaper: `Contains` on a `DateTime` through `ToString()` (pinned 2026-11-25 for later discussion) | ✅ **Decided (040):** base search lookups must be `string`; any other type is rejected where the lookups are given, and the `ToString()` fallback goes. (Only the base search did this; the filter conditions take the text path for `string` properties only.) A date-aware search is a possible Phase 6 enhancement. |

Recorded decisions live in [decisions.md](decisions.md).
