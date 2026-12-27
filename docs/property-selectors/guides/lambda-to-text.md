# Write a selector in C#

`SelectorText.Of` turns a C# lambda into selector text, so the compiler checks the names and a rename in the code changes the text too
(decision 187):

```csharp
SelectorText.Of<Order>(o => o.Lines.Sum(l => l.Quantity))            // Lines|Sum(Quantity)
SelectorText.Of<Order>(o => o.Status == OrderStatus.Paid)            // Status == "Paid"
SelectorText.Of<Order>(o => o.Lines.Any(l => l.Quantity > o.Limit))  // Lines|Any(Quantity > $root.Limit)
```

Use it where code writes text that something else reads: a typed client that sends a selector, a saved report, a mapping, a test. In a
query of your own, use the lambda itself.

Every result has been parsed, so it's text the library accepts. A part that has no selector form throws a `NotSupportedException` that names it:
"'o.Lines.Single()' has no selector form: no function stands for this Enumerable.Single."

## Variables are written as their value

```csharp
var min = 100m;
SelectorText.Of<Order>(o => o.Total > min)                               // Total > 100m
SelectorText.Of<Order>(o => o.CreatedAt > DateTime.Now.AddDays(-7))      // CreatedAt > Now()|AddDays(-7)
```

- The value is the one the variable has when `Of` runs. A saved text keeps it.
- **The clock is not a value:** `DateTime.Now`, `UtcNow` and `Today`, and `DateTimeOffset.Now` and `UtcNow`, become functions, read each time the
  selector runs. To save today's date instead, put it in a variable first.
- A value from a user ends up in the text, quoted safely. If it's private, remember that the text may be logged or sent.

## What it takes

| C# | Selector |
|---|---|
| members, `x.Value`, `x.HasValue` | the path, `X != null` |
| `+ - * / %`, comparisons, `&&`, `\|\|`, `!` | the same |
| `c ? a : b`, `a ?? b`, `GetValueOrDefault()` | `If(c, a, b)`, `a\|Coalesce(b)` |
| casts to `int`, `long`, `double`, `decimal` | `ToInt()`, `ToLong()`, `ToDouble()`, `ToDecimal()`, left out when the operator converts by itself |
| `list.Contains(o.Year)`, a list of yours | `Year\|In(1, 7)` |
| `o.Tags.Contains("a")`, a collection of the row | `Tags\|Any($ == "a")` |
| the LINQ methods with a function of the same name, `list[1]`, `First(…)`, `FirstOrDefault(…)`, `Last…` | the function; `First(p)` is `Where(p)\|First()` |
| `Math` methods with a function | the function; `Math.Max` is `Greatest` and `Math.Min` is `Least` |
| `string` methods with a function, `+` between strings, `string.Join` | the function; `+` is `Concat` |
| `AddDays` and the others, `DateOnly.FromDateTime`, `TimeOnly.FromDateTime` | the function |
| `x.ToString()`, `x.ToString("yyyy", CultureInfo.InvariantCulture)` | `ToText()`, `Format("yyyy")` |

Not taken:
- **Your own methods,** `new { … }`, `SelectMany`, `Single`, and string methods with a `StringComparison`.
- **`$"…"`:** use `+`, with `ToString()` on what isn't a string.
- **The difference between two dates.** Write `DiffDays` and the others as text, and `Switch` too: C# has no form for them. The same goes for your
  registered functions.
- **An element of a middle level:** in a lambda inside a lambda, only the innermost element and the row can be read.
- **`checked` arithmetic,** also when the whole project is compiled with it.

## Where the result differs from C#

The text means what a selector means:
- **A null gives null** where C# throws: `Notes.Length` without notes, `First()` or `Max()` of nothing, `Discount.Value` without a discount
  ([null propagation](../concepts/null-propagation.md)).
- **A division by zero gives null** ([numbers](../reference/grammar.md#numbers)).
