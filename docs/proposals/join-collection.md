# Joining a collection into text: the forms of `Join`

**Status:** decided 2026-12-24: the piped form, for collections of text only (decision 178). Kept as the comparison behind it. Wish
list item 28.

**Recommendation:** add the piped form, `Tags|Join(", ")`, for collections of text only. Keep `Join(", ", Name, City)` as it
is, and have the error for `Join(", ", Tags)` show the piped form.

## The problem

`Join` puts separate strings together, and nothing puts a collection together:

| C# | Selector | Today |
|---|---|---|
| `string.Join(", ", o.Name, o.City)` | `Join(", ", Name, City)` | works |
| `string.Join(", ", o.Tags)` | `Tags\|Join(", ")` | "Join takes no piped value" |
| `string.Join(", ", o.Tags)` | `Join(", ", Tags)` | "argument 2 ('Tags') must be a string, not a List<string>" |

Both failing forms are rejected today, so allowing either one breaks no existing selector.

**Why it needs a decision.** In the functions that have both forms, the piped value is the first argument: `Price|Round(2)` is
`Round(Price, 2)`. In C#'s `Join` the first argument is the separator, so by that rule `Tags|Join(", ")` would mean
`Join(Tags, ", ")`. Decision 016.3 rejected the piped form for that reason.

## Question 1: how is it written?

The examples use `Order` (`Name`, `Tags`, `Lines`) → `Line` (`Name`, `Quantity`).

| Need | A: piped | B: C#'s order | C: a new name |
|---|---|---|---|
| All the tags | `Tags\|Join(", ")` | `Join(", ", Tags)` | `Tags\|JoinText(", ")` |
| The names of the lines | `Lines.Name\|Join(", ")` | `Join(", ", Lines.Name)` | `Lines.Name\|JoinText(", ")` |
| Filtered and in order | `Lines\|Where(Quantity > 1)\|OrderBy(Name)\|Select(Name)\|Join(", ")` | `Join(", ", Lines\|Where(Quantity > 1)\|OrderBy(Name)\|Select(Name))` | as A |
| Then used further | `Tags\|Join(", ")\|ToUpper()` | `Join(", ", Tags)\|ToUpper()` | as A |

**A: piped (recommended).**
- It reads in the order things happen, like everything else that takes a collection: `Tags|Count()`, `Tags|Max()`.
- It doesn't have to break the rule. Functions such as `Count` and `Where` are piped only, and the rule doesn't apply to them.
  `Join` would have one overload of that kind, for a collection, beside its static one, for separate strings.
- Cost: `Join` is the first built-in with a piped-only and a static-only overload. The reference has to say so.

**B: C#'s order.**
- It's exactly C#, and it leaves the rule and decision 016.3 as they are.
- Cost: a long chain ends up inside the parentheses, and it would be the only function on a collection that can't be piped.

**A and B together.** Two ways to write one thing, and `Tags|Join(", ")` would then equal `Join(", ", Tags)`, which does contradict
the rule. B can be added to A later without a break.

**C: a new name.** No question about the rule, but names are invented only where .NET has none (decision 077.6), and .NET has
`Join`.

## Question 2: which elements?

C# joins anything, calling `ToString()` on each element. Our static `Join` takes only text.

| | Text only (recommended) | Anything, as C# |
|---|---|---|
| `Lines.Quantity\|Join(", ")` | error that shows how to convert | `"2, 1, 3"` |
| Numbers | `Lines\|Select(Quantity\|ToText())\|Join(", ")` | no conversion needed |
| Same rule as the static form | yes | no: `Join(", ", Name, Quantity)` is an error |
| Grouped rows in the database | joined there | the rows are read and joined in memory |
| A collection of objects, by mistake | error | the class's name, repeated |

Accepting more types later is possible without a break. Accepting fewer isn't.

## What follows from C#

- **No elements** give `""`, not null.
- **A null element** counts as `""`: `x`, null, `z` give `"x, , z"`. To skip nulls: `Lines.Name|Where($ != null)|Join(", ")`.
- **The separator** can be any selector that gives text, read on the row like other arguments: `Tags|Join(Name)`.
- **`Name|Join(", ")` stays an error.** Text isn't a collection here, as with `Name|Count()`.
- **No value per element** (`Lines|Join(", ", Name)`): `Lines.Name` and `Select` already do it.

## What a database does with it

Checked in a scratch app on EF Core 10, with the C# that option A or B would build. The results were checked on SQLite. For SQL Server and
PostgreSQL only the generated SQL was, without running it.

| Use | SQLite | SQL Server | PostgreSQL |
|---|---|---|---|
| Showing it, from a related table | reads the rows, joins in memory | same | same |
| Showing it, after `Distinct()` | **fails** | works, as above | works, as above |
| Filtering by it, from a related table | **fails** | **fails** | **fails** |
| Filtering by it, a list stored in a column (`List<string>`) | **fails** | **fails** | `array_to_string` |
| Per group | `group_concat` | `STRING_AGG` | `string_agg` |
| Per group, with `OrderBy` | reads the rows, joins in memory | `STRING_AGG … WITHIN GROUP` | `string_agg(… ORDER BY …)` |

So it's a function for showing values, and for grouped rows, more than for filtering. Each failure is an EF Core error, not a wrong
result. To filter by the elements there's already `Tags|Any($ == "new")`. Without an `OrderBy`, the database chooses the
order of the text.

## What it takes to build

- **Parsing:** whether a function can be piped is set for the whole function today. It has to be set per overload.
- **Completion and the function catalog** offer `Join` after a collection of text, and not after other values.
- **Errors:** `Join(", ", Tags)` shows `Tags|Join(", ")`, and `Lines.Quantity|Join(", ")` shows the `Select` with `ToText()`.
- **Docs:** the functions reference, the grammar's table of forms, the function notes, and a decision that amends 016.3.

## Decided

1. The form: A. B stays possible later.
2. The elements: text only. More types stay possible later.
