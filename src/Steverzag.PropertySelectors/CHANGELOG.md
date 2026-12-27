# Changelog: Steverzag.PropertySelectors

The format follows [Keep a Changelog](https://keepachangelog.com/en/1.1.0/), and versions follow
[SemVer](https://semver.org/) as set by decision 032. From `1.0.0`, a release that breaks anything bumps the major, an
additive one bumps the minor and a fix-only one bumps the patch. Before 1.0, a break bumped the minor.

Each release lists **Grammar** changes (what selector text means, the contract in 032.2) separately from **API**
changes (C# types and members). Every break is listed under **Breaking**, whatever the version. Releases are tagged
`propertyselectors-v<version>`.

## [Unreleased]

## [1.3.0] - 2026-12-27

Selector text written from a C# lambda, more conversions for dates, and duration literals: grammar 1.3. Everything is additive: a selector that
parsed in `1.2.0` means the same, and package validation passes against `1.2.0`.

### Added
- Grammar: `ToTimeOnly()`, the time of day of a `DateTime` or a `DateTimeOffset`, and `ToDateOnly()` also on a `DateTimeOffset` (decision 185).
  A `DateTimeOffset` gives the date or the time at its own offset; for UTC, write `CreatedAt.UtcDateTime|ToDateOnly()`.
- Grammar: `TimeSpan("01:30:00")`, a duration literal: `Duration > TimeSpan("01:30:00")`. `SelectorLiteral.Format` writes one.
  Unlike the date literals, it's sent as a query parameter.
- Grammar: `Format` on a `TimeSpan`: `Duration|Format("hh\:mm")`.
- Grammar: `ToText()` on an enum, its name, and on a `Guid`: `Lines|Select(Status|ToText())|Join(", ")`. An enum stored in a
  column is translated in filters too. SQL Server and SQLite write a `Guid` in uppercase, databases write combined `[Flags]` values as a number,
  and PostgreSQL writes `DayOfWeek` as one.
- API: `SelectorText.Of<T>(lambda)` writes a C# lambda as selector text: `SelectorText.Of<Order>(o => o.Lines.Sum(l => l.Quantity))` is
  `Lines|Sum(Quantity)`. A variable is written as its value, and a part with no selector form throws, naming it (decision 187).

### New function names

`TimeSpan` and `ToTimeOnly`. A function of your own with one of these names keeps shadowing the built-in for the types it accepts.

## [1.2.0] - 2026-12-26

Text formats, lists in `In` and `Join`, a result type checked when parsing, and a fix for .NET 11: grammar 1.2. **On .NET 11, upgrade:**
before this version a filter such as `Price == 1.1` could miss rows. The API is additive, and package validation passes against `1.1.0`.
Two fixes change some results and three change errors: see **Fixed**.

### Added
- Grammar: `Format` (decision 180), a number, a date or a time as text in a .NET format: `Created|Format("yyyy-MM")`,
  `Price|Format("N2")`. Always in the invariant culture. It's for showing values: EF Core can't translate it in a filter. `ToText()` and
  `Join` on a type that needs a format now show it in their errors.
- Grammar: `Join` piped on a collection of strings (decision 178): `Tags|Join(", ")`, `Lines|OrderBy(Name)|Select(Name)|Join(", ")`. It
  was an error before. `Join(", ", Name, City)` is unchanged.
- `FunctionSignature.Piped`: what a piped value means for an overload that differs from its function. In `FunctionCatalog`, `Join` is now
  `PipedForm.Target`, with its overload for separate strings `PipedForm.Rejected`, and has no `PipedHint`.
- Grammar: a collection as an argument of `In` stands for its elements (decision 174): `Status|In(:allowed)` with a list the
  caller supplies as a name, `City|In(Cities)`, `Status|In("Open", :others)`. It was an error before. A list from `AddValue` is
  sent as query parameters, and one from a query becomes a subquery.
- `SelectorPolicy.Parse<T, TResult>` and `TryParse<T, TResult>`, with the same overloads as `Parse<T>` and `TryParse<T>`, and
  `SelectorNames.Parse<T, TResult>` (decision 175): they refuse a selector that gives another type, with the new code
  `SelectorErrorCode.ResultType`, so a filter that isn't a condition is an error when it's parsed.
- `SelectorExpressions.GetMemberReads<T>` and `SelectorMemberRead` (decision 176): the members a selector's text reads, each with its
  path from the root, for an audit or to load what a selector run in memory needs.

### New function names

`Format`. A function of your own with this name keeps shadowing the built-in for the types it accepts.

### Fixed
- Grammar: a `decimal` compared with a `double` or `float` that isn't a literal or a named value (`Price < Score`, also in `In` and
  `Switch`) is compared as `double`, not `decimal` (decision 179). In memory, a `double` that was `NaN`, infinite or too large threw an
  `OverflowException`; in SQL Server and PostgreSQL, EF Core rounded it to two decimals next to a `decimal(18,2)` column, so
  `Price < (Price|Sqrt()) * 5` could miss rows. The `double` is no longer rounded first, so a `decimal` property
  holding 0.3 isn't equal to a computed 0.1 + 0.2 (0.30000000000000004), nor one holding 0.1 to a `float` 0.1. To ignore that
  difference, round the computed side: `Price == (A + B)|Round(2)`.
- On .NET 11, a number written without `m` next to a `decimal` wasn't the number written (decision 184): .NET 11 keeps a `double`'s binary
  value when it converts it, so `Price == 1.1` was false for a price of 1.1, and `Price * 1.1` gave 11.000000000000000888. The same went
  for a `double` or `float` given with `AddValue`. Both now take the digits as they read, on every version. On .NET 10, only numbers with
  more than about 15 digits (7 for a `float`) change: they were rounded.
- In the non-generic form, an error found when the expression is built points into the whole selector, as in the generic form. A wrong type
  in a function or an operator gave a `Position` and a `Selector` for its own part: `Items|Where(Name)` was position 0 in `Where(Name)`, and
  is now position 6 in `Items|Where(Name)`. `Token` is the text as written. The
  few errors the generic form finds only when it builds do the same.
- `Coalesce($root)` is a `SelectorParseException` when it's built, not an internal exception type.
- When a policy hides a built-in, and a function set that isn't on has a function of the same name, the error is the set's, with its `Hint`:
  "'Format' can't be used here." and the reason, not "'Format' isn't available for an int value."
  If your function of that name is available but refuses the value, the error is that function's and says why.

## [1.1.0] - 2026-12-22

Filters on collections and `$` for the element (decision PS-160): grammar 1.1. Additive, so it ships as `1.1.0`; package
validation passes against `1.0.0`.

### Added
- Grammar: `Where`, `Any` and `All`, piped on a collection, with a `bool` condition read on each element:
  `Lines|Where(Returned)|Sum(Quantity)`, `Tags|Any(Name == "x")`, `Lines|All(Quantity > 0)`. `Any()` with no condition is
  "not empty". EF Core translates `Any` and `All` to `EXISTS` / `NOT EXISTS`. A `bool?` condition is rejected with the
  hint conditions already give (`Checked == true`).
- Grammar: `Count(cond)` and `LongCount(cond)`, a count of the elements for which a condition is true:
  `Lines|Count(Returned)`.
- Grammar: `$`, the element, inside the argument of a function that reads each element (the new functions, `Sum`,
  `Average`, `Min` and `Max` with an argument, and the orderings): `Tags|Any($ == "x")` on a collection of values,
  `Lines|Sum($.Quantity * $.UnitPrice)`. A bare name there is already the element's, so `$.` is optional except for
  values. Elsewhere `$` is an error that says where it works; any other use of `$`, except `$root`, stays reserved.
- Grammar: `Take(n)`, `Skip(n)` and `Distinct()`, piped on a collection (decision 163):
  `Reviews|OrderByDescending(CreatedAt)|Take(3)|Average(Stars)`. The count is any `int`, also a
  member of the row (`Take(Size)`) or a name; a negative number written in the selector is a `SelectorParseException`. `Distinct()` keeps `null` as a value, as C# does.
- Grammar: `DistinctBy(key)`, the first element for each value of a key read on the element (decision 164):
  `Reviews|OrderByDescending(CreatedAt)|DistinctBy(Country)`. EF Core 10 doesn't translate it: hide it with
  `SelectorPolicy.ExceptFunctions` or rewrite it with `RewriteBuiltIn` for a database.
- Grammar: `$root`, the object the whole selector starts from (decision 165), so an argument read on each element can use
  the row: `Lines|Any(Quantity > $root.Total)`. `SelectorDefaults.RootReference`, and
  `SelectorContinuations.RootReferenceType` for a UI.
- Grammar: a `Guid` compares with a string literal (decision 166): `Id == "3f2504e0-4f89-11d3-9a0c-0305e82c3301"`, with
  `==`, `!=` and as a match of `Switch`. The literal can have any format `Guid.Parse` takes and is built as a `Guid` query
  parameter; text that isn't a `Guid` is a `SelectorParseException`.
- Grammar: `In`, whether a value equals one of a list (decision 167): `Status|In("Open", "Pending")`. Each value is compared by
  `==`'s rules, so it can be a literal, a property or a computed value; literals are sent as one list parameter. The result
  is always `bool`. `SelectorDefaults.In`.
- Grammar: `Select(value)`, a collection of the values computed from each element (decision 169):
  `Lines|Select(Quantity * UnitPrice)|Distinct()|Count()`. A collection as the value nests, as in C#. `SelectorDefaults.ProjectSelect`
  and `FunctionCategory.Projection`.
- Grammar: `ToInt()` and `ToLong()` take an enum and give its number (decision 171): `Priority|ToInt() * 10`.
- Grammar: `Abs()`, a number without its sign (decision 172): `Balance|Abs()`, `Abs(Price - Cost) > 5`. It keeps the value's type, as
  C#'s `Math.Abs`. `SelectorDefaults.MathAbs`.
- Grammar: the remainder operator `%` (decision 173): `Number % 2 == 0`. It binds as `*` and `/`, takes the sign of its left side as
  in C#, and gives `null` for a zero divisor, as `/` does. `OperatorCatalog` and completion offer it. A policy that hides
  `"/"` doesn't hide `"%"`.
- `SelectorDefaults.FilterWhere`, `FilterAny`, `FilterAll`, `FilterTake`, `FilterSkip`, `FilterDistinct`,
  `FilterDistinctBy` and `ElementReference`; `FunctionCategory.Filtering`.
- `SelectorContinuations.ElementReferenceType`: where `$` can be written, the element's type, so a UI can offer `$`.
  After `$.`, `Members` are the element's.

### Changed
- `FunctionCatalog` reports `Count` and `LongCount` as reading their arguments on the element
  (`ArgumentScope.TargetElement`), since their new overload does. Without an argument nothing changes.
- The functions reference marks every function whose arguments are read on each element ("per element").

### Fixed
- A signed and an unsigned integer are compared in a type that holds both, as in C#. Before, `uint.MaxValue == -1` was true and
  `<` and `>` could be wrong too, because the negative number was converted to `uint`; the same for `short` with `ushort`, `sbyte`
  with `byte`, and the matches of `Switch`. A `ulong` and a
  signed value, which C# doesn't compare, are compared as `decimal` (decision 168).
- The non-generic form compared a value with a literal its type can't hold (`Huge == -1` on a `ulong`, `Price > 1e30` on a
  `decimal`), which the generic form refuses. Both now give the same error when the selector is built, and in arithmetic
  the non-generic form names the literal instead of suggesting a cast. A saved non-generic selector of this kind now fails.
- `Switch` refuses a match its subject's type can't hold (`Huge|Switch(-1, 1, 2)` on a `ulong`), in both forms, as `==` and `In`
  do. Such a match could never be true. A saved selector with one now fails.
- An enum is refused in arithmetic, in both forms, with a hint (decision 171). `Status + 1` used the enum's number, though an enum
  isn't a number anywhere else; `Status * Price` on a `decimal` failed when built with an `InvalidOperationException`; and an enum
  based on `long` was cut to an `int`. **A saved selector like `Status + 1` now fails:** write `Status|ToInt() + 1`.
- An enum name piped into `Switch` (`"Pending"|Switch(Status, 1, 2)`) passed the check and then failed when the expression was
  built. It now works as `Switch("Pending", Status, 1, 2)` does.

### API

- `SelectorExpressions.CreateLambda` (decision 160) builds the whole lambda from a selector. `CreateLambda<T, TResult>`
  gives an `Expression<Func<T, TResult>>` and checks that the selector produces `TResult` (or converts to it without
  changing the query). `CreateLambda<T>` gives a `LambdaExpression` typed by the selector, for a result type known only
  at run time.
- `SelectorPolicy.TryParse<T>` parses without throwing (decision 170): it gives the selector, or a `SelectorError` with the
  `Code`, `Detail`, `Selector`, `Position` and `Token`, safe to send to a client. One overload for each of `Parse`'s.
- `SelectorErrorCode`, the kind of error, on `SelectorError` and as `SelectorParseException.Code`.
- `PropertySelector` binds from selector text by itself (decision 161): System.Text.Json reads and writes it
  (`PropertySelectorJsonConverter`, named on the type), configuration and MVC binding use its `TypeConverter`, and
  minimal APIs bind route and query values through `IParsable<PropertySelector>`. An invalid selector is a
  `JsonException` (a 400 in ASP.NET) wrapping the `SelectorParseException`. `PropertySelector<T>` doesn't bind, because
  binding can't know which `SelectorPolicy` applies: convert with `policy.Parse<T>` or `ToGeneric<T>`. Guide:
  `docs/property-selectors/guides/json-and-binding.md`.

### New function names

`Where`, `Any`, `All`, `Take`, `Skip`, `Distinct`, `DistinctBy`, `Select`, `In` and `Abs`. A function of your own with one of these
names keeps shadowing the built-in for the types it accepts.

### Tooling

- The package includes an analyzer (decision 162) that checks selector text written as a string constant and
  converted to `PropertySelector<T>` or `PropertySelector`: PSEL001 (error) for a syntax error, PSEL002 (error) for a
  property the type doesn't have in the member paths before the first function, and for a function it doesn't know,
  PSEL003 (warning) when the name is close to a known one, a likely typo (`Summ`), or PSEL004 (suggestion) otherwise,
  a likely function registered at run time, so it doesn't break a build by default. Functions declared with `[SelectorToken]` in the project or a referenced library are known, and more
  can be listed in `.editorconfig` (`propertyselectors.functions = Discount, Margin`). `SelectorPolicy.Parse<T>` is
  checked for syntax only. Nothing changes at run time and the package gains no dependency. Guide:
  `docs/property-selectors/guides/analyzer.md`.

## [1.0.0] - 2026-12-18

The first stable release: grammar 1.0 (shipped since `0.12.0-preview`) and the API of `0.14.1-preview` now come under
SemVer. Targets `net10.0`. Package validation passes against `0.14.1-preview`, with the framework change suppressed
(`CompatibilitySuppressions.xml`).

Moving from a preview: [Upgrading to 1.0](https://github.com/steverzag/query-shaper/blob/main/docs/upgrading-to-1.0.md), one guide for every package.

### Breaking
- Targets `net10.0` (decision 159). `net9.0` went out of support on 2026-11-10; `0.14.1-preview` is the last release for it.
  Upgrade notes: an app on .NET 9 moves to .NET 10, as QueryShaper did in `0.14.0-preview`.

## [0.14.1-preview] - 2026-12-16

**Update to this version if clients send you selectors:** it fixes a crash any of them can cause. Targets `net9.0`. Fixes only
(a patch under decision 032); package validation passes against `0.14.0-preview`.

### Fixed
- **Security:** a short selector, within the default limits, could end the process with a stack overflow: about 12 nested
  function calls around an argument that isn't valid (`First(First(…Missing…))`). Seen from `0.5.0-preview` to
  `0.14.0-preview`. It's a `SelectorParseException` now, as any invalid selector.
- `Complete` offers nothing inside a function that takes no more arguments (`Reviews|Count(`).

## [0.14.0-preview] - 2026-12-16

A preview before 1.0 with functions of your own carried by a policy (decision 148), completion that knows names, and
`Round`'s digits in C#'s range (decision 146). Targets `net9.0`. A minor release under decision 032 (it breaks:
`Round`'s digits); package validation passes against `0.13.0-preview` with no suppressions.

Moving from an earlier preview: [Upgrading to 1.0](https://github.com/steverzag/query-shaper/blob/main/docs/upgrading-to-1.0.md), one guide for every package,
with the old and new names side by side.

### Added
- `SelectorFunction` (decision 148): a function of your own, one lambda per overload
  (`SelectorFunction.Define("Twice", (decimal value) => value * 2)`). A policy carries it with
  `SelectorPolicy.WithFunctions`, so only selectors parsed under that policy know it; `SelectorRegistry` still registers a
  function for the whole process. `SelectorPolicy.OverrideFunction` runs another lambda for one overload, in calls that read
  a row.
- `SelectorPolicy.Complete` takes `SelectorNames`: text can use `:name`, and `SelectorContinuations.Names` lists the names,
  with their types, where a selector starts.

### Changed
- `Complete` on a root that is a collection lists the functions on it at the start (`Count()`, `Sum(`), not only after a
  `|`.
- `ToDateOnly()` on a `DateTimeOffset` is still an error, which now says what to write: `CreatedAt.Date|ToDateOnly()`.

### Breaking
- Grammar: `Round`'s digits, written as a number, must be in C#'s range: 0 to 28 for a `decimal`, 0 to 15 for any other
  number (decision 146). Out of range is a `SelectorParseException`. Before, it threw when the selector ran in .NET, and a
  database could accept it: `Price|Round(-1)` rounded to tens in SQL. Write `(Price / 10)|Round() * 10`.

## [0.13.0-preview] - 2026-12-11

A preview before 1.0 with the C# semantics review (decisions 138–143): the built-ins mean what C# means, with
documented safety and correctness rules. Targets `net9.0`. A minor release under decision 032 (it breaks: `Round`);
package validation passes against `0.12.0-preview` with no suppressions (the change is behavior, not API).

Moving from an earlier preview: [Upgrading to 1.0](https://github.com/steverzag/query-shaper/blob/main/docs/upgrading-to-1.0.md), one guide for every package,
with the old and new names side by side.

### Breaking
- `Round` is C#'s `Math.Round` again, half to even (decision 138, reversing 101): `Round(2.5)` is `2` and
  `Round(-2.5)` is `-2` in memory, as before `0.12.0-preview`. A database's `ROUND` still rounds half away from zero in
  SQL. For away from zero everywhere, define a function of your own (`SelectorFunction`, decision 148).

### Changed
- `ToInt()` and `ToLong()` build a plain checked cast, with no `Math.Truncate` first (decision 140): the same result in
  memory, where the cast truncates. PostgreSQL's truncation moved to its preset.

## [0.12.0-preview] - 2026-12-11

The last preview before 1.0, with every change planned for it (the prerelease sprint). Targets `net9.0`. Grammar 1.0: grammar 0.8
plus the **Grammar** items below. A minor release under decision 032 (it breaks); package validation passes against
`0.11.0-preview`, with the removals listed in `CompatibilitySuppressions.xml`.

Moving from an earlier preview: [Upgrading to 1.0](https://github.com/steverzag/query-shaper/blob/main/docs/upgrading-to-1.0.md), one guide for every package,
with the old and new names side by side.

### Breaking

- `MemberFilter` is renamed `SelectorPolicy` (decision 109.1), and its `Apply` / `ApplyFromAssembly` are
  `WithRules` / `WithRulesFromAssembly` (109.9). The explorer is renamed (109.11): `PropertiesExplorer<T>` →
  `MemberExplorer<T>`, `ExplorePropertiesTree(maxDepth, filter)` → `Explore(maxDepth, policy)`,
  `SelectorsMetaDataTree` → `MemberTree`, its `Selectors` → `Members`. Upgrade notes: `docs/upgrading-to-1.0.md`.
- The obsolete members are removed (decision 095). Upgrade notes:

  | Removed | Use |
  |---|---|
  | `MemberFilter.Next<T>(prefix)`, `Next(Type, prefix)` | `Complete<T>(prefix)`, `Complete(Type, prefix)` (`[0.7.0-preview]`) |
  | `FunctionDescriptor.Token` | `Name` (`[0.5.0-preview]`) |

- Text in the grammar 0.3 form (`$FN_ELM_FIRST`) no longer gets a migration hint ("'$FN_ELM_FIRST' is the old syntax.
  Write 'First()'."): it's the generic "'$' is reserved; write it inside a quoted string to use it as text.", with
  `Token` `$` at the same position. Upgrade notes: rewrite such a selector by name, as the `[0.4.0-preview]` notes show.
- An app's function under a built-in's name shadows the built-in for the piped types it accepts, and the built-in keeps
  the rest (decisions 096.6, 125). `FunctionOptions.Replace` and `SelectorTokenAttribute.Replace` are removed: no flag
  is needed, and registering a built-in's name is no longer an error, nor is a name that differs from a built-in only
  by case. A function in a `FunctionSet` may take a built-in's name too, where the set is turned on. An app that used
  `Replace` to take a whole name keeps it for every type its overloads accept. In the non-generic form, where the piped
  type isn't known when parsed, the app's function is used.
- `FunctionCatalog.All` lists a shadowed built-in beside the app's function of the same name (`IsBuiltIn` tells them
  apart), and `Find(name)` returns the app's when there is one.
- Grammar: `Round` rounds a half away from zero (decision 101): `Round(2.5)` is `3` and `Round(-2.5)` is `-3`, where
  it was `2` and `-2` (banker's rounding, .NET's default). With digits too: `Round(1.25, 1)` is `1.3`.
- Grammar: numbers combine by C#'s promotion (decision 103), in arithmetic, `Coalesce`, `If`, `Switch`, `Greatest`
  and `Least`. A `decimal` with a `double` or `float` is a parse error with a cast hint (`Price|ToDouble() * Ratio`),
  where it gave `decimal`; a `ulong` with a signed type is one too (`Huge|ToLong()`), and so is `-` on a `ulong`.
  `byte` and `short` operands give `int` (`Tiny + Tiny` failed when built), and `uint` with a signed type gives `long`
  whichever comes first. A numeric literal takes the other values' type: `Price * 1.1` is `decimal`, `Unsigned + 1` is
  `uint`; one that doesn't fit (`Price * 1e30`) is an error at the literal. Values of one type keep it in `Coalesce`,
  `If`, `Switch`, `Greatest` and `Least`. Comparisons are unchanged.
- Grammar: a division by zero gives `null` (decision 120), in memory and in SQL, where it threw
  `DivideByZeroException` (or the database's error). A division's type is nullable (`Price / Quantity` is `decimal?`)
  unless it divides by a literal other than zero (`Quantity / 2` stays `int`). Integer division is unchanged.
- `SelectorPolicy.Portable` is removed (decision 098.4). What a database can run is its preset's: reference the EF
  Core provider package and set `QueryShaperOptions.QueryPreset`. Outside QueryShaper, start from `SelectorPolicy.All`.

### API

- `SelectorPolicy.InlineValuesOf(params Type[])`, `InlinedTypes` and the static `InlinableTypes` (decision 132): the
  client values of the named types are constants in the built expression, not parameters. Only `decimal` can be named.
- `SelectorPolicy.RewriteBuiltIn(name, appliesTo, rewrite)` (decision 097): a provider's version of a built-in. When a
  selector uses the built-in named `name` on a piped type `appliesTo` accepts, the expression the built-in built goes
  through `rewrite`, which must return the same type. It never applies to an app's function that shadows the
  built-in. Several rewrites of a name run in the order they were added.
- `SelectorPolicy.MayBeNull((type, property) => …)` (decision 102): members the predicate matches count as possibly
  `null` whatever their type and annotation say, so null propagates through them (`Shipment.ShippedAt` reads as
  `DateTime?`). For code without nullable annotations. It hides nothing; `And` keeps the hints of both.
- `SelectorPolicy.And(other)`: both policies at once. Members and functions pass only where both allow them; the
  rewrites of both apply, this policy's first.

- Function rules on `SelectorPolicy` (decisions 096, 109.2): `ExceptFunctions(f => …)` / `OnlyFunctions(f => …)` over
  a `FunctionContext(Name, PipedType, IsBuiltIn)`, and `Allows(FunctionContext)`. Operators go through the same rules,
  named by their symbol with the left operand's type. A hidden function or operator is a `SelectorParseException`
  ("'AddDays' isn't available for a DateTimeOffset value."), and `Complete`, the catalogs and descriptions leave it
  out.
- `FunctionCatalog.After(type, policy)` and `OperatorCatalog.After(type, policy)` list what a policy allows (decision
  113); the one-argument forms list the whole grammar.
- `FunctionDescriptor.IsBuiltIn`, and `FunctionMatch.ShadowsBuiltIn` on an app's function that shadows a built-in for
  the piped type (decision 125.2).

- Trimming and native AOT annotations (decision 128): the entry points (`SelectorExpressions`, `MemberExplorer<T>`,
  `FunctionCatalog`, `OperatorCatalog`, `SelectorRegistry`, `PropertySelectorExtensions`, the `string` conversions,
  `SelectorPolicy.WithRulesFromAssembly`) carry `[RequiresUnreferencedCode]` and `[RequiresDynamicCode]`, and the `T`
  of `PropertySelector<T>` and `MemberExplorer<T>` carries `[DynamicallyAccessedMembers]`. A trimmed or AOT app gets
  IL2026 / IL3050 at its call. Trimmed and native AOT apps aren't supported.

### Fixed

- A numeric literal in a comparison takes the other side's type, as in arithmetic: `Amount < 10.504` compares two
  decimals (decision 132.4).
Found by the parser's property tests (decision 123):

- A number with a signed exponent can be piped: `1E+30|Sign()` and `1e-5|Sign()` failed with "The selector is nested
  too deeply to parse.", and `ToString()` writes a large or small `double` that way (`1e30|Sign()` → `1E+30|Sign()`),
  so what it wrote didn't parse back.
- A piped negative literal keeps its parentheses in `ToString()`: `(-7)|Round()` was written `-7|Round()`, which reads
  as `-(7|Round())`.
- A minus before a number in parentheses folds into the number, as it does without them: `-(0)`, `-(-7)` and `--7`
  are the literals `0`, `7` and `7`, and `ToString()` writes them so. `-(0)` was written `-0`, which reads back as `0`.
- A grouped literal piped inside a condition is a constant, like the same literal without parentheses (079.7):
  `Id > (7)|Sign()` sent `7` as a query parameter.
- `(null)` piped inside a condition (`Id == (null)|ToText()`) is a `SelectorParseException` ("'null' can only be
  compared with '==' or '!='.") in both forms. The generic form threw an `ArgumentNullException`, and the non-generic
  form accepted it.
- A division by a literal past `decimal`'s range (`Pow(2.7m, 2) / 1e33`) threw an `OverflowException` while parsed;
  it parses.

## [0.11.0-preview] - 2026-12-09

Targets `net9.0`. Grammar 0.8. A minor release under decision 032: the grammar grows (additive: every selector that
parsed before parses as before, except one that calls an application's custom function named `DateTimeOffset` or
`ToDateOnly`, which now collides with the built-in), and an error's `Selector` / `Position` change in the
non-generic form (see Fixed). QueryShaper 0.15 depends on this release. Package validation passes against
`0.10.1-preview`.

### Grammar

- Grammar 0.8, additive: the `DateTimeOffset("…")` literal, such as `DateTimeOffset("2024-03-15T10:30:00+02:00")`. The
  text needs `Z` or an offset (without one the value would depend on the server's time zone) and the offset is kept.
  The rest of the date family already took a `DateTimeOffset`; it's now tested in both forms: parts through member
  access, the `Add…` functions (offset kept), `Min` / `Max`, `Coalesce`, `If` and comparisons, which compare instants.
  A built-in named `DateTimeOffset` collides with a custom function of that name registered by an application.
- `ToDateOnly()`, piped only as the other casts: a `DateTime`'s date (`At|ToDateOnly()`, `DateOnly.FromDateTime`),
  `DateOnly?` from a `DateTime?`. Translated on SQLite, SQL Server and PostgreSQL (filters, order, group keys). A
  `DateTimeOffset` isn't accepted: only PostgreSQL translates it, and its local and UTC dates differ. No `ToTimeOnly()`
  yet: SQLite doesn't translate it. Same collision note as above, for a custom function named `ToDateOnly`.

### API

- `SelectorLiteral.Format(DateTimeOffset)`, and `Format(object)` takes a `DateTimeOffset`; `SelectorDefaults.DateTimeOffsetLiteral`.
- `SelectorDefaults.ToDateOnly`.

### Fixed

- In the non-generic form, a cast of a nullable value can be compared with `null`: `MaybeQuantity|ToLong() == null`
  was rejected when parsed ("is long, which is never null"), because without a root type the cast declared its
  non-nullable result. It now declares no type until the expression is built, as the date functions do.

- In the non-generic form, an unknown property found when the expression is built now reports its position in the
  whole selector, as the generic form does: `Selector` is the whole text and `Position` points at the name, also
  inside a function argument, an arithmetic operand or a condition. Before, `Selector` was the property path alone
  and `Position` an offset into it (`Name|Trim()|Missing` gave position 0 in `'Missing'`; now position 12 in
  `'Name|Trim()|Missing'`). `Detail` and `Token` are unchanged.

## [0.10.1-preview] - 2026-12-08

Targets `net9.0`. QueryShaper 0.14 depends on this patch. Additive (a patch under decision 032): no grammar change,
and every selector that parsed before parses as before. Package validation passes against `0.10.0-preview`.

### API

- `SelectorMembers.AddUnavailable<TRow, TValue>(name, reason)` (Shapely Lens finding R11, for QueryShaper's relations
  across `DbContext`s): a member a selector can't read. Reading it is a `SelectorParseException` at its position whose
  `Detail` is the reason; `Complete` and `PropertiesExplorer` still list it, with its declared type and nothing behind
  it. Name is a working name.

## [0.10.0-preview] - 2026-12-06

Targets `net9.0`. QueryShaper 0.11 depends on this minor. Additive under decision 032: five new built-in function
names (077.8), and every selector that parsed before parses as before. Released as a minor with its own grammar
version (0.7), as decision 083 did for caller-supplied names. Package validation passes against `0.9.0-preview`.

### Grammar

- The casts (decisions 093.7 and 093.13): `ToInt()`, `ToLong()`, `ToDouble()`, `ToDecimal()` and `ToText()`, piped only, translated
  by the provider. `ToInt` and `ToLong` truncate on every provider (PostgreSQL's own cast rounds) and fail on a value
  out of range rather than wrap; `ToDecimal` takes integers only; `ToText` takes integers, `decimal` and `bool`. No text
  to number. See "Casts" in `docs/property-selectors.md`.

### API

- `FunctionCategory.Conversion`, the casts' category, added last so the other values keep their numbers.
- `SelectorDefaults.ToInt`, `ToLong`, `ToDouble`, `ToDecimal` and `ToText`.

## [0.9.0-preview] - 2026-12-05

Targets `net9.0`. QueryShaper 0.10 depends on this minor. Additive under decision 032: no selector text changes
meaning, and the grammar stays at 0.6 (members are written like properties, and resolve only where a caller supplies
them). Released as a minor because QueryShaper's range moves with it. Package validation passes against
`0.8.0-preview`.

### API

- `FunctionSet.Hint`: a sentence added to the error when one of the set's functions is used where the set isn't turned
  on ("'Previous' can't be used here. It's computed after the rows are read, …"). `null` by default, which gives the
  first sentence alone (Shapely Shop finding N13).
- `SelectorMembers` and `MemberFilter.WithMembers`: members a type doesn't declare, each built from the row by an
  expression the caller supplies (`Add<Contact, IQueryable<WebVisit>>("Visits", c => …)`), written like properties at
  any depth (`Visits|Count()`, `Contact.Email`), null-propagated, listed by `Complete` and `PropertiesExplorer`, and
  seen by filter rules as read-only properties of their row type (decision 090.7). Generic form only.
  `SelectorMembers.WithMaxDepth` caps how many members one selector nests; past it is a `SelectorParseException` at
  the member.

### Changed

- A function that exists in a set that isn't turned on is no longer reported as unknown: the message is "'Name'
  can't be used here." instead of "Unknown function 'Name'. 'Name' exists, but can't be used here." Still a
  `SelectorParseException` at the same position (Shapely Shop finding N13).

## [0.8.0-preview] - 2026-12-05

Targets `net9.0`. QueryShaper 0.9 depends on this minor. Additive under decision 032: no selector text changes
meaning, and the grammar stays at 0.6. Released as a minor because QueryShaper's range moves with it. Package
validation passes against `0.7.0-preview`.

### API

- **Function sets** (decision 088): functions kept apart from the main registry, for a library that gives them a
  meaning of its own. `SelectorRegistry.Set<TKey>()` returns the `FunctionSet` for an interface key, created on first
  use; a set has `Register(token, signatures, options)`, `Register(token, genericType, nonGenericType)` and
  `RegisterAssembly(assembly)`, which takes only the types that implement the key. A set is on only where a caller
  passes it: `MemberFilter.Parse<T>(text, names, sets)`, `MemberFilter.CompleteWith<T>(prefix, sets)` and
  `CompleteWith(Type, prefix, sets)`. `FunctionMatch.Set` says which set a suggestion comes from (`null` for the main
  registry). See "Function sets" in `docs/property-selectors.md`.
- `SelectorRegistry.RegisterAssembly` skips the types a set's key marks, and `SelectorRegistry.Register` with such a
  type throws `ArgumentException`. A main-registry name can't also be in a set, and the reverse
  (`InvalidOperationException`).

### Changed

- A function that isn't found but exists in a set that isn't turned on gets the hint "'Name' exists, but can't be
  used here."
- A function's null handling is read when the selector is parsed and kept on it, instead of being looked up by name
  again when the expression is built. No visible change for functions in the main registry.

## [0.7.0-preview] - 2026-12-04

Targets `net9.0`. QueryShaper 0.8 depends on this minor. Additive under decision 032: text that was rejected (`:`
followed by a name) gets a meaning, and every selector that parsed before parses as before. Released as a minor with
its own grammar version (0.6), as decision 079 did for conditions. Package validation passes against `0.6.0-preview`.

### Grammar

- **Caller-supplied names, `:name`** (decision 083): `Quantity / :total * 100`, `Price > :budget`,
  `Round(:share, 2)`, `:total|Round(2)`. A reference starts a chain like a property; it can't follow `|`. The generic
  form resolves it from the names given to the parse ("Unknown name ':total'." otherwise, with a hint for a
  differently cased name); the non-generic form keeps it as text and rejects it when built. `:` stays reserved
  everywhere else (`Age:a`, `First():a`, `: 1`). See "Caller-supplied names" in `docs/property-selectors.md`.

### API

- `SelectorNames`: an immutable set of names, with `AddValue(name, value)` (a query parameter),
  `Add(name, expression)` and `Add<TRow, TValue>(name, row => …)` (built on each row), `Contains`, `Parse<T>` and
  the static `IsValidName`.
- `MemberFilter.Parse<T>(selector, names)` and `PropertySelectorExtensions.ToGeneric<T>(selector, names)`.
- `MemberFilter.Complete<T>(prefix)` and `Complete(Type, prefix)` (decision 086): the new names of `Next`, which
  returns what can follow a prefix, unchanged.

### Deprecated

- `MemberFilter.Next<T>` and `Next(Type, prefix)` are `[Obsolete]` (a warning, an error under
  `TreatWarningsAsErrors`): use `Complete`, which takes and returns the same. They forward to `Complete` and will be
  removed before 1.0.

## [0.6.0-preview] - 2026-12-03

Targets `net9.0`. QueryShaper 0.7 depends on this minor. Grammar unchanged (0.5); the minor moves because the
namespaces break (decision 082). No behaviour changes.

### Breaking

- **Namespaces follow scenarios** (decision 082). No grammar or behaviour change; update `using`s:
  - `Steverzag.PropertySelectors.Extensions` is merged into `Steverzag.PropertySelectors` (`PropertySelectorExtensions`).
  - `Steverzag.PropertySelectors.MetaData` is renamed `Steverzag.PropertySelectors.Metadata`.
  - `ArgumentScope`, `PipedForm` and `FunctionCategory` move from `Steverzag.PropertySelectors.Registration` to
    `Steverzag.PropertySelectors`, next to `FunctionSignature` and `ArgumentConstraint`: reading `FunctionCatalog` no
    longer needs `Registration`, which keeps `SelectorRegistry`, `SelectorTokenAttribute` and `FunctionOptions`.

## [0.5.0-preview] - 2026-12-03

Targets `net9.0`. QueryShaper 0.6 depends on this minor. Grammar 0.5: conditions and conditional values (decisions
079 and 080). Nothing breaks: the grammar is additive under decision 032, and it ships as a minor because it adds
built-in names (`If`, `Switch`; 077.8) and has its own grammar section (079.10).

### Grammar

- **Conditions** (decision 079): `==`, `!=`, `<`, `>`, `<=`, `>=`, `&&`, `||` and unary `!`, with C#'s precedence,
  giving a `bool`: `Price > Cost`, `Status == "Active" && Lines|Count() > 2`. An enum compares with a member name in
  quotes; `null` is a literal as an operand of `==` / `!=`; `bool?` operands of `&&`, `||` and `!` are rejected with a
  hint (`X == true`); chained comparisons, a single `=` and a single `&` are rejected with a hint. See "Conditions" in
  `docs/property-selectors.md`.
- **`If()` and `Switch()`** (decision 080), SQL's `CASE`: `If(Price < 10, "Cheap", Price < 100, "Mid", "Premium")`
  takes pairs of a `bool` condition and a value; `Status|Switch("Open", 1, "Pending", 2, 3)` takes pairs of a match
  and a value, compared by `==`'s rules (literal matches are parameters). The last value is an optional else; without
  one, the result is null when nothing matches. Values unify like `Coalesce`'s. See "Conditional values" in
  `docs/property-selectors.md`.
- `||` is OR. Two pipes in a row (`A||B`) used to be rejected as an empty step; `| |` with a space still is.
- Literals that are operands in a condition are built as closure values, so EF sends them as parameters: requests
  that differ only by a value share one compiled query. Selectors without a condition, and function arguments, keep
  constants as before.

### API

- `FunctionCategory.Conditional`, and `SelectorDefaults.If` / `SelectorDefaults.Switch`.
- `OperatorCatalog.After(type)` lists the binary operators a selector accepts after a value of a type, as
  `OperatorMatch` (`Text`, `Kind`: `OperatorKind.Arithmetic`, `Comparison` or `Logical`).
- `SelectorContinuations.Operators`: the operators that can follow the text being completed, without comparisons that
  would chain, and with `&&` / `||` once the expression is a `bool`.
- `FunctionDescriptor.Name` holds the function's name (`Round`). `FunctionDescriptor.Token` returns the same value and
  is obsolete, since grammar 0.4 has no tokens; it will be removed in a later minor.

### Changed

- Built-in functions are registered from tables, and `SelectorRegistry.Initialize` no longer scans the library with
  reflection. Parsing allocates one string fewer per function. No API or behavior change (decision 078).

### Fixed

- `Max` / `Min` on a single value now point to `Greatest` / `Least`: `Subtotal|Max(1)` says "… For the larger of two
  values, write 'Greatest(1)'." The hint is given only when `Greatest` / `Least` accept the value (Shapely Shop N7).
- The old-syntax hint keeps the arguments: `$FN_MATH_ROUND(2)` says "Write 'Round(2)'" (it said `Round()`, which
  rounds to 0 digits), and `$FN_MATH_MAX(1)` says "Write 'Greatest(1)'" (it said `Greatest()`, which is invalid).
  When the arguments themselves use the old syntax, or the parenthesis isn't closed, it writes `Greatest(…)`
  (Shapely Shop N8).

## [0.4.0-preview] - 2026-12-02

Targets `net9.0`. QueryShaper 0.5 depends on this minor. Grammar 0.4: functions are written by name (decision 077).

### Breaking

- **Functions are written by name with `()`, and the `$FN_` tokens are removed.**
  `Reviews|$FN_ORDER_DESC(CreatedAt)|$FN_ELM_FIRST|Stars` is now `Reviews|OrderByDescending(CreatedAt)|First()|Stars`,
  and `Lines|$FN_AGGR_SUM(Quantity * UnitPrice)|$FN_MATH_ROUND(2)` is `Lines|Sum(Quantity * UnitPrice)|Round(2)`. The
  parentheses are required, also with no arguments: `Phones|Count()` is the aggregate, `Phones|Count` the list's
  property. Text in the old form is rejected with the name to write instead: "'$FN_ELM_FIRST' is the old syntax.
  Write 'First()'." Decision 077 has the full name table; most names are the .NET member's (`Average`, `OrderBy`,
  `ThenByDescending`, `ElementAt`, `AddDays`, `UtcNow`).
- `MATH_MAX` / `MATH_MIN` are `Greatest` / `Least` (SQL's `GREATEST` / `LEAST`); `Max` / `Min` are the aggregates only.
- `STR_LENGTH` is removed: use the `Length` property (`Name|Length`, `Name.Length`), which lifts through a nullable
  string since 0.3.
- The date differences are `DiffDays`, `DiffHours`, `DiffMinutes`, `DiffSeconds`, `DiffWeeks`, `DiffMonths` and
  `DiffYears`, with the same direction (`ShippedAt|DiffDays(CreatedAt)` is `ShippedAt - CreatedAt`).
- `ToString()` writes names, always with `()`.
- `SelectorDefaults` holds the names (`SelectorDefaults.ElementFirst` is `"First"`); `FunctionStart`,
  `ComplexSelectorStart` and `StringLength` are removed.
- Registering a function takes a name, an identifier such as `Percent`; a `$FN_` token is rejected. A built-in's name
  throws unless `Replace` is set, and a name that differs from a registered one only by case throws (see API).
- Error messages name functions by name ("Round can't be called with 3 arguments: 'Round(1, 2, 3)'.").

### Grammar 0.4

- A function is an identifier directly followed by `(`; a name without `(` is a property path. An unregistered name
  with `(` is "Unknown function", never a property lookup.
- `$` is reserved outside quoted strings, like `:`.
- A function follows `|`, never `.`: `Reviews.First()` is "A function can't follow '.'. Write it after a pipe:
  'Reviews|First()'." (A member after a function, `First().Number`, was already rejected the same way.)
- `@Name()` is rejected: an escaped name is never a function.
- Inside arithmetic, a function's `(` is never a group: `Round(Price) * 2` multiplies the function's result.
- New hints: a missing `()` ("Property 'First' was not found on type 'Phone'. To call the function, write 'First()'.")
  and a property written as a call ("Unknown function 'Age'. 'Age' is a property: write it without '()'.", generic
  form only, and not under a member filter).

### API

- `FunctionOptions.Replace` and `SelectorTokenAttribute.Replace`: take over a built-in function's name. Without it,
  registering a built-in's name throws "'Round' is a built-in function. Rename yours, or register it with Replace =
  true to keep it.", also when a later version adds a built-in with a name you use. It never takes over another
  registered function.
- `SelectorRegistry`: a name belongs to one registration whatever its signatures; names that differ only by case are
  rejected; every `Register` / `RegisterAssembly` loads the built-ins first, so a clash is found whatever the startup
  order; registering the same table or types again, including `RegisterAssembly` on this library, does nothing.
- `FunctionMatch.Text`: what to write for an overload after `|`, `Round()` when nothing is left to write or `Round(`
  when arguments follow, for completions.

### Fixed

- `FunctionCatalog.All`, `FunctionCatalog.After` and `MemberFilter.Next` could throw `ArgumentException` ("The index is
  equal to or greater than the length of the array…") when a function was registered on another thread at the same
  time: the registry was copied through LINQ, which sizes the array before copying. It's now an atomic snapshot.

### New function names

Every built-in name is new in 0.4 (decision 077's table). From now on, a release that adds a built-in name lists it
here, and ships in a minor release, since the name can collide with an app's function (077.8).

## [0.3.0-preview] - 2026-12-01

Targets `net9.0`. QueryShaper 0.4 depends on this minor.

### Breaking

- Null propagates through a chain like C#'s `?.` (decision 076, Shapely Shop findings N4 and N6). A step whose input
  can be null gives null instead of failing, and a value result becomes nullable, so declared and built types change:
  - a function on a nullable value: `MaybeAverage|$FN_MATH_ROUND(2)` is `double?` (was `double`), and the same for every
    `MATH_*` except `MAX` / `MIN`, every `DT_ADD*`, and the string functions on a nullable string
    (`Description|$FN_STR_LENGTH` is `int?`);
  - a math or `DT_ADD*` function with a nullable argument: `$FN_MATH_POW(MaybeQuantity, 2)` is `double?`;
  - a value behind a navigation declared nullable: `Category.Parent.Id` is `int?` when `Parent` is `Category?`;
  - a member after `ELM_FIRST`, `ELM_LAST` or `ELM_AT` on a collection of objects: `Reviews|$FN_ELM_FIRST|Stars` is
    `int?`.

  Before, these were typed as never null, while SQL returned NULL (so a client couldn't filter or order on the null),
  and building them in memory threw `InvalidOperationException` or `NullReferenceException` on a null. Code that
  expects the old type, such as a map into a non-nullable DTO member, now sees the nullable one. Required navigations,
  non-nullable strings, collections and code compiled without nullable annotations are unchanged.

### Grammar 0.3

- The types above are the grammar change; the text each selector accepts is unchanged.

### API

- `FunctionOptions.HandlesNull` and `SelectorTokenAttribute.HandlesNull`: a custom function that deals with a null
  piped value itself. By default a null piped value gives null without calling the function. Set on the built-ins
  that already handle null: `COALESCE`, `STR_ISNULLOREMPTY`, `STR_ISNULLORWHITESPACE`, `STR_CONCAT`, `STR_COMPARE`,
  `MATH_MAX`, `MATH_MIN` and `DT_DIFF*`.
- `FunctionDescriptor.HandlesNull`, and `FunctionCatalog.After` reports the lifted result type for a nullable piped
  value (`MATH_ROUND()` after `double?` is `double?`).

### Fixed

- Building one of the selectors above in memory no longer throws on a null; it gives null, as the database does.

## [0.2.0-preview] - 2026-12-01

### Breaking

- `SelectorBase.SelectorType` is renamed `PartType`, and `SelectorsMetaDataTree.SelectorType` is renamed `Type`
  (Shapely Shop finding 16, decision 061). A selector's `SelectorType` was the type of its first part only, while
  `Type` is the whole chain's, and a tree node's `SelectorType` was the whole path's, so the same name meant two
  things and was easy to mistake for `Type`. Code that read `selector.SelectorType` to get what a selector produces
  wanted `selector.Type`; the meaning of `selector.Type` is unchanged.

### Grammar 0.2

- Date differences: `$FN_DT_DIFFDAYS`, `$FN_DT_DIFFHOURS`, `$FN_DT_DIFFMINUTES` and `$FN_DT_DIFFSECONDS` give the time
  elapsed from a start to an end as a `double` (`ShippedAt|$FN_DT_DIFFDAYS(CreatedAt)`, or
  `$FN_DT_DIFFDAYS(ShippedAt, CreatedAt)`), on two `DateTime`, two `DateTimeOffset` or two `DateOnly` values; `double?`
  if either side is nullable. And `$FN_DT_NOWOFFSET` / `$FN_DT_UTCNOWOFFSET`, the current time as a `DateTimeOffset`.
  Additive: the tokens were unknown before (decision 065, Shapely Shop finding 6). Only PostgreSQL translates a date
  subtraction; SQL Server and SQLite need the EF add-on's `UseDateDifferenceTranslation()`.
- `$FN_DT_DIFFWEEKS` (days / 7, a `double`), and `$FN_DT_DIFFMONTHS` and `$FN_DT_DIFFYEARS`: complete months and years as an
  `int`, counted once the end's day of the month and time of day reach the start's (an age: 2000-06-10 to 2026-06-09
  is 25 years), on the same three types, with a `DateTimeOffset` read in UTC. Built from date parts, so on PostgreSQL,
  and on a `DateOnly` everywhere, they need no fallback. Additive (decision 066).- `$FN_AGGR_SUM`, `$FN_AGGR_AVG`, `$FN_AGGR_MIN` and `$FN_AGGR_MAX` take an optional argument computed on each element
  of the collection, then aggregated: `Lines|$FN_AGGR_SUM(Quantity * UnitPrice)`, or
  `$FN_AGGR_SUM(Quantity * UnitPrice)` on a group. The argument is read on the element, like an ordering key
  (`ArgumentScope.TargetElement`). It translates to one SQL aggregate on SQLite, SQL Server and PostgreSQL. Additive:
  that text was rejected before, and the forms without an argument are unchanged (decision 063, Shapely Shop
  finding 11). `FunctionCatalog.After` now also lists `AGGR_SUM` and `AGGR_AVG` with an argument after a collection of
  non-numbers (`List<string>`), since the argument can be numeric.

### API

- `SelectorRegistry.Register(token, signatures, options)` and `FunctionOptions`: register a custom function from its
  table of overloads alone, without writing the generic and non-generic selector records (decision 068, Shapely Shop
  finding 6). It parses in both forms and shows in `FunctionCatalog`. Additive.
- `SelectorDefaults.DateDiffDays`, `DateDiffHours`, `DateDiffMinutes`, `DateDiffSeconds`, `DateNowOffset` and
  `DateUtcNowOffset`, the new tokens (decision 065). `DateDiffWeeks`, `DateDiffMonths` and `DateDiffYears` (decision 066).
- Subtracting two dates (`ShippedAt - CreatedAt`) is still rejected, since arithmetic is numeric (decision 027), and the
  message now names the function to use: "… For the time between two dates, use '$FN_DT_DIFFDAYS(ShippedAt,
  CreatedAt)' (or DT_DIFFHOURS, DT_DIFFMINUTES, DT_DIFFSECONDS)."
- `MemberFilter.Next<T>(prefix)` and `Next(Type, prefix)`: what can be written next in a selector being typed, under
  the filter. It lists the members (with `MemberType` and the whole chain's `ChainType`) and, after a `|`, the
  functions that follow, including members after a function that returns an object (`Reviews|$FN_ELM_FIRST|`).
  New types `SelectorContinuations`, `MemberContinuation` and `SelectorSeparator` (decision 057, Shapely Shop
  finding 18). It also completes inside function arguments, arithmetic operands and groups, against the argument's
  scope, and reports the function as `SelectorContinuations.Argument` (`SelectorArgument`); inside a string literal it
  sets `InStringLiteral` and offers nothing. Those cases threw `ArgumentException` before (decision 069).

### Fixed

- `MemberFilter.Portable` hides `Guid.Variant`, `Guid.Version` and `decimal.Scale`. No provider translates them, so
  a filter or an order on one failed in EF Core (a 500 through QueryShaper); it is now a hidden member when the
  selector is parsed. A `Guid` or `decimal` property itself is still allowed.
- Every error message names types the C# way, through `TypeDisplay.Name`: "'*' needs numeric operands: 'Quantity'
  is IEnumerable<int>." where it said ``IEnumerable`1``, "Property 'Item1' was not found on type
  'ValueTuple<int, string>'" where it said ``ValueTuple`2``, and `string`, `bool`, `int`, `long`, `double`, `int?`
  instead of `String`, `Boolean`, `Int32`, `Int64`, `Double`, `Int32?`. This covers arithmetic, `$FN_COALESCE`,
  function arguments ("must be a number, not a string", "ambiguous between (a long) and (a double)"), unknown
  members, date and string functions, literals and `MemberRules` (Shapely Shop finding 11). Only the message text
  changes.

## [0.1.0-preview] - 2026-11-27

First preview. Targets `net9.0`, which is out of support; the targets move to every supported .NET at 1.0
(decision 037).

### Grammar 0.1

- Property paths with nested navigation and collection projection (`Address.City`, `Phones.Number`), and `@` to
  read a name that would otherwise parse as a literal (`@True`).
- Literals: numbers with `L` and `m` suffixes, booleans, strings, and the date literals `$FN_DT_DATETIME`,
  `$FN_DT_DATEONLY` and `$FN_DT_TIMEONLY`.
- Arithmetic (`+ - * /`, unary `-`, parentheses) over numeric operands, with C#-style widening.
- Functions, chained with `|`. Every function with a subject accepts the piped form, where the piped value is the
  first argument (`Price|$FN_MATH_ROUND(2)`); arguments resolve against the scope root.
  - Aggregation: `AGGR_COUNT`, `AGGR_LONG_COUNT`, `AGGR_COUNTDISTINCT`, `AGGR_SUM`, `AGGR_AVG`, `AGGR_MIN`,
    `AGGR_MAX`. `MIN`, `MAX` and `AVG` are nullable, so an empty collection gives `null`.
  - Element: `ELM_FIRST`, `ELM_LAST`, `ELM_ATINDEX`.
  - Ordering: `ORDER_ASC`, `ORDER_DESC`, `THEN_ORDER_ASC`, `THEN_ORDER_DESC`.
  - Math (19 functions). `ROUND`, `CEILING`, `FLOOR` and `TRUNCATE` are exact on `decimal`; `MAX` and `MIN` compare two
    values in a row and translate on every provider.
  - String (17 functions).
  - Date: `DT_ADD*` for years through milliseconds, `DT_NOW`, `DT_UTCNOW`, `DT_TODAY`.
  - Null handling: variadic `COALESCE`.
- Reserved for later meaning: a part that starts with `$` is always a function, never a property, and an unquoted
  `:` is rejected anywhere.
- Limits: 2,000 characters and a nesting depth of 32 by default (`SelectorLimits`).

### API

- `PropertySelector<T>` (generic, typed when parsed) and `PropertySelector` (non-generic), built from a string by
  an implicit conversion, with `PropertyAccess` to build the expression and a `ToString()` that round-trips.
- `SelectorParseException`, with the `Position` and `Token` of the error in the whole selector.
- `SelectorRegistry` and `[SelectorToken]`: custom functions from other assemblies, declared with signature tables.
- Metadata for UIs: `PropertiesExplorer<T>` and `SelectorsMetaDataTree` (the reachable paths and their types), and
  `FunctionCatalog` (the registered functions and which can follow a given type).
- `MemberFilter` (`All`, `Portable`, `Except`, `Only`): one rule that hides members from the metadata tree and
  rejects them when a selector is parsed.

### Known limitations

- `TimeOnly` parts (`OpensAt.Hour`) work in memory but don't translate on EF Core's SQLite provider.
- Function arguments are typed only in the generic form.
