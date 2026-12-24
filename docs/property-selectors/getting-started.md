# Getting started with PropertySelectors

This page takes you from the install to a selector running in an EF Core query, then shows how to guard selectors
that come from clients. If you want filtering, ordering and paging from a client request, start with
[QueryShaper](https://github.com/steverzag/query-shaper/blob/main/docs/query-shaper/getting-started.md) instead: it uses PropertySelectors for you.

## Install

```shell
dotnet add package Steverzag.PropertySelectors
```

The package has no dependencies. Everything in this page is in the `Steverzag.PropertySelectors` namespace.

## Parse a selector

A selector is a string. Convert it to `PropertySelector<T>`, where `T` is the type the selector reads from:

```csharp
using Steverzag.PropertySelectors;

PropertySelector<Order> customer = "Customer.Name";                 // o => o.Customer.Name
PropertySelector<Order> total    = "Lines|Sum(Quantity * UnitPrice)"; // o => o.Lines.Select(l => l.Quantity * l.UnitPrice).Sum()
PropertySelector<Order> rounded  = "Total|Round(2)";                // o => Math.Round(o.Total, 2)
PropertySelector<Order> late     = "ShippedAt == null && PlacedAt < DateTime(\"2026-01-01\")";
PropertySelector<Order> returns  = "Lines|Any(Returned)";             // o => o.Lines.Any(l => l.Returned)
```

Parsing checks everything it can: syntax, property names, function names, argument types. A mistake is a
`SelectorParseException` with a message a person can read and the position of the fault:

```csharp
PropertySelector<Order> broken = "Lines|Sum(Quantity * Price)";
// SelectorParseException: Property 'Price' was not found on type 'OrderLine'. Position 21 in 'Lines|Sum(Quantity * Price)'.
```

Each selector knows the type it produces, so you can check it before building anything:

```csharp
total.Type;   // decimal
late.Type;    // bool
```

## Use it in a query

`SelectorExpressions.CreateLambda` builds the lambda. Hand it to LINQ:

```csharp
var byTotal = SelectorExpressions.CreateLambda<Order, decimal>(total);   // x => x.Lines.Sum(…)

var biggest = await db.Orders.OrderByDescending(byTotal).Take(10).ToListAsync();
```

The result type must be the one the selector produces (`total.Type`), its nullable form (`decimal?`), or, for a
reference type, a base type or interface. Any other type throws an `ArgumentException`. When the type is known only at
run time, leave it out: `CreateLambda(total)` gives a `LambdaExpression` typed by the selector.

To use the selector inside a bigger expression, `SelectorExpressions.CreateMemberAccess(parameter, total)` gives the
body alone, built on a parameter of your choice.

EF Core treats the expression as if you had written the lambda yourself: it translates what it would translate in C#, and
refuses the rest ([what a provider can't run](guides/selector-policies.md#what-a-provider-cant-run)). The same expression
runs on a `List<Order>` through LINQ to Objects.

## Guard selectors from clients

A plain conversion (`PropertySelector<Order> s = text`) lets the text reach every public property and every function.
When the text comes from a client, parse it through a `SelectorPolicy` that says what the client may use:

```csharp
var policy = SelectorPolicy.All
    .Hide<Customer>(c => c.PasswordHash, c => c.CreditLimit)
    .ExceptFunctions(f => f.Name == "Now");

PropertySelector<Order> selector = policy.Parse<Order>(clientText);
```

A hidden member is reported exactly like a missing one, so a client can't learn that it exists. Catch
`SelectorParseException` (it derives from `ArgumentException`) and answer 400 with its `Detail`: the libraries write
their messages for clients, and never include your data.

Or use `policy.TryParse<Order>(clientText, out var selector, out var error)`, which gives a `SelectorError` with a code
instead of throwing. See [errors and limits](reference/errors-and-limits.md#without-an-exception).

When the result must have a certain type, name it too. A filter must be a `bool`:

```csharp
if (!policy.TryParse<Order, bool>(clientText, out var filter, out var error))
    return Results.BadRequest(new { error.Code, error.Detail });   // "Total" alone: "The selector must give bool, and 'Total' gives decimal."

var orders = db.Orders.Where(SelectorExpressions.CreateLambda<Order, bool>(filter));
```

Length and nesting are capped by `SelectorLimits` (2,000 characters, 32 levels by default), so a hostile selector can't
exhaust the stack.

## Next

- The [grammar](reference/grammar.md) and the [functions](reference/functions.md) list what a selector can say.
- [Selector policies](guides/selector-policies.md) cover the rules in depth, including what a database can run.
- [Metadata for UIs](guides/ui-metadata.md) shows how to build field pickers and completion on top.
