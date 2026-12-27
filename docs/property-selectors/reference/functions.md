# Functions reference

<!-- Generated from FunctionCatalog by tests/Steverzag.PropertySelectors.Tests/Docs/FunctionReference.cs.
     Don't edit by hand: run `$env:UPDATE_DOCS=1; dotnet test --filter FunctionReferenceTests`. -->

Every built-in function, read from `FunctionCatalog.All`. A test fails when this page and the catalog differ, so
what's here is what the library accepts. What the functions mean, their edge cases and what each database
translates are in [Function notes](function-notes.md); how a function call is written is in the
[grammar](grammar.md#functions-and-arguments).

How to read the tables:
- **Forms.** *piped*: the function works on the value before `|` (`Name|Trim()`). *piped or static*: the piped
  value is the first argument, so `Price|Round(2)` and `Round(Price, 2)` are the same. *static*: the function
  starts a chain and takes no piped value (`Now()`).
- **Piped value.** What the value before `|` must be (for a static call, the first argument).
- **Arguments.** The arguments written inside the parentheses, after the piped value. `…` means any number more.
- **Result.** The type the function gives for a sample of piped types; *same as the piped value* when it keeps
  the type, *follows the arguments* when the arguments decide it (see the notes). A nullable piped value gives
  the nullable result.
- **Per element.** The arguments are read on each element of the piped collection, not on the row: `Lines|Sum(Quantity)`
  reads a line's `Quantity`, and `$` is the element itself (`Tags|Any($ == "x")`). See
  [argument scope](../concepts/how-selectors-resolve.md#argument-scope).
- **Null.** *gives null*: a null piped value makes the result null (a value type becomes nullable). *handled*:
  the function deals with null itself.

## Aggregation

| Function | Forms | Piped value | Arguments | Result | Null |
|---|---|---|---|---|---|
| `Average` | piped, per element | a collection of numbers | none | `List<int>`, `List<long>`, `List<double>` → `double?`<br>`List<decimal>` → `decimal?` | gives null |
|  |  | a collection | an int, long, float, double or decimal | by the argument:<br>`int`, `long`, `double` → `double?`<br>`decimal` → `decimal?` |  |
| `Count` | piped, per element | a collection | none | `int` | gives null |
|  |  | a collection | a boolean | `int` |  |
| `CountDistinct` | piped | a collection | none | `int` | gives null |
| `LongCount` | piped, per element | a collection | none | `long` | gives null |
|  |  | a collection | a boolean | `long` |  |
| `Max` | piped, per element | a collection | none | `List<int>` → `int?`<br>`List<long>` → `long?`<br>`List<double>` → `double?`<br>`List<decimal>` → `decimal?`<br>`List<string>` → `string`<br>`List<DateTime>` → `DateTime?` | gives null |
|  |  | a collection | any value | by the argument:<br>`int` → `int?`<br>`long` → `long?`<br>`double` → `double?`<br>`decimal` → `decimal?`<br>`bool` → `bool?`<br>`string` → `string`<br>`DateTime` → `DateTime?`<br>`DateTimeOffset` → `DateTimeOffset?`<br>`DateOnly` → `DateOnly?`<br>`TimeOnly` → `TimeOnly?` |  |
| `Min` | piped, per element | a collection | none | `List<int>` → `int?`<br>`List<long>` → `long?`<br>`List<double>` → `double?`<br>`List<decimal>` → `decimal?`<br>`List<string>` → `string`<br>`List<DateTime>` → `DateTime?` | gives null |
|  |  | a collection | any value | by the argument:<br>`int` → `int?`<br>`long` → `long?`<br>`double` → `double?`<br>`decimal` → `decimal?`<br>`bool` → `bool?`<br>`string` → `string`<br>`DateTime` → `DateTime?`<br>`DateTimeOffset` → `DateTimeOffset?`<br>`DateOnly` → `DateOnly?`<br>`TimeOnly` → `TimeOnly?` |  |
| `Sum` | piped, per element | a collection of numbers | none | `List<int>` → `int`<br>`List<long>` → `long`<br>`List<double>` → `double`<br>`List<decimal>` → `decimal` | gives null |
|  |  | a collection | an int, long, float, double or decimal | the argument's type |  |

## Filtering

| Function | Forms | Piped value | Arguments | Result | Null |
|---|---|---|---|---|---|
| `All` | piped, per element | a collection | a boolean | `bool` | gives null |
| `Any` | piped, per element | a collection | none | `bool` | gives null |
|  |  | a collection | a boolean | `bool` |  |
| `Distinct` | piped | a collection | none | `List<int>` → `IEnumerable<int>`<br>`List<long>` → `IEnumerable<long>`<br>`List<double>` → `IEnumerable<double>`<br>`List<decimal>` → `IEnumerable<decimal>`<br>`List<string>` → `IEnumerable<string>`<br>`List<DateTime>` → `IEnumerable<DateTime>` | gives null |
| `DistinctBy` | piped, per element | a collection | any value | `List<int>` → `IEnumerable<int>`<br>`List<long>` → `IEnumerable<long>`<br>`List<double>` → `IEnumerable<double>`<br>`List<decimal>` → `IEnumerable<decimal>`<br>`List<string>` → `IEnumerable<string>`<br>`List<DateTime>` → `IEnumerable<DateTime>` | gives null |
| `Skip` | piped | a collection | an int | `List<int>` → `IEnumerable<int>`<br>`List<long>` → `IEnumerable<long>`<br>`List<double>` → `IEnumerable<double>`<br>`List<decimal>` → `IEnumerable<decimal>`<br>`List<string>` → `IEnumerable<string>`<br>`List<DateTime>` → `IEnumerable<DateTime>` | gives null |
| `Take` | piped | a collection | an int | `List<int>` → `IEnumerable<int>`<br>`List<long>` → `IEnumerable<long>`<br>`List<double>` → `IEnumerable<double>`<br>`List<decimal>` → `IEnumerable<decimal>`<br>`List<string>` → `IEnumerable<string>`<br>`List<DateTime>` → `IEnumerable<DateTime>` | gives null |
| `Where` | piped, per element | a collection | a boolean | `List<int>` → `IEnumerable<int>`<br>`List<long>` → `IEnumerable<long>`<br>`List<double>` → `IEnumerable<double>`<br>`List<decimal>` → `IEnumerable<decimal>`<br>`List<string>` → `IEnumerable<string>`<br>`List<DateTime>` → `IEnumerable<DateTime>` | gives null |

## Projection

| Function | Forms | Piped value | Arguments | Result | Null |
|---|---|---|---|---|---|
| `Select` | piped, per element | a collection | any value | follows the arguments | gives null |

## Element

| Function | Forms | Piped value | Arguments | Result | Null |
|---|---|---|---|---|---|
| `ElementAt` | piped | a collection | an integer literal | `List<int>` → `int`<br>`List<long>` → `long`<br>`List<double>` → `double`<br>`List<decimal>` → `decimal`<br>`List<string>` → `string`<br>`List<DateTime>` → `DateTime` | gives null |
| `First` | piped | a collection | none | `List<int>` → `int`<br>`List<long>` → `long`<br>`List<double>` → `double`<br>`List<decimal>` → `decimal`<br>`List<string>` → `string`<br>`List<DateTime>` → `DateTime` | gives null |
| `Last` | piped | a collection | none | `List<int>` → `int`<br>`List<long>` → `long`<br>`List<double>` → `double`<br>`List<decimal>` → `decimal`<br>`List<string>` → `string`<br>`List<DateTime>` → `DateTime` | gives null |

## Ordering

| Function | Forms | Piped value | Arguments | Result | Null |
|---|---|---|---|---|---|
| `OrderBy` | piped, per element | a collection | none | `List<int>` → `IOrderedEnumerable<int>`<br>`List<long>` → `IOrderedEnumerable<long>`<br>`List<double>` → `IOrderedEnumerable<double>`<br>`List<decimal>` → `IOrderedEnumerable<decimal>`<br>`List<string>` → `IOrderedEnumerable<string>`<br>`List<DateTime>` → `IOrderedEnumerable<DateTime>` | gives null |
|  |  | a collection | any value | `List<int>` → `IOrderedEnumerable<int>`<br>`List<long>` → `IOrderedEnumerable<long>`<br>`List<double>` → `IOrderedEnumerable<double>`<br>`List<decimal>` → `IOrderedEnumerable<decimal>`<br>`List<string>` → `IOrderedEnumerable<string>`<br>`List<DateTime>` → `IOrderedEnumerable<DateTime>` |  |
| `OrderByDescending` | piped, per element | a collection | none | `List<int>` → `IOrderedEnumerable<int>`<br>`List<long>` → `IOrderedEnumerable<long>`<br>`List<double>` → `IOrderedEnumerable<double>`<br>`List<decimal>` → `IOrderedEnumerable<decimal>`<br>`List<string>` → `IOrderedEnumerable<string>`<br>`List<DateTime>` → `IOrderedEnumerable<DateTime>` | gives null |
|  |  | a collection | any value | `List<int>` → `IOrderedEnumerable<int>`<br>`List<long>` → `IOrderedEnumerable<long>`<br>`List<double>` → `IOrderedEnumerable<double>`<br>`List<decimal>` → `IOrderedEnumerable<decimal>`<br>`List<string>` → `IOrderedEnumerable<string>`<br>`List<DateTime>` → `IOrderedEnumerable<DateTime>` |  |
| `ThenBy` | piped, per element | an ordered collection (sorted first with OrderBy() or OrderByDescending()) | none | same as the piped value | gives null |
|  |  | an ordered collection (sorted first with OrderBy() or OrderByDescending()) | any value | same as the piped value |  |
| `ThenByDescending` | piped, per element | an ordered collection (sorted first with OrderBy() or OrderByDescending()) | none | same as the piped value | gives null |
|  |  | an ordered collection (sorted first with OrderBy() or OrderByDescending()) | any value | same as the piped value |  |

## Math

| Function | Forms | Piped value | Arguments | Result | Null |
|---|---|---|---|---|---|
| `Abs` | piped or static | a number | none | same as the piped value | gives null |
| `Acos` | piped or static | a number | none | `double` | gives null |
| `Asin` | piped or static | a number | none | `double` | gives null |
| `Atan` | piped or static | a number | none | `double` | gives null |
| `Atan2` | piped or static | a number | a number | `double` | gives null |
| `Ceiling` | piped or static | a number | none | `int`, `long`, `double` → `double`<br>`decimal` → `decimal` | gives null |
| `Cos` | piped or static | a number | none | `double` | gives null |
| `Exp` | piped or static | a number | none | `double` | gives null |
| `Floor` | piped or static | a number | none | `int`, `long`, `double` → `double`<br>`decimal` → `decimal` | gives null |
| `Greatest` | piped or static | a number | a number | follows the arguments | handled |
| `Least` | piped or static | a number | a number | follows the arguments | handled |
| `Log` | piped or static | a number | none | `double` | gives null |
| `Log10` | piped or static | a number | none | `double` | gives null |
| `Pow` | piped or static | a number | a number | `double` | gives null |
| `Round` | piped or static | a number | none | `int`, `long`, `double` → `double`<br>`decimal` → `decimal` | gives null |
|  |  | a number | an integer | `int`, `long`, `double` → `double`<br>`decimal` → `decimal` |  |
| `Sign` | piped or static | a number | none | `int` | gives null |
| `Sin` | piped or static | a number | none | `double` | gives null |
| `Sqrt` | piped or static | a number | none | `double` | gives null |
| `Tan` | piped or static | a number | none | `double` | gives null |
| `Truncate` | piped or static | a number | none | `int`, `long`, `double` → `double`<br>`decimal` → `decimal` | gives null |

## String

| Function | Forms | Piped value | Arguments | Result | Null |
|---|---|---|---|---|---|
| `Compare` | piped or static | a string | a string | `int` | handled |
| `Concat` | piped or static | a string | a string | same as the piped value | handled |
|  |  | a string | a string, a string | same as the piped value |  |
|  |  | a string | a string, a string, a string | same as the piped value |  |
| `Contains` | piped | a string | a string | `bool` | gives null |
| `EndsWith` | piped | a string | a string | `bool` | gives null |
| `IndexOf` | piped | a string | a string | `int` | gives null |
| `IsNullOrEmpty` | piped or static | a string | none | `bool` | handled |
| `IsNullOrWhiteSpace` | piped or static | a string | none | `bool` | handled |
| `Join` | piped | a collection of strings | a string | `string` | gives null |
|  | static | — | a string, a string, a string, … | `string` |  |
| `Replace` | piped | a string | a string, a string | same as the piped value | gives null |
| `StartsWith` | piped | a string | a string | `bool` | gives null |
| `Substring` | piped | a string | an integer | same as the piped value | gives null |
|  |  | a string | an integer, an integer | same as the piped value |  |
| `ToLower` | piped | a string | none | same as the piped value | gives null |
| `ToUpper` | piped | a string | none | same as the piped value | gives null |
| `Trim` | piped | a string | none | same as the piped value | gives null |
| `TrimEnd` | piped | a string | none | same as the piped value | gives null |
| `TrimStart` | piped | a string | none | same as the piped value | gives null |

## Date

| Function | Forms | Piped value | Arguments | Result | Null |
|---|---|---|---|---|---|
| `AddDays` | piped or static | a DateTime, DateTimeOffset or DateOnly | a number | same as the piped value | gives null |
| `AddHours` | piped or static | a DateTime, DateTimeOffset or TimeOnly | a number | same as the piped value | gives null |
| `AddMilliseconds` | piped or static | a DateTime or DateTimeOffset | a number | same as the piped value | gives null |
| `AddMinutes` | piped or static | a DateTime, DateTimeOffset or TimeOnly | a number | same as the piped value | gives null |
| `AddMonths` | piped or static | a DateTime, DateTimeOffset or DateOnly | a number | same as the piped value | gives null |
| `AddSeconds` | piped or static | a DateTime or DateTimeOffset | a number | same as the piped value | gives null |
| `AddYears` | piped or static | a DateTime, DateTimeOffset or DateOnly | a number | same as the piped value | gives null |
| `DateOnly` | static | — | a quoted string | `DateOnly` | — |
| `DateTime` | static | — | a quoted string | `DateTime` | — |
| `DateTimeOffset` | static | — | a quoted string | `DateTimeOffset` | — |
| `DiffDays` | piped or static | a DateTime | a DateTime | `double` | handled |
|  |  | a DateTimeOffset | a DateTimeOffset | `double` |  |
|  |  | a DateOnly | a DateOnly | `double` |  |
| `DiffHours` | piped or static | a DateTime | a DateTime | `double` | handled |
|  |  | a DateTimeOffset | a DateTimeOffset | `double` |  |
|  |  | a DateOnly | a DateOnly | `double` |  |
| `DiffMinutes` | piped or static | a DateTime | a DateTime | `double` | handled |
|  |  | a DateTimeOffset | a DateTimeOffset | `double` |  |
|  |  | a DateOnly | a DateOnly | `double` |  |
| `DiffMonths` | piped or static | a DateTime | a DateTime | `int` | handled |
|  |  | a DateTimeOffset | a DateTimeOffset | `int` |  |
|  |  | a DateOnly | a DateOnly | `int` |  |
| `DiffSeconds` | piped or static | a DateTime | a DateTime | `double` | handled |
|  |  | a DateTimeOffset | a DateTimeOffset | `double` |  |
|  |  | a DateOnly | a DateOnly | `double` |  |
| `DiffWeeks` | piped or static | a DateTime | a DateTime | `double` | handled |
|  |  | a DateTimeOffset | a DateTimeOffset | `double` |  |
|  |  | a DateOnly | a DateOnly | `double` |  |
| `DiffYears` | piped or static | a DateTime | a DateTime | `int` | handled |
|  |  | a DateTimeOffset | a DateTimeOffset | `int` |  |
|  |  | a DateOnly | a DateOnly | `int` |  |
| `Now` | static | — | none | `DateTime` | — |
| `NowOffset` | static | — | none | `DateTimeOffset` | — |
| `TimeOnly` | static | — | a quoted string | `TimeOnly` | — |
| `TimeSpan` | static | — | a quoted string | `TimeSpan` | — |
| `Today` | static | — | none | `DateTime` | — |
| `UtcNow` | static | — | none | `DateTime` | — |
| `UtcNowOffset` | static | — | none | `DateTimeOffset` | — |

## Null handling

| Function | Forms | Piped value | Arguments | Result | Null |
|---|---|---|---|---|---|
| `Coalesce` | piped | any value | any value, any value, … | follows the arguments | handled |

## Conditional

| Function | Forms | Piped value | Arguments | Result | Null |
|---|---|---|---|---|---|
| `If` | piped or static | a boolean | any value, any value, … | follows the arguments | handled |
| `In` | piped or static | a single value | any value, any value, … | `bool` | handled |
| `Switch` | piped or static | a single value | any value, any value, any value, … | follows the arguments | handled |

## Conversion

| Function | Forms | Piped value | Arguments | Result | Null |
|---|---|---|---|---|---|
| `Format` | piped | a number, a date, a time or a TimeSpan | a string | `string` | gives null |
| `ToDateOnly` | piped | a DateTime or a DateTimeOffset | none | `DateOnly` | gives null |
| `ToDecimal` | piped | an integer | none | `decimal` | gives null |
| `ToDouble` | piped | a number | none | `double` | gives null |
| `ToInt` | piped | a number or an enum | none | `int` | gives null |
| `ToLong` | piped | a number or an enum | none | `long` | gives null |
| `ToText` | piped | an integer, a decimal, a boolean, an enum or a Guid | none | `string` | gives null |
| `ToTimeOnly` | piped | a DateTime or a DateTimeOffset | none | `TimeOnly` | gives null |
