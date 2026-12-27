# Function notes

The [functions reference](functions.md) lists every built-in function with its forms, arguments and result types. This
page says what they mean where the table can't: edge cases, result-type rules, and what each database runs.

"Each database" means EF Core 10 with SQLite, SQL Server 2022 and PostgreSQL 17, through the QueryShaper provider
packages' presets (`SqlitePresets`, `SqlServerPresets`, `PostgreSqlPresets`). A preset gives some built-ins a version
its database can translate, and refuses the ones it can't, with a 400 instead of a failed query. The provider tests
hold each preset to what's written here. Without a preset, the expression is .NET's, and a database may fail to
translate it.

## Aggregates

`Min`, `Max` and `Average` lift a value element to its nullable form first (`Numbers.Select(x => (int?)x).Max()`), so
**an empty collection gives `null`**, in memory and in SQL. `Sum` of an empty collection is 0.

| Function | Element type → result |
|---|---|
| `Count`, `CountDistinct` | `int` (`LongCount`: `long`). `CountDistinct` counts distinct **non-null** values, like SQL's `COUNT(DISTINCT x)`: `[1, null, 1, 2]` gives 2, in memory and in every database. C#'s `Distinct().Count()` would give 3, and EF translates it as 3 or 2 depending on the query's shape. |
| `Sum` | the element type: `int` → `int`, `decimal?` → `decimal?` |
| `Min`, `Max` | the nullable element type: `int` → `int?`; a reference type such as `string` stays as it is |
| `Average` | `int`, `long`, `double` → `double?`; `float` → `float?`; `decimal` → `decimal?` |

`Sum` and `Average` take `int`, `long`, `float`, `double` and `decimal` elements and their nullable forms. Anything
else is rejected: "Average must be applied to a collection of numbers, not a List<TimeSpan>: 'Average()'."

**An aggregate of a value computed per element.** `Sum`, `Average`, `Min` and `Max` also take one argument, read on
each element and then aggregated:

```text
Lines|Sum(Quantity * UnitPrice)          an order's total
Lines|Max(UnitPrice * 1.21)              its most expensive line, with tax
Shipments|Average(Weight|Ceiling())      a function per element
Lines|Sum(If(Returned, 0, Quantity))     a conditional sum
```

It builds `Lines.Select(x => x.Quantity * x.UnitPrice).Sum()`, which EF Core translates to one SQL aggregate. The
result type follows the table with the argument's type in place of the element type. `Count` and `LongCount` take a
condition instead (see [Filters](#filters)).

## Filters

`Where`, `Any`, `All`, `Count(cond)` and `LongCount(cond)` take a `bool` condition read on each element (decision
PS-160):

```text
Lines|Where(Returned)|Sum(Quantity)                 a filtered aggregate
Reviews|Where(Stars > 3)|OrderByDescending(CreatedAt)|First()
Tags|Any(Name == "x")                                EXISTS
Tags|Any($ == "x")                                   on a collection of values
Lines|All(Quantity > 0)                              NOT EXISTS (… NOT …)
Lines|Count(Returned)                                a conditional count
Orders|Any()                                         not empty
```

- They build LINQ's `Where`, `Any`, `All`, `Count` and `LongCount` with a lambda over the element, the shape EF Core
  translates (`Lines.Where(x => x.Returned).Sum(x => x.Quantity)`).
- `Where` keeps the element type, so anything that takes a collection can follow it. Its result is an
  `IEnumerable<T>`, even after an ordering: order after filtering.
- On an empty collection, `Any` is `false`, `All` is `true` and `Count` is 0, as in C# and SQL.
- The condition must be `bool`. A `bool?` (a nullable flag such as `Checked`, or one read through an optional navigation) is rejected with the hint
  conditions give: write `Checked == true` (null counts as false) or `Checked != false` (null counts as true).
- A literal compared in the condition is a query parameter, as in any condition.
- A collection is never null (see [null propagation](../concepts/null-propagation.md)), also after an optional
  navigation, so their results aren't lifted to nullable.

**Part of a collection.** `Take(n)` keeps the first `n` elements, `Skip(n)` drops them, `Distinct()` drops repeats, and
`DistinctBy(key)` keeps the first element for each value of a key read on the element (decisions 163 and 164):

```text
Reviews|OrderByDescending(CreatedAt)|Take(3)|Average(Stars)    the average of the last three
Lines|OrderBy(Id)|Skip(1)|Sum(Quantity)                        all but the first
Reviews.Country|Distinct()|Count()                             how many countries, null included
Reviews|OrderByDescending(CreatedAt)|DistinctBy(Country)       the latest review of each country
```

- **Order before `Take` and `Skip`.** Without an ordering, a database picks which rows come first.
- The count is any `int`: a number, a member of the row (`Reviews|Take(Size)` reads the product's `Size`, not a review's), a
  computed value or a name (`Take(:top)`). An `int?` is rejected: write `Take(Limit|Coalesce(0))`.
- A negative number written in the selector is rejected when it's parsed. A value that turns out negative is the
  runner's: .NET's `Take` gives nothing and `Skip` skips nothing; databases differ. Past the end, `Take` gives what there
  is and `Skip` gives nothing.
- A written number goes into the query as a constant, so each different one is a different query to EF Core.
- **A count read from the row (`Take(Size)`) fails on SQLite** when the query runs: its `LIMIT` can't read a column. EF Core
  10 writes SQL for it on SQL Server and PostgreSQL. A name (`Take(:top)`) is a query parameter and runs on SQLite too.
- The result is an `IEnumerable<T>`, so `ThenBy` can't follow. `Distinct` doesn't keep an order in SQL: order after it.
- `Distinct` takes `null` as a value; [`CountDistinct`](#aggregates) doesn't count it. On a collection of objects it
  compares whole rows in SQL and, in memory, uses the type's `Equals` (the same object, for most classes).
- **EF Core 10 doesn't translate `DistinctBy`** on SQLite, SQL Server or PostgreSQL. It runs in memory; for a database,
  [hide or rewrite it](../guides/selector-policies.md#what-a-provider-cant-run). `null` is a key like any other.
  A plain `GroupBy(key).Select(g => g.First())` isn't a safe rewrite: EF Core drops the ordering before it.

**A value for each element.** `Select(value)` gives a collection of the values computed from each element (decision 169):

```text
Lines|Select(Quantity * UnitPrice)|Distinct()|Count()               how many different line totals
Lines|Select(Quantity * UnitPrice)|OrderByDescending($)|Take(3)|Sum()    the three largest, added up
Lines|OrderBy(Id)|Select(Quantity * UnitPrice)|First()              the first line's total
Lines|Select(Quantity > 0)|All($)                                   conditions are values too
```

- It builds LINQ's `Select`. The value can be any selector: a member, a computed value, a condition or a literal.
- After it the element is the value, so `$` names it and the element's members are gone:
  `Lines|Select(Quantity)|Where($ > 5)`. The row is still `$root`.
- Null values are kept: `Sum` skips them, `Distinct` counts null as a value.
- **A collection as the value nests, as in C#**: `Orders|Select(Lines)` has one collection per order. A path flattens:
  `Orders.Lines` is one collection of lines. `First()` on nested collections gives null when there are none, and a
  function after it then throws in memory (`Orders|Select(Lines)|First()|Count()` with no orders).
- The result is an `IEnumerable<T>`, so `ThenBy` can't follow.
- For one aggregate, `Lines|Sum(Quantity * UnitPrice)` is shorter and means the same.

**Ordering.** `ThenBy` and `ThenByDescending` need an ordered collection, so they follow `OrderBy()` or
`OrderByDescending()`; both are checked when the selector is parsed. The ordering key is read on the element:
`Phones|OrderBy(Number)|First()`.

**Elements.** `First`, `Last` and `ElementAt` on a collection of objects give null when there's no such element, so
what follows them is [null-propagated](../concepts/null-propagation.md). On a collection of values they give the
type's default, as `FirstOrDefault` does. `ElementAt`'s index is an integer literal.

## Math

- **Rounding.** `Round`, `Ceiling`, `Floor` and `Truncate` use the `Math` overload for the operand's type when there
  is one, and `double` otherwise (`Ceiling` on an `int` is a `double`). **On a `decimal` they're exact** and return
  `decimal`: `Price|Round(3)` on `0.5015` is `0.502`.
- **`Round` is C#'s `Math.Round`,** which rounds a half to even: `Round(2.5)` is 2, `Round(3.5)` is 4, `Round(-2.5)` is
  -2, `Round(1.25, 1)` is 1.2. In SQL, it's the database's `ROUND`, which on SQLite, SQL Server and PostgreSQL rounds a
  half away from zero: `Round(2.5)` on a column is 3 there. A `Round` that reads no row (`Round(2.5)`) is computed in
  .NET, so it's 2. For half away from zero everywhere, define a function of your own, with an override
  for the database (see [custom functions](../guides/custom-functions.md#write-it-as-lambdas)).
- **`Round`'s digits** are C#'s: 0 to 28 for a `decimal`, 0 to 15 for any other number. A number out of that range is an
  error in the selector, on a database that would accept it too (`Price|Round(-1)`). For tens, write
  `(Price / 10)|Round() * 10`. The digits can also be any selector that gives an integer (`Round(Price, Digits)`,
  `Round(Price, Digits + 1)`). Their value isn't known when the selector is parsed: out of range, .NET throws
  `ArgumentOutOfRangeException` (a 400 in QueryShaper), and a database applies its own rule.
- **`Abs`** keeps the value's type, as C#'s `Math.Abs`: `Quantity|Abs()` is an `int`. A `byte`, `ushort` or `uint` gives a `short`,
  `int` or `long`, the overload C# picks, and a `ulong`, which C# has none for, is returned as it is. The lowest value of a type
  (`int.MinValue`) has no positive one: an `OverflowException` in memory, a database error in SQL. A minus sign applies after the
  function, so write `(-5)|Abs()`.
- The other math functions return `double`, and `Sign` returns `int`.
- **`Greatest` and `Least`** pick the larger or smaller of their values in one row (SQL's `GREATEST` / `LEAST`); the
  aggregates over a collection are `Max` and `Min`. `Price|Greatest(1)` is `Greatest(Price, 1)`.
  - **Type:** the values' common type, by the [numbers](grammar.md#numbers) rules: `Greatest(int, long)` is `long`,
    `Greatest(Price, 1)` is `decimal`.
  - **Nulls are ignored:** `Greatest(null, 5)` is 5. The result is null only when every value is, so it's nullable
    only when every value's type is.
  - They're built as a conditional (`a >= b ? a : b`), so they translate everywhere, including SQL Server before 2022.
    Each operand appears twice in the SQL (a nullable one three times): free for columns, but a subquery operand
    (`Reviews|Count()`) may be computed more than once per row.
  - In memory, `NaN` isn't propagated the way `Math.Max` does it: `Greatest(NaN, 1)` is 1.

| Database | What its preset does |
|---|---|
| SQLite | `Round`, `Ceiling`, `Floor`, `Truncate`, `ToInt` and `ToLong` on a `decimal`, which SQLite stores as text, run in `double`: rounding has `double` precision there (`0.5015` rounds to `0.501`). EF Core doesn't translate `Abs` on a `decimal` in a filter; it does translate `If(Balance < 0, -Balance, Balance)`. |
| SQL Server | Every math function translates on every numeric type. |
| PostgreSQL | `Round` on a `double` or `float` runs in `numeric`, since PostgreSQL has `round(numeric, int)` but no `round(double, int)`, so rounding a `double` to digits works (`Reviews.Stars|Average()|Round(2)`). It converts through the value's text, so every digit is kept. A value stored just below a half rounds as it's written: `2.675` is 2.67499999… as a `double`, so C# gives 2.67, but PostgreSQL rounds `2.675` to 2.68 (also `1.005` → 1.01). A session that sets `extra_float_digits` to 0 or below cuts the text to 15 significant digits, and `Round` loses the ones past that. |

## Strings

- A string's length is its `Length` property: `Name|Length`, or `Name.Length`.
- `Concat`, `Compare`, `IsNullOrEmpty` and `IsNullOrWhiteSpace` handle a null value themselves; the other string
  functions give null on a null piped value.
- **`Join` puts a separator between strings:** a collection's, `Tags|Join(", ")`, or separate ones, `Join(", ", Name, City)`. Both are C#'s
  `string.Join`: a null counts as empty text, and a collection with no elements gives `""`.
  - The elements must be strings. Take or compute them first: `Lines.Name|Join(", ")`, `Lines|Select(Quantity|ToText())|Join(", ")`.
  - To skip nulls and set the order: `Lines|Where(Name != null)|OrderBy(Name)|Select(Name)|Join(", ")`.
  - In EF Core 10 it's for showing values. On a related table EF Core reads the rows and joins them in memory; filtering by the result fails
    on SQLite, SQL Server and PostgreSQL. For a list stored in a column, only PostgreSQL can filter by it. SQLite can't show it
    after `Distinct()`.
  - On a group (`Select(Name)|Join(", ")`) the database joins: `STRING_AGG`, `string_agg` or `group_concat`. With an `OrderBy`, SQLite
    joins in memory instead. Without one, the database chooses the order.
- In memory these are the .NET methods: an argument that is null (`Name|Substring(MaybeIndex)`) throws, and so does a `Substring` past
  the end of the text. A database gives `null`, and the text there is. QueryShaper's uploads and blends do as a database does.
- `Contains` and equality are ordinal in memory. The other functions that compare or change case follow the [culture](#culture).
  In SQL, all of them follow the column's collation.

## Dates

**Adding.** Each `Add…` function accepts only the date types that have that method: `AddYears`, `AddMonths` and
`AddDays` take `DateTime`, `DateTimeOffset` and `DateOnly`; `AddHours` and `AddMinutes` take `DateTime`,
`DateTimeOffset` and `TimeOnly`; `AddSeconds` and `AddMilliseconds` take `DateTime` and `DateTimeOffset`.

**Elapsed time.** `DiffDays`, `DiffHours`, `DiffMinutes`, `DiffSeconds` and `DiffWeeks` give the time from a start to
an end as a `double`, fractions included: `ShippedAt|DiffDays(CreatedAt)` is `(ShippedAt - CreatedAt).TotalDays`, and
is negative when the end comes first. Both sides must be the same type: two `DateTime`, two `DateTimeOffset` (compared
as instants, whatever their offsets) or two `DateOnly` (whole days). `TimeOnly` isn't accepted, since a time of day has
no direction across midnight. If either side is nullable the result is `double?`. Arithmetic stays numeric, so
`ShippedAt - CreatedAt` is rejected with a pointer to these functions.

```csharp
PropertySelector<Shipment> transit = "DeliveredAt|DiffHours(ShippedAt)";   // double? if DeliveredAt is nullable
PropertySelector<Order>    age     = "UtcNowOffset()|DiffDays(CreatedAt)"; // CreatedAt is a DateTimeOffset
```

**Complete months and years.** `DiffMonths` and `DiffYears` count whole units, as an `int` (`int?` with a nullable
side): the calendar months from start to end, less one while the end's day of the month and time of day haven't
reached the start's. Years are complete months / 12. So an age or a tenure reads as people expect, and a negative span
counts toward zero:

| Start → end | `DiffMonths` | `DiffYears` |
|---|---|---|
| 2025-01-15 10:00 → 2025-03-15 10:00 | 2 | 0 |
| 2025-01-15 10:00 → 2025-03-15 09:59 | 1 | 0 |
| 2025-01-31 → 2025-02-28 (day 31 not reached) | 0 | 0 |
| 2000-06-10 → 2026-06-09 / 2026-06-10 | 311 / 312 | 25 / 26 |
| 2024-02-29 → 2025-02-28 / 2025-03-01 | 11 / 12 | 0 / 1 |
| 2025-03-15 10:00 → 2025-01-15 10:00 | -2 | 0 |

A Feb 29 start completes its year on Mar 1 in a non-leap year, as PostgreSQL's `age()` does. A `DateOnly` has no time
of day, so only the day counts. A `DateTimeOffset` is read in UTC, so two values in different offsets are compared on
one calendar.

```csharp
PropertySelector<Customer>     age    = "Today()|DiffYears(BirthDate)";
PropertySelector<Subscription> tenure = "UtcNowOffset()|DiffMonths(StartedAt)";
```

**Durations.** A `TimeSpan` compares with a literal, `Duration > TimeSpan("01:30:00")`, on SQL Server and PostgreSQL. SQLite can't order durations,
only test `==` and `In`. Its parts and totals are members: `Duration.TotalHours > 1.5`, `Lines|Sum(Duration.TotalMinutes)`,
`CreatedAt|AddHours(Duration.TotalHours)`. Totals run on PostgreSQL and in memory, so on SQL Server compare with a literal. A SQL Server
`time` column holds less than 24 hours: comparing it with a longer or a negative literal is an error there ("SqlDbType.Time overflow"), as with a
C# variable.

**Now.** `Now()`, `UtcNow()` and `Today()` are `DateTime`; `NowOffset()` and `UtcNowOffset()` are `DateTimeOffset`.

| | SQLite | SQL Server | PostgreSQL |
|---|---|---|---|
| `Diff…` on two `DateTime` | yes, through `julianday()`, to about a millisecond | yes, exact (`DATEDIFF`, minutes then microseconds) | yes, exact |
| `Diff…` on two `DateTimeOffset` | **refused**: SQLite stores it as text | yes, exact; months and years read `AT TIME ZONE 'UTC'` | yes, exact |
| `Diff…` on two `DateOnly` | yes | yes | yes |
| `Add…` on a `DateTimeOffset` | **refused** | yes | yes |
| `Now()` against a column | yes | yes | **no**: `DateTime.Now` is a `timestamp`, a UTC column a `timestamptz`; use `UtcNow()` |
| `NowOffset()` against a column | **no** | yes | **no**: use `UtcNowOffset()` |

"Refused" is a 400 from the preset, at the function. "No" fails when the query runs.

## Null handling

`Coalesce` is in the [grammar](grammar.md#coalesce-a-default-for-null), since its typing rules are the grammar's.

## Conditional

`If` and `Switch` are in the [grammar](grammar.md#conditional-values-if-and-switch), and so is [`In`](grammar.md#a-value-in-a-list-in).

## Casts

The [grammar](grammar.md#casts) lists the casts. On SQLite, the preset runs `ToInt()` and `ToLong()` on a `decimal` in
`double`, as it does `Truncate()`. PostgreSQL's own cast rounds, so its preset truncates first for `ToInt()` and `ToLong()`;
without the preset, PostgreSQL rounds there.

`ToInt()` and `ToLong()` on an enum give its number, as C#'s `(int)status`. EF Core translates it when the column
holds the number, its default. With the enum stored as text (`HasConversion<string>()`) the database casts the name: SQLite gives
`0`, and SQL Server and PostgreSQL fail the query. Hide the casts there, or compare with the name (`Status == "Open"`).

**`ToText()` on an enum or a `Guid`** gives the enum's name and the `Guid` as C# writes it: `Lines|Select(Status|ToText())|Join(", ")`. SQLite,
SQL Server and PostgreSQL run it, also in a filter, for an enum stored in a column, with these differences from C#:
- SQL Server and SQLite write a `Guid` in **uppercase**, so on SQLite `Id|ToText() == "3f25…"` finds nothing. To compare, write
  `Id == "3f25…"`, which works everywhere.
- A combination of `[Flags]` values is its number (`3`), not its names (`Read, Write`).
- **`DayOfWeek` isn't stored but computed from a date, and EF Core treats it differently.** On PostgreSQL `CreatedAt.DayOfWeek|ToText()` gives the
  number (`5`), with no error, so comparing it with `"Friday"` finds nothing. SQLite and SQL Server can't run it in a filter or an ordering. On a
  nullable date, PostgreSQL can't either. To compare, write `CreatedAt.DayOfWeek == "Friday"`, which works on SQLite and PostgreSQL. SQL Server can't
  filter by `DayOfWeek` at all.

**`ToDateOnly()` and `ToTimeOnly()`**:

| In a filter or an ordering | SQLite | SQL Server | PostgreSQL |
|---|---|---|---|
| `ToDateOnly()` on a `DateTime` | yes | yes | yes |
| `ToTimeOnly()` on a `DateTime` | **no** | yes | yes |
| either on a `DateTimeOffset` | **no** | yes, at the value's own offset | yes, in UTC, the only offset it stores |

**`Format` is C#'s `ToString(format, CultureInfo.InvariantCulture)`**, for a number, a date, a time or a `TimeSpan`: `CreatedAt|Format("yyyy-MM")`,
`Price|Format("N2")`, `Dates|Select($|Format("yyyy-MM-dd"))|Join(", ")`.
- The format is any text, so it can be computed or a name's value (`Format(:pattern)`). A computed one is checked when the selector
  runs, and a wrong one is a `FormatException`.
- A `TimeSpan`'s format needs a `\` before each `:`, as in C#: `Duration|Format("hh\:mm")`. `hh` is the hours without the days, so 26 hours
  gives `02:00`; `"c"` gives `1.02:00:00`.
- After arithmetic, use parentheses: `(Price * Quantity)|Format("N2")`.
- In EF Core 10 it's for the final `Select`, where EF Core reads the value and formats it in memory. SQLite, SQL Server and PostgreSQL
  can't translate it in a filter, an ordering or a grouping. To filter by month, compare the parts:
  `CreatedAt.Year == 2026 && CreatedAt.Month == 12`.
- A policy can [hide it or replace what it builds](../guides/selector-policies.md#a-databases-version-of-a-built-in) with something
  the database runs.

**Not offered** yet. A cast can be added later without breaking anything, so each waits for a need. The first reason is
C#'s; the database findings in parentheses are why a preset would refuse it if it's added:
- Text to a number: `int.Parse` throws on one bad row and reads the current culture. Parse text in memory instead, as
  QueryShaper's row sets do. (No database agrees: SQLite doesn't translate it, SQL Server reads `""` as 0, PostgreSQL
  reads `"0x1F"` as 31.)
- A `double` or a date with `ToText()`: its text depends on the format, so say which with `Format`. (SQL Server keeps six significant
  digits of a `double`.)
- A `double` to `decimal`: clean in C#, but no one has needed it. (SQL Server keeps two decimals, SQLite gives text.)
- Other date conversions, and `char`: no need yet, and no probe covered them.

## Culture

Reading a selector never depends on the culture: numbers, dates and names mean the same on every server. What some functions
give in memory does, because they are C#'s own methods and those use `CultureInfo.CurrentCulture` (decision 177):

| | Depends on the culture | Example |
|---|---|---|
| `ToText()` | the decimal separator and the minus sign | `10.50` is `10,50` under `de-DE` |
| `ToLower()`, `ToUpper()` | the Turkish `i` | `INFO` is `ınfo` under `tr-TR`, so `Name\|ToLower() == "info"` misses it |
| `StartsWith()`, `EndsWith()`, `IndexOf()` | what counts as a letter | `csak` doesn't start with `c` under `hu-HU`, where `cs` is one letter |
| `Compare()`, and `OrderBy`, `Min` and `Max` on text | the alphabet's order | `ö` comes before `z` under `de-DE` and after it under `sv-SE` |

`==`, `In` and `Contains` compare text character by character, whatever the culture, and `Format` always uses the invariant one. In a query the database
decides, by its own rules and collation, whatever the server's culture is.

For the same result on every server, set `CultureInfo.CurrentCulture = CultureInfo.InvariantCulture` before running a
selector in memory. The functions don't do it themselves: EF Core translates `ToLower()` and `ToString()`, but not
`ToLowerInvariant()` or `ToString(culture)`.
