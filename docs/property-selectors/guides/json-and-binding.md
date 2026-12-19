# JSON and binding

A `PropertySelector` binds from selector text by itself: in a JSON body, a query string, a route value, an MVC model or
a configuration section. Bind the non-generic `PropertySelector`, then convert it to `PropertySelector<T>` once you
know the root type and the policy (decision 161).

## A request body

```csharp
public record ReportRequest(PropertySelector GroupBy, PropertySelector Total);

app.MapPost("/report", (ReportRequest request) =>
{
    var total = policy.Parse<Order>(request.Total.ToString()); // members checked against the policy
    // ...
});
```

```json
{ "groupBy": "Customer.Country", "total": "Lines|Sum(Quantity * UnitPrice)" }
```

When the body is read, the text is parsed: a syntax error, an unknown function or a selector over the
[limits](../reference/errors-and-limits.md) is a `JsonException`, so ASP.NET answers 400. Its message is the
selector's error and its inner exception the `SelectorParseException`. A value that isn't a string is refused the same
way ("A selector must be a string, not a number."). Members aren't checked yet: that is the policy's job, in
`policy.Parse<T>`.

Writing a selector gives its normalized text (`ToString()`), which reads back as the same selector, so saved report
definitions round-trip. `PropertySelectorJsonConverter` is named on the type, so nothing needs registering; it also
works with System.Text.Json source generation.

## Query strings, routes and forms

`PropertySelector` implements `IParsable<PropertySelector>`, so minimal APIs bind it from a route or query value:

```csharp
app.MapGet("/orders", (PropertySelector sort) => /* ... */);   // GET /orders?sort=Customer.Name
```

An invalid value is a 400. MVC model binding and configuration binding use its `TypeConverter` instead:

```csharp
public class ReportOptions
{
    public PropertySelector? DefaultSort { get; set; }   // "DefaultSort": "CreatedAt" in appsettings.json
}
```

A configuration value that isn't a valid selector fails when the options are bound, with the selector's error as the
inner exception.

## Why not `PropertySelector<T>`

Binding runs before your code, so it can't know which `SelectorPolicy` applies, and parsing against `T` without one
accepts members the policy hides. Convert where you know both:

- `policy.Parse<T>(selector.ToString())` checks members, functions and operators against the policy;
- `selector.ToGeneric<T>()` resolves types without a policy, for trusted text.

Both parse the text again; next to a query that costs little. A `PropertySelector<T>` in a DTO or an options class
is refused: in JSON with System.Text.Json's "could not be converted" `JsonException`, in configuration with a message
that says what to bind instead.

## The empty selector

`""` is the root itself, which the non-generic form holds as `null`. In JSON and configuration it binds as `null`, the
same as a JSON `null`. `IParsable` promises a value, so its `TryParse` refuses `""`; minimal APIs treat an empty query
value as missing anyway.

## Trimming

The converters and `IParsable` carry no trimming attributes: the framework calls them by reflection, so an attribute
would warn no one. As with the implicit conversion, the warning comes when the selector is built, through
`SelectorExpressions` (decision 128).
