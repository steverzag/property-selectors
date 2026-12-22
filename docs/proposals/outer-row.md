# Reading the outer row: `$root` or aliases

**Status:** decided 2026-12-22: `$root` alone, also allowed at the top level (decision 165). Kept as the comparison behind
it. Wish list item 30.

**Recommendation:** add `$root`, always the object the whole selector starts from. Keep `:` reserved for aliases, which
solve a different problem: naming a value in the middle of a chain. Add `$parent` only if someone needs a middle level.

## The problem

Inside an argument read per element, only the element can be reached:

| C# | Selector | Today |
|---|---|---|
| `o => o.Lines.Any(x => x.Quantity > 5)` | `Lines\|Any(Quantity > 5)` | works |
| `o => o.Lines.Any(x => x.Quantity > o.Total)` | `Lines\|Any(Quantity > Total)` | "Property 'Total' was not found on type 'Line'." |

The scope of `Any` is right: read on the row, `Total` would work and `Quantity` wouldn't. What's missing is a name for the
row. The examples use `Customer` (`Limit`, `Orders`) → `Order` (`Total`, `Lines`) → `Line` (`Quantity`, `Price`).

## Option A: `$root`

`$` is already the element. `$root` is the object the whole selector starts from, at any depth.

| Need | Selector on | Text |
|---|---|---|
| A line bigger than the order's total | `Order` | `Lines\|Any(Quantity > $root.Total)` |
| Lines priced above the order's average | `Order` | `Lines\|Count(Price > $root.Lines\|Average(Price))` |
| Each line's share of the total | `Order` | `Lines\|Max(Price / $root.Total)` |
| Two levels down, reading the customer | `Customer` | `Orders\|Any(Lines\|Any(Quantity > $root.Limit))` |
| An argument that isn't per element | `Customer` | `Orders\|Any(Lines\|Take($root.Limit)\|Count() > 1)` |

**What it can't do:** reach a middle level. On a `Customer`, "an order with a line bigger than *that order's* total" needs the
order, which is neither the root nor the element.

**A possible extension, `$parent`:** one level up from the element.

```text
Orders|Any(Lines|Any(Quantity > $parent.Total))      the order that has the line
```

With `$`, `$parent` and `$root`, every level is reachable up to two nested per-element arguments. A third leaves one
level out. It can be added later without changing `$root`.

**The name.** `ArgumentScope.Root` means the *nearest* scope: inside `Orders|Any(…)` it's the order. `$root` would mean the
outermost. The docs have to say so, and the enum's description should stop saying only "the scope root".

## Option B: aliases

Name a step with `:name` and use the name later (decision 031.3). The syntax was never settled; this is the 031 sketch,
extended to a collection, where the name stands for its element.

| Need | Selector on | Text |
|---|---|---|
| A middle level | `Customer` | `Orders:o\|Any(Lines\|Any(Quantity > :o\|Total))` |
| A value from the middle of a chain | `Customer` | `Orders\|First():a\|Total\|Least(:a\|Lines\|Count())` |
| The row | `Order` | no step to name: see below |

**What only aliases can do:** the second example. After `First()`, an argument can't refer to that order in any other way,
with or without `$root`.

**What they can't do by themselves:** the case we started from. In `Lines|Any(Quantity > Total)` the order isn't a step of
the chain, so there's nowhere to write its name. Aliases would also need one of these:

- a name that always exists, `:root`, which is option A spelled differently;
- a header that names the row, as a lambda does: `:o => Lines|Any(Quantity > :o|Total)`.

**Other questions to settle:**

- **`:name` is already used** for the names the caller supplies (`:top`). An alias and a supplied name can be the same. If
  that were an error, an app that adds a name could break a saved selector, so the alias should win.
- **A member after a name needs a pipe** today: `:o.Total` is an error that says to write `:o|Total`. Aliases either read
  that way or change the rule for both.
- **Where a name is visible:** nested arguments, later steps of the chain, or both, and whether it can be redefined.
- **An alias isn't stored.** Its expression is repeated wherever it's used, so a costly one runs again in SQL.

## Side by side

| | `$root` | `$root` + `$parent` | Aliases |
|---|---|---|---|
| Reads the row | yes | yes | only with `:root` or a header |
| Reads a middle level | no | yes, up to two nested arguments | yes, any |
| Reads a value from the middle of a chain | no | no | yes |
| New things to learn | one word | two words | declaring, using and visibility |
| Open syntax questions | few | few | many |
| Rejected today, so it can be added without a break | yes | yes | yes |

## What both need

- **Parsing:** the types of the outer levels have to be known inside an argument, to type and check `$root.Total`. Today
  only the element's type is.
- **Building:** `SelectorExpressions` keeps one scope root and replaces it inside an argument. It has to keep the outer
  ones too.
- **Policies** apply to `$root.Member` as to a bare member, or it becomes a way around a hidden one.
- **Null propagation**, `ToString()` and completion treat it like any other start of a chain.
- **The error** could point the way: "'Total' was not found on 'Line'. The row has it: write '$root.Total'." It must not do
  so for a member the policy hides (decision 147).

## What a database does with it

The C# these would build translates in EF Core 10. In a scratch app, a two-level `Any` reading both the order and the customer,
and a `Where` + `Sum` reading the customer, gave SQL on SQLite, SQL Server and PostgreSQL. It ran on SQLite with the same
results as memory; it wasn't run on the other two.

## Rejected: finding it by itself

`Lines|Any(Quantity > Total)` could look on the order when a line has no `Total`. The day someone adds `Total` to `Line`,
every saved selector that relied on it changes meaning, with no error.

## Why this revisits decision PS-160

PS-160 turned `$root` down because it "spends the reserved `$` on something narrower than aliases". Two things weren't considered
there: aliases can't name the row without something like `$root`, and `$` stays free for other words, since only `$`
itself has a meaning today.

## Decided

1. `$root` alone. `$parent` and aliases stay possible later.
2. `$root` is allowed outside a per-element argument, where `$root.Total` equals `Total`.
3. The word is `$root`.
