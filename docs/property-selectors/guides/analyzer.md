# Checking selector text at compile time

The package includes an analyzer that checks selector text written as a string constant in your code. A typo that
would throw a `SelectorParseException` at run time becomes a build error, with a squiggle in the editor (decision 162).
It runs in every project that references the package; there is nothing to install or configure.

```csharp
PropertySelector<Order> total = "Lines|Summ(Quantity * UnitPrice)";
//                                     ~~~~ PSEL003: 'Summ' isn't a known function; did you mean 'Sum'
PropertySelector<Order> name = "Custmer.Name";
//                              ~~~~~~~ PSEL002: Property 'Custmer' was not found on type 'Order'.
```

## The rules

| Rule | Severity | Reported when |
| --- | --- | --- |
| PSEL001 | Error | The text has a syntax error: unbalanced parentheses, an unclosed string, an empty part between pipes (`Lines\|`), a group after a pipe. |
| PSEL002 | Error | A member path names a property the type doesn't have, or one it has under a different case. |
| PSEL003 | Warning | The text calls a function the analyzer doesn't know (not built in, not declared with `[SelectorToken]`, not listed in `.editorconfig`) whose name is close to a known one: most likely a typo. |
| PSEL004 | Suggestion | The text calls a function the analyzer doesn't know and whose name is close to none: most likely registered at run time. |

Messages are the ones the library throws, so the error at compile time reads like the one it replaces.

## What is checked

- **Where:** a string constant (a literal, a `const` or a constant expression) converted to `PropertySelector<T>` or
  `PropertySelector`: an assignment, an argument, a return value. Text built at run time, such as a client's input, is
  checked only when it's parsed.
- **`PropertySelector<T>`:** syntax, the properties in the member paths before the first function or operator, and
  function names. In `"Customer.Address.City"` and `"Lines|Sum(Quantity)"` the paths are checked; after `First()` the
  type depends on the function, so `"Lines|First()|Product"` is checked up to `First()`.
- **`PropertySelector`:** syntax and function names. It has no root type, so properties are checked when it's
  converted, as at run time.
- **`SelectorPolicy.Parse<T>` and `Parse<T, TResult>`:** syntax only. A policy can add members (`WithMembers`) and functions
  (`WithFunctions`), which the analyzer can't see.

Properties are looked up as the library does: public instance properties, by exact name, on the type and its base
types; a name not found on a collection is read on its element (`"Lines.Quantity"`); `Nullable<T>` is looked through.
An open type parameter (`PropertySelector<T>` inside a generic method) isn't checked.

## Your own functions

The analyzer knows the built-in functions, and two kinds of your own:

- **Declared with `[SelectorToken]`**, the attribute `SelectorRegistry.RegisterAssembly` looks for, on a class in the
  project or in a library it references. Nothing to configure: `[SelectorToken("Clamp")]` makes `Clamp()` known.
- **Listed in `.editorconfig`**, for functions registered any other way (`SelectorRegistry.Register`,
  `SelectorFunction.Define`, a policy's `WithFunctions`). Names are case-sensitive, separated by commas, semicolons or
  spaces:

  ```ini
  [*.cs]
  propertyselectors.functions = Discount, Margin
  ```

A known function is never reported. Any other function is reported by how likely it is to be a typo:

- **PSEL003, a warning,** when a known function differs from it only by case or by up to two characters: `Summ`,
  `sum`, `Clmap`. These are almost always typos, so they show in the build and fail it under `TreatWarningsAsErrors`.
- **PSEL004, a suggestion,** otherwise: `Discount`, `Shipping`. Most likely a function registered at run time, so it shows
  only in the editor, never in the build.

So a function of yours the analyzer can't see doesn't break the build by default. If its name happens to be close to a
built-in one (your own `Rounds`, next to `Round`), it's a PSEL003 warning: declare or list it.

Each rule can be set in `.editorconfig`. For the strictest check, make every unknown function a warning; to keep
typos from failing a build that treats warnings as errors, lower PSEL003:

```ini
[*.cs]
dotnet_diagnostic.PSEL004.severity = warning
dotnet_diagnostic.PSEL003.severity = suggestion
```

`<WarningsNotAsErrors>PSEL003</WarningsNotAsErrors>` in the project keeps PSEL003 a warning when warnings are errors.

## What it doesn't catch

The analyzer reports an error only for text the library rejects whatever the policy or the registered functions, so
an error at compile time is always an error at run time. It doesn't check:

- arguments of functions (`Round("x")`) or their types;
- properties inside function arguments or arithmetic (`Lines|Sum(Quantty)`, `Totl * 2`);
- members a policy hides, and the [limits](../reference/errors-and-limits.md).

These are still reported when the text is parsed.
