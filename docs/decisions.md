# Decision log

Short records of architecture decisions. Add new entries at the bottom; never rewrite old ones.
Supersede them with a new entry instead.

Decisions 001 to 159 were made in the shared repository `steverzag/steverzag-dotnet-querying`, before the split into `steverzag/property-selectors` and
`steverzag/query-shaper` (039, 2026-12-18). Both repositories keep the numbers; a decision that concerns only the other product is a
one-line stub that links to it there. New decisions go on from 160, as `PS-160`, `PS-161`, and so on.

---

### 001: PropertySelectors has zero external dependencies
**Status:** accepted
**Why:** it is the foundation library. Any dependency it takes is forced on every consumer and on DataWorker.

### 002: DataWorker depends on PropertySelectors, never the reverse
**Status:** accepted
**Why:** this keeps the selector language reusable outside of data fetching (mapping, reporting, UI metadata).

### 003: Function dispatch through an attribute-based `SelectorRegistry` (2026-07-19)
**Status:** accepted
**Context:** string → selector resolution used hardcoded switches in the implicit operators.
**Decision:** each function selector carries `[SelectorToken(...)]` and is discovered by assembly scan.
External assemblies call `RegisterAssembly`. Instantiation uses compiled factory delegates cached per closed type.
`[ModuleInitializer]` registration was evaluated and dropped.
**Not covered:** arithmetic, value literals and plain paths keep hardcoded dispatch on purpose. They work on
different axes (structural grammar, ordered fallbacks, terminal default).
**Future:** a source generator is the eventual answer for trimming/AOT.

### 004: The repository is a lab, and libraries are carved out of it
**Status:** accepted (2026-11-22)
**Decision:** `Data/`, the sandbox app and benchmarks stay here and are never packed. Library code moves to
`src/` (roadmap Phase 1).

### 005: Package naming uses the author prefix `Steverzag.` (2026-11-22)
**Status:** accepted
**Context:** the two libraries are separate products. A shared product prefix (e.g. `Refinery.Selectors` /
`Refinery.Query`) would wrongly present them as one product family.
**Decision:** use the author prefix `Steverzag.`, following the NuGet convention that package ID = assembly name = root namespace:
- `Steverzag.PropertySelectors`
- `Steverzag.QueryShaper`, with integrations as suffixes, e.g. `Steverzag.QueryShaper.EntityFrameworkCore`

**Follow-ups:**
- ~~Choose the query product name~~: **QueryShaper** (2026-11-22).
- ~~Decide the prefix casing~~: **PascalCase, `Steverzag.`** (2026-11-22).
- Check that the IDs are available on nuget.org.
- Request ID-prefix reservation once the first package is published.

**Casing:** NuGet IDs are case-insensitive, but the first publish fixes how the ID is displayed. The .NET namespace
convention is PascalCase (`Steverzag.PropertySelectors`). Lowercase `steverzag.` matches the GitHub handle but
breaks that convention, which is why PascalCase was chosen.
**Revisit:** a product may move to a standalone brand at 1.0 if it outgrows the prefix (deprecate the old ID and
point it to the new one).

### 006: EF Core lives in a separate add-on package (2026-11-22)
A query-shaper decision: see [its record](https://github.com/steverzag/query-shaper/blob/main/docs/decisions.md).

### 007: Filter nodes combine strictly left to right, with no precedence (2026-11-22)
A query-shaper decision: see [its record](https://github.com/steverzag/query-shaper/blob/main/docs/decisions.md).

### 008: How filter values are interpreted (2026-11-22)
A query-shaper decision: see [its record](https://github.com/steverzag/query-shaper/blob/main/docs/decisions.md).

### 009: Invalid requests are rejected up front, not silently reinterpreted (2026-11-22)
A query-shaper decision: see [its record](https://github.com/steverzag/query-shaper/blob/main/docs/decisions.md).

### 010: Mapper and base search fail at configuration time, not silently at query time (2026-11-22)
A query-shaper decision: see [its record](https://github.com/steverzag/query-shaper/blob/main/docs/decisions.md).

### 011: A filter node is either a condition or a group (2026-11-23)
A query-shaper decision: see [its record](https://github.com/steverzag/query-shaper/blob/main/docs/decisions.md).

### 012: A page is a read-only list (2026-11-23)
A query-shaper decision: see [its record](https://github.com/steverzag/query-shaper/blob/main/docs/decisions.md).

### 013: Single filter values follow the same rules as lists (2026-11-23)
A query-shaper decision: see [its record](https://github.com/steverzag/query-shaper/blob/main/docs/decisions.md).

### 014: Min, Max and Avg are nullable, so an empty collection gives null (2026-11-24)
**Status:** accepted; implemented (2026-11-24)
**Context:** over a collection of non-nullable values, `AGGR_MIN`, `AGGR_MAX` and `AGGR_AVG` declared a non-nullable
type (`int`, `double`). An empty collection broke that in two ways. In memory, `Enumerable.Min/Max/Average` threw
"Sequence contains no elements". In SQL the aggregate is `NULL`, so mapping it into an `int` property registered fine
and then failed when EF materialized the row ("Nullable object must have a value"). `ApplySelect` and ordering already
worked, because they box the value or let SQL sort `NULL`.
**Decision:** lift a non-nullable value element to its nullable form before aggregating
(`x.Select(e => (int?)e).Max()`) and declare the nullable result type: `int` → `int?`, `DateTime` → `DateTime?`,
`AVG` of `int` → `double?`. An empty collection gives `null` in memory and in SQL. `AGGR_SUM` is unchanged: an
empty sum is 0 in memory, and EF Core wraps `SUM` in `COALESCE(…, 0)`. Reference elements (`string`) are unchanged;
their `Min`/`Max` already return `null`.
Rejected: turning an empty collection into `default(T)` (0 stars for a product with no reviews) is the kind of silent
reinterpretation that 009 and 013 removed.
**Consequence:** a breaking change in declared types. Code that reads these aggregates as non-nullable must use the
nullable type. Mapping rule 010.9 now rejects `MIN`/`MAX`/`AVG` into a non-nullable destination at registration,
instead of failing on the first row with an empty collection. Arithmetic on them stays nullable
(`Numbers|$FN_AGGR_MAX + 1` is `int?`).

### 015: `$FN_COALESCE` is a variadic function whose piped value is the first operand (2026-11-24)
**Status:** accepted; implemented (2026-11-24)
**Context:** since 014, `MIN`, `MAX` and `AVG` are nullable, so mapping `Reviews.Stars|$FN_AGGR_MAX` into an `int`
property is rejected at registration (010.9). The selector language had no way to say "or 0 if empty", so the only
workaround was an `int?` destination coalesced after the query. The same need shows up outside aggregates: "the last
update, or the creation date if there was none".
**Decision:**
1. **One token, `$FN_COALESCE`, written in the dependent form.** The piped value is the first operand, and the
   arguments are the fallbacks in order: `a|$FN_COALESCE(b, c, 0)` means `a ?? b ?? c ?? 0`.
   - `Reviews.Stars|$FN_AGGR_MAX|$FN_COALESCE(0)` → `p.Reviews.Select(r => (int?)r.Stars).Max() ?? 0`, declared `int`.
   - `LastUpdated|$FN_COALESCE(Created)` → `p.LastUpdated ?? p.Created`.
2. **Every argument is a selector.** A default is just a value selector (`0`, `"n/a"`, `$VAL_DATETIME:…`), and a
   fallback can be a property, a chain or a nested function. Arguments are resolved against the scope root, like the
   arguments of the instance string functions (`STR_CONTAINS`).
3. **Nullability.** Every operand except the last must be able to be null (`Nullable<>` or a reference type).
   Otherwise the selector is rejected, because the operands after it can never be reached. This includes a
   non-nullable piped value: `Quantity|$FN_COALESCE(0)` on an `int` is an error, not a no-op. C# rejects the same thing
   (CS0019), and a silent no-op would hide a wrong assumption about the field.
4. **Result type.** The underlying types are unified the way C#'s `??` does it. Numbers widen with
   `GetWiderNumericType` (`int? ?? long` → `long`, `decimal? ?? 0` → `decimal`). Other types must match exactly
   (`DateTime?` with `DateTime`, `string` with `string`). Anything else is rejected. The result is nullable if, and only
   if, the last operand is nullable, so `a ?? b` with both nullable stays nullable and 010.9 still rejects it into a
   non-nullable destination.
5. **Expression shape.** A right fold, `Coalesce(o0, Coalesce(o1, … on))`, with each operand converted to the unified
   type first. EF translates it to `COALESCE(a, COALESCE(b, 0))`, and in memory it short-circuits the same way.
6. **Collections are rejected** as operands (`Phones.Number|$FN_COALESCE(…)`): coalescing a sequence has no meaning.
7. **Delivery: literal defaults first, typed arguments later.** Function arguments are parsed as non-generic
   selectors, so a property fallback has no type until the expression is built. With a literal last operand (the
   main case) the declared type is exact when the selector is parsed. With a property fallback the declared type
   (`Type`) is `null` until the expression is built, except for a reference-type subject such as `string`, whose
   type can't change. 010.9 is unaffected, because the mapper checks the built expression's type. What the
   limitation does block is chaining a function after a value-type coalesce with a property fallback, in the generic
   form. Typed arguments (the root type passed down to argument parsing) are a separate roadmap item, shared with
   type-aware overload resolution.

**Considered:**
- **The static form, `$FN_COALESCE(a, b, 0)`.** It reads like SQL, but the dependent form is enough: it covers every
  case (each argument is a full selector, so `$FN_MATH_MAX(A|$FN_COALESCE(0), B)` works). It also fits the pipe, so a
  default goes after an aggregate without wrapping it in parentheses, and the subject's type comes from the chain.
  Allowing the static form at the head, as sugar for the same rule, is left open: it makes the token depend on its
  position, and the language has no consistent rule yet for when a function takes its subject from the pipe or from
  an argument (see 016).
- **A mapper-only `ForMember(…, defaultValue: 0)`.** Simpler, but it only helps mapping, not filters, ordering or
  `ApplySelect`.

**Consequence:** the caller writes the default explicitly, which fits 009, 013 and 014: they removed *silent*
defaults, not explicit ones. 010.9 accepts `…|$FN_COALESCE(0)` into a non-nullable destination. The function works
anywhere a selector does. It is the first variadic function: one overload for any count ≥ 1, instead of listing each
count by hand as `STR_CONCAT` does.

### 016: When a function takes its subject from the pipe or from an argument (2026-11-24)
**Status:** accepted and implemented (2026-11-24), as proposed below except §7 (revised) and §10 (deferred)
**Context:** a function can get the value it operates on in two ways:
- **Dependent:** the subject is the piped value, and the arguments are the extra inputs.
  `Name|$FN_STR_CONTAINS("x")` → `p.Name.Contains("x")`. The arguments are resolved against the scope root
  (`FindRootParameter`).
- **Static:** the subject is one of the arguments, and the function is usually the head of its chain.
  `$FN_MATH_ROUND(Price, 2)` → `Math.Round(p.Price, 2)`. The arguments are resolved against the target, which is the
  root when the function is the head of the chain.

There is no written rule for which a function uses. The functions as they stand:

| Form | Functions |
|---|---|
| Dependent | aggregation (`AGGR_*`), element (`ELM_*`), ordering (`ORDER_*`, `THEN_ORDER_*`), `STR_LENGTH`, `TOUPPER`, `TOLOWER`, `TRIM`, `TRIMSTART`, `TRIMEND`, `SUBSTRING`, `INDEXOF`, `REPLACE`, `CONTAINS`, `STARTSWITH`, `ENDSWITH`, and `COALESCE` (015) |
| Static | every `MATH_*`, `STR_CONCAT`, `STR_JOIN`, `STR_COMPARE`, `STR_ISNULLOREMPTY`, `STR_ISNULLORWHITESPACE`, `DT_ADD*` |
| No subject | `DT_NOW`, `DT_UTCNOW`, `DT_TODAY` |

The pattern behind it is "follow the shape of the .NET call": instance and extension methods are dependent, and
static methods are static. `DT_ADD*` breaks that pattern: `DateTime.AddDays` is an instance method, but
`$FN_DT_ADDDAYS(Created, 3)` takes its subject as an argument, while `Name|$FN_STR_TRIM` doesn't. A caller can't
predict the form from the function's name, and `Price|$FN_MATH_ROUND` and `Created|$FN_DT_ADDDAYS(3)` look valid but
are not supported.
**To decide:**
1. **The criterion.** Options: (a) follow .NET (then `DT_ADD*` becomes dependent); (b) follow the language's own
   rule: anything with a single natural subject is dependent, and only functions whose operands are symmetric are
   static (`CONCAT`, `MATH_MAX`, `MATH_POW`, `STR_COMPARE`); (c) support both forms for every function, with the rule
   from 015: in the dependent form the piped value is the first argument (`Price|$FN_MATH_ROUND(2)` ≡
   `$FN_MATH_ROUND(Price, 2)`).
2. **If both forms are allowed, how the parser tells them apart.** At the head of a chain the target is the root
   parameter, which must not become an operand. The selector needs to know whether it is the head; today it can't.
3. **Typing.** In the dependent form the subject's type comes from the chain, but the arguments' types are unknown
   when they're parsed. At the head of the chain the root type is known, so the arguments could be typed. Whatever
   is chosen should fit typed arguments and type-aware overload resolution.
4. **Migration.** Which existing functions change form, and whether the old form is kept as an alias until the
   grammar is frozen.

**Decision (proposed and accepted 2026-11-24):** option (c) in one direction only. Every function that has a subject accepts the piped
form. The static form stays where it exists today and is not added anywhere else.
1. **The rule: the piped value is the first argument.** This is 015's rule applied to every function.
   `Price|$FN_MATH_ROUND(2)` ≡ `$FN_MATH_ROUND(Price, 2)`, and `Created|$FN_DT_ADDDAYS(3)` ≡
   `$FN_DT_ADDDAYS(Created, 3)`. A caller who knows the static form knows the piped one: take the first argument
   out and put it in front of `|`. The two forms build the same expression.
2. **Which functions gain the piped form:** every function in the static row of the table that has a subject: all of
   `MATH_*`, `STR_CONCAT`, `STR_COMPARE`, `STR_ISNULLOREMPTY`, `STR_ISNULLORWHITESPACE` and `DT_ADD*`. Symmetric
   functions are included, even though they have no natural subject, because the rule is mechanical and needs no
   exceptions: `A|$FN_MATH_MAX(B)` is `Math.Max(A, B)`, and `First|$FN_STR_CONCAT(" ", Last)` is
   `string.Concat(First, " ", Last)`.
3. **Which functions reject the piped form:**
   - functions with no subject: `DT_NOW`, `DT_UTCNOW`, `DT_TODAY`;
   - the literal constructors `DT_DATETIME`, `DT_DATEONLY`, `DT_TIMEONLY` (017.5), whose argument must be a string
     literal;
   - `STR_JOIN`. Its first argument is the separator, so the mechanical rule would make `Tags|$FN_STR_JOIN(", ")`
     mean `string.Join(Tags, ", ")`. Rejected, not reordered: a special case would break the "take the first
     argument out" reading.

   The error says the function takes no piped value and shows its static form.
   - *Implemented as (2026-11-24):* the `[SelectorToken]` attribute declares each function's piped form with a
     `PipedForm` enum: `Target` (the default, the dependent functions), `FirstArgument` (§2) or `Rejected` (§3), plus
     an optional `PipedHint` sentence for the rejection message. External selectors default to `Target`, which is
     the behaviour they had before 016.
4. **Dependent functions do not gain a static form.** `$FN_STR_TRIM(Name)` stays invalid. At the head of a chain a
   dependent function takes the root as its subject, and QueryShaper relies on that (grouped `ApplySelect` writes
   `$FN_AGGR_COUNT` to count the group). With a static form as well, the head would be ambiguous for overloaded
   functions: on a `string` root, `$FN_STR_SUBSTRING(1, 2)` could be `root.Substring(1, 2)` or a subject `1` with
   start `2`. Telling them apart needs typed arguments and type-aware overload resolution. This direction can be
   reconsidered once both exist. The grammar freeze doesn't need it, because adding a form later breaks nothing.
5. **Arguments resolve against the scope root in both forms.** In the piped form only the subject comes from the
   pipe. The other arguments resolve the way a dependent function's arguments do (`FindRootParameter`):
   `Details|$FN_MATH_ROUND(Precision)` reads `p.Precision`, not `p.Details.Precision`. Today a static function chained
   after a `|` resolves its arguments against the piped value (`ExpressionUtils.CreateMemberAccess(target, …)`). No
   test covers that, and it disagrees with every dependent function, so it changes.
6. **How the parser tells the forms apart.** By position, not by argument count: a function that is not the first
   part of its chain is piped. The chain loops in both implicit operators already know this (`result is null`), and
   they pass it through `TryResolveGeneric`/`TryResolveNonGeneric`. A piped function gets a placeholder that stands
   for the piped value as argument 0, so the existing overloads match unchanged.
7. **Arguments are resolved by one shared helper, `ExpressionUtils.ResolveArgument`** (revised 2026-11-24 while
   implementing). The placeholder becomes the piped value, and every other argument resolves against the scope root
   recovered from the target with `FindRootParameter`, the way dependent functions already do it. The overload
   signature (`Func<Expression, Expression>`) is unchanged, and so are the function files. The static helpers resolve
   their arguments in only 8 places, all in the math, date and string `Implementations.cs`.
   - *Originally proposed:* a new overload signature that receives the piped value and the root separately, a
     one-line change in each of the 61 function files. Dropped because the helper does the same with 8 edits and no
     mutable state.
   - *Also rejected:* capturing the piped value in the base class for each build. It puts mutable state in records
     that may be cached and shared.
   - *Limit, shared with dependent functions:* the root is recovered from the target, so it is lost when the target
     doesn't come from a parameter. In `$FN_DT_NOW|$FN_DT_ADDDAYS(Days)`, `Days` is looked up on `DateTime`.
     Passing the real root down through `PropertyAccess` would fix both kinds, but it is a larger change.
8. **Typing.** In the generic form the subject's type is the piped type (`currentIterationType`), which is known when
   the selector is parsed. So `Created|$FN_DT_ADDDAYS(3)` declares its real type (`DateOnly`, `DateTimeOffset`)
   right away. The static form still waits on typed arguments for that.
9. **`ToString()` writes the form that was parsed.** Both forms are canonical, and the text round-trips as written.
   Normalizing to one form would rewrite what a caller saved, for no gain.
10. **The metadata tree** shows the piped form on every function that accepts it, so a UI can offer
    `Price → Round` the same way it offers `Name → Trim`.
    - *Deferred (2026-11-24):* the metadata tree lists only properties, not functions, so there is nothing yet to
      add the piped form to. Moved to the Phase 4 item "Function metadata for UIs", which includes it.
    - *Done (2026-11-26, decision 035):* the piped form comes from `FunctionCatalog.After(type)`, not from the tree.
11. **The new date functions follow the same rule.** The parts (`DT_YEAR` …) and truncations (`DT_DATE` …) have
    one natural subject, so they are written piped first, `Created|$FN_DT_YEAR`, with the static form
    `$FN_DT_YEAR(Created)` as well, matching `DT_ADD*`. Two-date differences are symmetric, like `MATH_MAX`.

**Considered:**
- **(a) Follow .NET.** It's predictable for .NET developers, but `DT_ADD*` would have to move to the dependent form,
  breaking `$FN_DT_ADDDAYS(Created, 3)`. And `Math.Round` stays static, so `Price|$FN_MATH_ROUND` would still fail.
  The caller still needs to know where each .NET method lives.
- **(b) Dependent for anything with one natural subject.** It reads best, but it moves most of `MATH_*` and
  `DT_ADD*` to a new form, and "natural subject" is a judgement call the caller has to share (`MATH_POW`? `MATH_LOG`
  with a base?).
- **(c) in both directions.** It gives the most freedom, but it needs typed arguments to resolve the head ambiguity
  (§4), so the grammar freeze would wait on that work. It can be added later without breaking anything.

**Consequence:** a caller can write every function with a subject left to right: `Price|$FN_MATH_ROUND(2)`,
`Created|$FN_DT_ADDDAYS(3)`, `Reviews.Stars|$FN_AGGR_MAX|$FN_COALESCE(0)`. Nothing that parses today stops parsing,
except a static function chained after a `|` that relied on resolving its arguments against the piped value (§5),
which no test covers. Work: the piped flag through the registry, the placeholder argument, a shared argument
resolver in the static helpers (§7), `ToString()` and the metadata tree, and tests for each function in both forms,
generic and non-generic. It does not depend on typed function arguments.

### 017: Literals are written plainly; `$VAL_*:` specifiers are removed (2026-11-24)
**Status:** accepted; implemented (2026-11-24)
**Context:** a literal can be written in two ways. The original form is a specifier, `$VAL_INT:5` or
`$VAL_DATETIME:2024-01-01T00:00:00`. Bare literals (`5`, `1.5`, `true`, `"text"`) came later, and the two now coexist.
Fixing `ToString()` (Phase 3) showed what the specifier form costs:
- **Its value has no end marker.** Everything after `$VAL_X:` belongs to the literal, so `$VAL_INT:10 - A` is read
  as the int `10 - A`, and `-(A - $VAL_INT:10) / 2` fails the same way. As a function argument it can't contain a
  comma or parentheses. Every place that scans structure (the pre-scan, the argument splitter, the arithmetic
  tokenizer) would need its own rule for where the value ends.
- **Two forms with different rules.** `$VAL_` values are read with the invariant culture, while bare numbers are read
  with the current culture. So `A * 1.5` means `A * 15` on a machine set to es-ES, but `A * $VAL_DOUBLE:1.5` doesn't.

Nothing outside PropertySelectors uses the specifiers (QueryShaper and the metadata tree don't), and nothing has
shipped, so removing them costs only work, not compatibility.

Specifiers really give only two things: an explicit type, and a value that may hold any character. Everything else is
better done by bare literals, except dates and times. They can't be written bare: `2024-01-01` reads as subtraction,
and a date-time and a date-only value would look the same.

**Decision:**
1. **Numbers are bare and read with the invariant culture.** An integer is `int` if it fits and `long` otherwise, as
   in C#. A number with a `.` or an exponent is `double`. Suffixes pick other types: `L` for `long`, `m` for
   `decimal`. `long` and `decimal` literals are new.
2. **A minus sign directly in front of a number is part of the literal** wherever a unary minus could stand:
   `A * -2` holds the int `-2`. Today it becomes a negation, which is typed `double` like all arithmetic. A minus
   before anything else (`-A`, `-(A + B)`) is still negation.
3. **Booleans are `true` and `false`.** Parsing stays case-insensitive, as today. `ToString()` writes lowercase.
4. **Strings are quoted, and a `"` inside is doubled**: `"say ""hi"""` is `say "hi"`. The scanners that skip quoted
   text need no change: a doubled quote closes the literal and reopens it at once, so the characters inside stay
   skipped. Only the literal's value has to turn `""` into `"`.
5. **Dates and times are constructor functions taking one quoted string**: `$FN_DT_DATETIME("2024-01-01T08:30:00")`,
   `$FN_DT_DATEONLY("2024-01-01")` and `$FN_DT_TIMEONLY("08:30")`. They are named after the .NET types, not
   `DT_DATE`/`DT_TIME`, so that those names stay free for the parts of a date (§9: `DT_DATE` as `DateTime.Date`). The
   string is read with the invariant culture, and a date-time keeps its kind (`DateTimeStyles.RoundtripKind`: a
   trailing `Z` stays UTC instead of being converted to local time). The argument must be a string literal, and it is
   checked when the selector is parsed, so a bad date fails then and not when the expression is built. The result is
   a constant, like any other literal.
6. **`$VAL_*:` is removed, with no alias.** That means `ValueStart`, `ValuePrefix`, the seven value specifiers, and
   the code paths that treat a `$VAL_` value as opaque. `SpecifierStart` and the non-generic parser's unused specifier
   branch go too, which settles D5.
7. **`ToString()` writes these forms** (§1–5). Every literal then reparses wherever it stands, which closes the
   round-trip gap that the `ToString()` fix left open for doubles and dates.
8. **The library formats literals for callers.** A public helper (name to be chosen, e.g.
   `SelectorLiteral.Format(object)`) turns a .NET value into its literal text, so .NET code that builds selectors never
   writes quoting or date formatting by hand. `ToString()` uses the same code.
9. **Dates and times are a function family, and the goal is a broad catalog.** The three constructors are the first
   step. The family should end up covering most of what callers do with dates in .NET, under the `DT_` prefix:
   - **Construct:** `DT_DATETIME`, `DT_DATEONLY`, `DT_TIMEONLY` (this decision).
   - **Current time:** `DT_NOW`, `DT_UTCNOW`, `DT_TODAY` (they exist).
   - **Add:** `DT_ADDYEARS` … `DT_ADDMILLISECONDS` (they exist; their form, piped or static, waits for 016).
   - **Parts:** `DT_YEAR`, `DT_MONTH`, `DT_DAY`, `DT_HOUR`, `DT_MINUTE`, `DT_SECOND`, `DT_MILLISECOND`,
     `DT_DAYOFWEEK`, `DT_DAYOFYEAR`.
   - **Truncate and convert:** `DT_DATE` (`DateTime.Date`), `DT_TIMEOFDAY`, `DT_TODATEONLY`, `DT_TOTIMEONLY`.
   - **Differences:** days, hours and so on between two dates.

   Each function should work on `DateTime`, `DateOnly` and `TimeOnly` wherever .NET has the member, and must
   translate to SQL. Differences need care: the core can't reference EF Core (006), and providers translate
   `(a - b).TotalDays` differently. The list is a target, not a contract, and it grows on the roadmap.

**Considered:**
- **Keep `$VAL_` and give its value an end** (stop at the operand's boundary). Rejected: each new context, such as
  arguments, arithmetic or a future grammar feature, would need the boundary defined again. That is the class of bug
  this decision removes.
- **Keep `$VAL_` for code that generates selectors.** The argument for it: a client that builds selector text from a
  value, such as a grid whose date picker writes `"$VAL_DATETIME:" + date.toISOString()`, only joins two strings. It
  needs no escaping and no knowledge of the grammar. Rejected, for three reasons:
  - **The ease is only apparent.** Because the value has no end, the generated text breaks as soon as it is not the
    last token: inside arithmetic, or as an argument containing a comma or parenthesis. A generator has to know those
    rules anyway.
  - **Generating the new forms is just as easy.** A date is `'$FN_DT_DATETIME("' + iso + '")'`, and an ISO date never
    contains a quote. A string needs one rule (double every `"`), and .NET callers get §8.
  - **Values typed by end users don't belong in selector text.** A selector names *what* to read (fields, functions,
    the occasional fixed constant). The values users type, such as a search term or a filter bound, travel as
    QueryShaper filter values (`SearchValue`), which are never parsed as grammar. Building selector text from user
    input is an injection risk under any literal syntax. The Phase 4 security note should say so.
- **A prefix on the quote** (`d"2024-01-01"`, `t"08:30"`). It's shorter, but it is new grammar for the tokenizer and
  the metadata tree. Constructor functions reuse the registry, argument parsing and metadata that already exist.
- **Escaping with `\"`.** Rejected: it brings backslash rules (`\\`, and what `\n` means), and the scanners would have
  to track escapes. Doubling needs neither.

**Consequence:** a breaking change in the selector grammar, made before any release. Selectors using `$VAL_` must be
rewritten (`$VAL_INT:5` → `5`, `$VAL_STR:x` → `"x"`, `$VAL_DATETIME:…` → `$FN_DT_DATETIME("…")`,
`$VAL_DATE:…` → `$FN_DT_DATEONLY("…")`, `$VAL_TIME:…` → `$FN_DT_TIMEONLY("…")`). A bare number now
means the same on every machine. The tests that pin `$VAL_` forms (mainly `ValueSelectorTests`, `SelectorDefaultsTests`
and `DateSelectorTests`) are rewritten to the new forms.

### 018: Function arguments are typed when the selector is parsed (2026-11-25)
**Status:** accepted; implemented (2026-11-25)
**Context:** every function argument was parsed in the non-generic form (`TryGetParameters` cast each one to
`PropertySelector`), so in the generic form a property argument had no type until the expression was built. Effects:
`$FN_DT_ADDDAYS(Day, 3)` declared `DateTime` while building `DateOnly` (and `DateTimeOffset` on a `DateTimeOffset`);
`COALESCE` with a property fallback declared `null`, so a function chained after it failed in the generic form;
`MATH_MAX`/`MATH_MIN` with a property argument declared `null`. It also blocks type-aware overload resolution and
function metadata (Phase 4). Arguments don't all resolve against the same type: most functions resolve them against
the scope root (`ExpressionUtils.ResolveArgument`), while the ordering functions resolve them against the element of
their target inside a lambda.

**Decision:**
1. **In the generic form, arguments are parsed in the generic form against their scope type.** The registry parses
   each argument as `PropertySelector<TScope>` through a delegate cached per scope type. Nested arguments,
   arithmetic and literals inside an argument are typed by the same code that types the rest of the generic form.
2. **Each function declares its argument scope** on `[SelectorToken]`: `Arguments = ArgumentScope.Root` (the
   default) or `ArgumentScope.TargetElement` (the four ordering functions). The scope root is the generic form's
   `T`, which `TryResolveGeneric` now receives next to the piped type. Inside an ordering argument the element
   becomes the root for anything nested in it. If the target of a `TargetElement` function isn't a collection, its
   arguments are parsed untyped, as before.
3. **The non-generic form is unchanged.** It has no root type, so its property arguments stay untyped until the
   expression is built. `ToGeneric<T>()` reparses the text and types them.
4. **Errors move earlier in the generic form.** An unknown property inside an argument fails when the selector is
   parsed (`InvalidOperationException`, "Property 'X' was not found on type 'T'"), like the head of a generic chain
   already did. A coalesce mismatch with a property fallback is also rejected then.
5. **Structural errors come first.** If typing an argument fails, the function is still built from the untyped
   argument, so the argument-count and piped-form checks run and report their own messages. Only if the function is
   valid is the argument error rethrown. Without this, `Inner|$FN_MATH_MAX(A, 1)` would report that `A` isn't on the
   root, which hides the real mistake (the subject repeated as an argument).
6. **No guessed types.** `DT_ADD*` declared `Parameters[0].Type ?? typeof(DateTime)`. It now declares the
   subject's type or `null`, so the declared type is never wrong.
7. **Type-aware overload resolution is a separate step.** Overloads still match by argument count. Typed arguments
   are its prerequisite.

**Considered:**
- **Probe-building** each argument against `Expression.Parameter(scopeType)` and reading `.Type`. It's exact by
  construction and a small change, but it builds expression trees while parsing, and stores the type next to the
  argument instead of in it, so the argument is still an untyped selector.
- **A separate type-inference pass.** It doesn't build anything, but it duplicates the builder's rules, and that
  drift has already caused three bugs in Phase 3 (aggregates, math, arithmetic).
- **Leaving arguments untyped** and only removing the `DateTime` guess. Fixes one bug and blocks the rest.

**Consequence:** in the generic form every built-in function declares the type it builds, in both the piped and
static forms (tests check declared = built for each). `ElementAt` reads its index through an `IIntegerLiteralSelector`
interface, because the literal is now the generic record. External selectors default to `ArgumentScope.Root`, which
matches `ResolveArgument`. A selector that resolves arguments elsewhere must declare its scope, or its arguments are
typed against the wrong type and may be rejected when parsed.

### 019: Function overloads are declared in signature tables and resolved by type (2026-11-25)
**Status:** accepted; implemented (2026-11-25)
**Context:** each function built only the overload for the argument count it was given (`InitializeOverloads`
branched on `Parameters.Count`), and every parameter was declared as `typeof(PropertySelector)`. So nothing could
list a function's overloads (Phase 4 metadata), type errors surfaced only at build time from helper-specific checks,
and two overloads with the same count couldn't coexist. That last point is needed for a static form of the dependent
functions (016.4), a `DT_ADD` taking a `TimeSpan`, date differences, and possibly `STR_CONTAINS(char)`. No built-in
function has same-count overloads yet. Each function also computed its declared type by hand, separately from what it
builds, and that drift had already caused several bugs.

**Decision:**
1. **Each function declares all its overloads up front** in a static table of `FunctionSignature`s, shared by the
   generic and non-generic records. A signature has parameter constraints, an optional `Target` constraint (for
   functions that work on the piped value), an optional variadic `Rest`, a result-type rule
   `(targetType, argumentTypes) → Type?`, and `Bind`, which turns the arguments into the behaviour. `Bind` runs when
   the overload is resolved, so it can also validate (the date literals parse their text there).
2. **Constraints are kinds, not exact types:** `Any`, `Numeric`, `Integer`, `String`, `Bool`, `DateLike`,
   `Collection`, `Of(type)`, and the literal-only `StringLiteral` and `IntegerLiteral`. A nullable type matches like
   its underlying type.
3. **Resolution:** by count first (no match → `ArgumentException`, now saying which counts are accepted), then by
   constraints (no match → `InvalidOperationException` naming the argument, its type and what was expected). If one
   candidate is left, it wins. Otherwise the C#-like rule applies: for each argument, an exact match beats an implicit
   one (a C# implicit numeric conversion, or membership of a kind), which beats `Any`. The candidate that is no worse
   anywhere and better somewhere wins. A remaining tie is an `InvalidOperationException` that names the candidates,
   never "first declared wins".
4. **When it runs:** when the selector is parsed if the known types settle it; otherwise, when the expression is
   built, from the built argument types (the non-generic form, with candidates that constrain an untyped argument
   differently). An unknown type doesn't defer resolution where every candidate has the same constraint.
5. **The declared type comes from the table's result rule**, so it can't drift from the behaviour. The per-function
   `SelectorType` and `InitSelectorTypeToApply` overrides are gone.
6. **The build-time checks in the `Implementations` helpers stay** as a backstop until the tables are trusted, and
   for the non-generic form.
7. **Functions without a table keep count matching.** `InitializeOverloads` is now virtual with an empty default, so
   external selectors written for the old model still work. *Superseded by 034 (2026-11-26): every function declares a
   table, and the count-matching model is removed.*

**Considered:**
- **Constraints on the existing count-based overloads.** A smaller change per file, but it keeps the duplicated
  generic/non-generic overload code and the hand-written declared types.
- **Binding against .NET method groups** (`Math.Round`, `string.Substring`) with a binder. The smallest change for the
  math, string and date functions, but it doesn't cover LINQ, the aggregates, `COALESCE` or custom functions. It also
  works against deliberate deviations from .NET (decimals go through `double` because SQLite can't translate them).
- **Deferring** until the first same-count overload is needed. Nothing breaks today, but the Phase 4 metadata and the
  016.4 static form both wait on it.

**Consequence:** in the generic form, type errors are reported when the selector is parsed, with messages that name
the argument, the piped value or the target. Every built-in function's declared type is its built type. Writing the
tables found three more declared-type bugs: ordering (`IOrderedQueryable` vs `IOrderedEnumerable`), generic
`ElementAt` (the collection type instead of the element), and `DT_ADD*` on a nullable subject. A custom function
declares a table by overriding `Signatures`. The tables are the input for the function metadata (Phase 4).

### 020: `AGGR_COUNTDISTINCT` counts distinct non-null values; `SyntheticFunction` is removed (2026-11-25)
**Status:** accepted; implemented (2026-11-25)
**Context:** `$FN_AGGR_COUNTDISTINCT` was declared in `SelectorDefaults` with no selector behind it. The natural
expression, `x.Distinct().Count()`, counts `null` as one value. EF Core translates it in two ways. Over a group it
emits `COUNT(DISTINCT x)`, which skips `NULL`, so the same selector gave 2 in memory and 1 on SQLite for
`[null, 200]`. Over a navigation it runs a `DISTINCT` subquery. `SyntheticFunction` was an empty internal record that
nothing used, in the misspelt `SyntheticFuncions` folder.
**Decision:** `AGGR_COUNTDISTINCT` takes no arguments, applies to a collection, returns `int`, and counts **distinct
non-null values**, like SQL's `COUNT(DISTINCT x)`. When the element type can be null it builds
`x.Where(e => e != null).Distinct().Count()`. For other element types it builds `x.Distinct().Count()`. Distinct
values on a projection are written with the projection (`Reviews.Stars|$FN_AGGR_COUNTDISTINCT`), so there is no form
that takes a selector argument. `SyntheticFunction` and its folder are deleted for now, because the stub had no design
behind it. The feature itself is wanted: synthetic (composed) functions are planned for later, and the open questions
are listed in the roadmap (Phase 6, "Synthetic functions"). The stub can be recovered from `f98d935`.
Rejected: keeping .NET's semantics (null counts once). Grouped queries would disagree with memory on every provider,
because `COUNT(DISTINCT)` skipping nulls is standard SQL.
**Consequence:** in memory, `COUNTDISTINCT` differs from `Distinct().Count()` for nullable elements. That is
documented in `property-selectors.md`. Tests cover both selector forms, nullable values and references, the
per-row and grouped SQLite paths, and declared type = built type.

### 021: Selector errors are `SelectorParseException`s with a position and token (2026-11-25)
**Status:** accepted; implemented (2026-11-25)
**Context:** a bad selector string failed with whichever exception the code that noticed it threw: `ArgumentException`
for counts and literals, `InvalidOperationException` for types and unknown properties, `NotSupportedException` for
unknown functions, and a bare `Exception` from the arithmetic tokenizer and parser ("Invalid char: #", "Missing ')'").
Only the unbalanced-parenthesis check gave an index. A caller had to catch four types to turn a bad client selector
into a 400, and couldn't tell the client where the problem was. An unknown property also read differently in the two
forms: "was not found" when the generic form parsed it, and `Expression.PropertyOrField`'s "'X' is not a member of
type …" when the non-generic form built it. The review also found input that was silently accepted: leftover
arithmetic operands (`A * 2 3` dropped the `3`), unterminated strings, empty chain parts (`A||B`), empty arguments
(`f(a,,b)`) and text after a function's closing parenthesis.
**Decision:**
1. A public `SelectorParseException : ArgumentException` (the same base as .NET's `RegexParseException`), with
   `Detail`, `Selector`, `Position` (0-based, nullable) and `Token`. `Message` is `Detail` followed by
   "Position N in '…'.", and names the token when `Detail` doesn't already. No error-code enum yet; one can be added
   with the Phase 4 function metadata if UIs need it.
2. **Everything found while parsing** is a `SelectorParseException`: syntax errors, unknown functions and properties,
   literals, argument count and type errors, ambiguity and rejected pipes. Errors that helpers throw as
   `ArgumentException`, `InvalidOperationException`, `NotSupportedException` or `FormatException` are converted
   where the parser knows the position, so their wording is unchanged (`Detail`). `ArgumentNullException` and any
   other exception type are not converted, because they mean a bug, not bad input.
3. **Positions compose.** The chain split records each part's offset, function arguments record theirs, and
   arithmetic tokens carry their position. An error from a nested parse is shifted into the outer text as it passes
   through, so `$FN_MATH_MAX(Amount, $FN_MATH_SQRT(Missing))` points at `Missing` (35). Count and type errors point
   at the function.
4. **The non-generic form's unknown property** is found only when the expression is built. It is a
   `SelectorParseException` with the generic form's message, with `Selector` set to the property path, since the
   full text isn't available then.
5. The silently accepted input above is now rejected, each with its own message.
Rejected: deriving from `InvalidOperationException` (kept more existing tests passing, but a malformed string is an
argument error) or `FormatException`; converting only syntax errors (callers would still catch several types).
**Consequence:** a breaking change in exception types. Code that caught `InvalidOperationException` or
`NotSupportedException` for a bad selector must catch `SelectorParseException` (or `ArgumentException`). Tests that
compared exact messages now compare `Detail`. Build-time errors other than an unknown property, which only the
non-generic form can hit, stay `InvalidOperationException`; making them `SelectorParseException`s too is a possible
follow-up. A lone `"` used to be read as a property name and is now an unterminated string.

### 022: A pipe separates selectors; the selector after it resolves against the piped value (2026-11-25)
**Status:** accepted; implemented (2026-11-25)
**Context:** the two forms disagreed on a property after a pipe. The non-generic form built each part on the
expression so far, so `Created|$FN_DT_ADDDAYS(3)|Year` gave `x.Created.AddDays(3).Year`. The generic form created
every property part as `PropertySelector<T>`, so it looked the property up on the root type: "Property 'Year' was
not found on type 'Item'". That has been true since the generic form was added (`5e831bb`, 2026-05-24), and it has
failed outright since `GetPropertyType` started throwing (`a8c7538`, 2026-06-07). A test pinned it as a known
limitation (`ElementSelectorTests`), and another pinned its message (`SelectorParseExceptionTests`, "'Missing' was
not found on type 'Order'" for `Lines|Missing`). `.` after a function was rejected with a generic message.
`Phones|Number` failed in both forms: the generic form when it parsed the selector, the non-generic form when it
built the expression.
**Decision:**
1. **`.` navigates inside one property selector**: member access, with projection over collections and lifting
   over nullable structs. **`|` separates two selectors.** It exists because a function isn't a member of the value
   before it (`Phones|$FN_AGGR_COUNT`), and a property after a function isn't part of a path
   (`Phones|$FN_ELM_FIRST|Id`). The model was reviewed and kept. It keeps navigation, which always translates,
   apart from operations, and it needs no method-call syntax.
2. **A selector after `|` is resolved against the piped value's type, exactly as if that type were the root.** In
   the generic form, a property part is a `PropertySelector<TPiped>`, created through a delegate cached per type.
   If the piped type isn't known when the selector is parsed, the part is untyped and resolved when the expression
   is built.
3. Because of rule 2, `Address|City` is allowed and builds the same as `Address.City`. A collection piped into a
   property projects: `Phones|Number` builds `Phones.Number` in both forms. `.` is the preferred way to write
   navigation. Allowing these only turns errors into results, so nothing that worked before changes.
4. `.` after a function (`$FN_ELM_FIRST.Number`, `$FN_DT_ADDDAYS(3).Year`) is rejected with a
   `SelectorParseException` that points at the `.` and shows the piped form.
5. Function arguments are unaffected: they still resolve against the scope root (016), or against the element for
   the ordering functions (018).
Rejected: allowing `.` after a function as well. It would give two spellings for the same step and mix navigation
with operations. It could still be added at the Phase 4 grammar freeze without breaking anything. Also rejected:
refusing a member after a function, which would remove chains that worked in the non-generic form.
**Consequence:** `Lines|Missing` now reports the element type ("not found on type 'Line'"). The two tests that
pinned the old behaviour were rewritten. In the non-generic form, an unknown property in a later part is reported
when the expression is built, with a position relative to that part (021.4).

### 023: At the start of a part, a collection's own members come before its elements (2026-11-25)
**Status:** accepted; implemented (2026-11-25)
**Context:** when a part started on a collection, the generic type resolver (`GetPropertyType`) always went to the
element type first. The expression builder (`CreateMemberAccessRec`) tried the collection's own member first and
only then projected. For a grouping this meant `PropertySelector<IGrouping<K, T>>` couldn't resolve `Key` ("not
found on type 'Product'"), so QueryShaper's grouped `ApplySelect` used the non-generic form as a workaround and
lost errors at parse time. With 022 a piped collection became reachable, and `Names|Length` on a `string[]`
declared `IEnumerable<int>` but built the array's `int` length.
**Decision:** the resolver follows the builder. At the **start of a part** (the root, or a piped value), a member is
looked up on the value itself first. If it isn't there and the value is a collection, it's looked up on the
elements, which projects. So `Key` on a grouping is its key, `Quantity` projects the rows, `Names|Length` is the
array length and `Phones|Count` is the list's `Count`. **Inside a dotted path**, a collection still projects:
`Names.Length` is each name's length. Grouped `ApplySelect` parses with `PropertySelector<IGrouping<GroupByKeys, T>>`.
Rejected: element-first everywhere. It would mean changing the builder, which would break `Key` in the non-generic
form and every grouped select. Also rejected: member-first inside dotted paths, which would change what
`Names.Length` means today.
**Consequence:** 022's "`Phones|Number` ≡ `Phones.Number`" holds only when the collection itself has no member with
that name. When both have one (`Length`, `Count`), the piped and dotted forms differ, as documented in
`property-selectors.md` ("Dot and pipe"). Nothing that worked changes: the generic form gains `Key` and collection
members, and one wrong declared type is corrected. Grouped select errors now come from the generic parser, with
positions in the whole selector.

### 024: Decimal rounding is exact; SQLite gets an opt-in fallback through `double` (2026-11-25)
**Status:** accepted; implemented (2026-11-25)
**Context:** `ROUND`, `CEILING`, `FLOOR`, `TRUNCATE`, `MAX` and `MIN` on a `decimal` went through `double` (decided
2026-11-24 while implementing 016), because EF's SQLite provider can't translate `Math` over `decimal`. That loses
precision for money (`Math.Round(0.5015m, 3)` is 0.502, through `double` 0.501) and declares `double`. A provider
check (EF Core 9.0.10, Npgsql 9.0.4; table in the roadmap) found more. The `double` path doesn't translate
`Round(x, digits)` on PostgreSQL, so `Price|$FN_MATH_ROUND(2)` failed there. The `decimal` rounding functions
translate exactly on SQL Server and PostgreSQL. `Math.Max`/`Min` over `decimal` on SQLite compare as text and return
wrong results with no error (`max(9, 10)` is 9). And `Math.Max`/`Min` don't translate on SQL Server below
compatibility level 160, whatever the type.
**Decision:**
1. On a `decimal` (or `decimal?`) operand, `ROUND`, `CEILING`, `FLOOR` and `TRUNCATE` use `Math`'s `decimal` overloads
   and declare `decimal`. This is done in `ForOperandType`, which already picks the overload for the operand type,
   so the signature tables don't change. Other operand types are unchanged.
2. `MAX`/`MIN` on a `decimal` stay on `double`. Changing them would only gain the declared type, and it would add
   silently wrong results on SQLite. A conditional form that would fix them everywhere is a roadmap follow-up.
3. `Steverzag.QueryShaper.EntityFrameworkCore` adds `UseDecimalMathAsDouble()`, an opt-in `IQueryExpressionInterceptor`
   for providers that can't translate the `decimal` overloads (SQLite). It rewrites
   `Math.Round/Ceiling/Floor/Truncate(decimal…)` to `(decimal)Math.X((double)…)` before EF compiles the query. The core
   stays provider-agnostic (006), and it needs no configuration hook, so it doesn't wait for D4.
Rejected: a global or per-call setting in the core (needs D4, and every caller would have to know their provider);
keeping `double` as the default (wrong values on the providers that can do better, and broken on PostgreSQL);
moving `MAX`/`MIN` to `decimal` now (silent wrong results on SQLite).
**Consequence:** a breaking change in declared and built types. `Price|$FN_MATH_ROUND(2)` is `decimal` instead of
`double`, so a mapping into a `double` destination now converts. On SQLite without the fallback, these four functions
over `decimal` fail with "could not be translated", which is an error rather than a wrong value. With the fallback
they have `double` precision on SQLite, as before.

### 025: `MAX`/`MIN` are a conditional that ignores nulls (2026-11-25)
**Status:** accepted; implemented (2026-11-25). Supersedes 024.2.
**Context:** `MATH_MAX`/`MATH_MIN` called `Math.Max`/`Min`. EF translates those to `GREATEST`/`LEAST`, which SQL
Server only has from 2022 (compatibility level 160), so they didn't translate on older SQL Server whatever the type.
SQL Server's `MAX` is an aggregate over rows, not a two-argument function. Over `decimal` they went through `double`
(024.2), because SQLite's `decimal` `max()` compares text and returns wrong values with no error. Nulls behaved
differently everywhere: a nullable operand was converted to non-nullable (throws in memory), PostgreSQL's
`GREATEST` ignores nulls, and SQLite's `max()` returns null.
**Decision:**
1. `MAX`/`MIN` are built as a conditional, `a >= b ? a : b` (`<=` for `MIN`), over the operands widened to their
   common numeric type as in arithmetic. Providers translate it as `CASE WHEN`, and on SQLite EF compares decimals with
   `ef_compare`, so decimals are exact everywhere.
2. **Nulls are ignored:** a null operand gives the other one, and the result is null only when both are. This matches
   `GREATEST`/`LEAST` on SQL Server and PostgreSQL and the `AGGR_MAX`/`AGGR_MIN` aggregates. The null checks are only
   built for a nullable operand.
3. The result type is the common type, nullable only when both operand types are nullable.
Rejected: keeping `Math.Max` and documenting SQL Server 2022+ (excludes a large share of SQL Server installs, and
doesn't fix decimals); null if either is null, like arithmetic (less useful for "the later of two optional dates",
and still reachable with `COALESCE`).
**Consequence:** breaking changes in types and values. `MAX` on a `decimal` is `decimal` instead of `double`,
`MAX(int?, int)` is `int`, and a null operand gives the other operand instead of throwing (in memory) or depending on
the provider. Each operand appears twice in the SQL (three times when nullable), so an expensive operand such as a
subquery may be evaluated more than once. In memory, `NaN` isn't propagated as `Math.Max` does it.

### 026: A parenthesized group can start a chain; `|` binds tighter than arithmetic (2026-11-25)
**Status:** accepted; implemented (2026-11-25).
**Context:** `(Age + 1)|$FN_MATH_ROUND` failed in both forms, because the `(Age + 1)` part was read as a property
name. The informal grammar already gave `|` a tighter binding than `+ - * /` (arithmetic operands are paths,
literals or chains, so `A + B|$FN_X` is `A + (B|$FN_X)`), but it said nothing about a group in front of a pipe. The
static form (`$FN_MATH_ROUND(Age + 1)`) covers functions that have one, but dependent functions (`COALESCE`) and a
property after the value (`(A + B)|…|Member`) have no other way to receive a computed value.
**Decision:**
1. A parenthesized group is a primary, like a path or a literal, and a primary can start a chain:
   `(Age + 1)|$FN_MATH_ROUND` ≡ `$FN_MATH_ROUND(Age + 1)`, `(Price * 3)|$FN_MATH_ROUND(2)` ≡ `$FN_MATH_ROUND(Price * 3, 2)`.
2. Precedence is unchanged: `|` binds tighter than every arithmetic operator, so `A + B|$FN_X` stays `A + (B|$FN_X)`.
   Groups nest: `((A + B)|$FN_MATH_ROUND) * 2`.
3. The parts after the group follow decision 022: each one resolves against the type of the value piped into it.
4. Both forms (generic and non-generic) accept it, with the same declared and built type.
Rejected: static form only (dependent functions and members after the value would have no way to receive a
computed value, and the error would only point to a workaround).
**Consequence:** additive; nothing that parsed before changes meaning. A selector that starts with `(` is now always
arithmetic, so one wrapped entirely in parentheses (`((Amount + 2) * 2)`), which used to fail as a property name, now
works. An arithmetic segment followed by a pipe prints in parentheses, so `ToString()` round-trips. To freeze in the
Phase 4 grammar spec.

### 027: Arithmetic stays numeric-only; date and duration math goes through functions (2026-11-25)
**Status:** accepted.
**Context:** arithmetic accepts only numeric operands (`GetWiderNumericType` throws "Type DateTime is not numeric").
The open question was whether to follow .NET's operator rules for dates and durations (`End - Start` → `TimeSpan`,
`Start + Duration`, `Duration * 2`) before the Phase 4 grammar freeze. `TimeSpan` has no support yet (no literal, no
parts), and translation varies by provider: without `EF.Functions` (006), plain date subtraction doesn't translate
everywhere, and the grammar has no way to say so.
**Decision:**
1. For `0.1.0-preview`, `+ - * /` and unary `-` accept numeric operands only. A date or duration operand is
   rejected, as today.
2. Date math goes through functions in the date catalog: differences (`DT_DIFF*`), and an add that takes a
   `TimeSpan` once that sub-family exists. Each function documents how providers translate it.
3. Allowing date and duration operands later only relaxes a rule that throws today, so it can be revisited after the
   preview as an additive change, once `TimeSpan` support and provider checks are in place.
Rejected for now: operators with .NET's rules (depends on `TimeSpan` support that doesn't exist, and would freeze
translation behaviour we haven't checked; taking operators back after release would be breaking).
**Consequence:** no code change. The grammar spec states that arithmetic is numeric-only. The error for a date
operand could point to the date functions once `DT_DIFF*` exists.

### 028: Client filter values are query parameters; time-typed lists stay inlined (2026-11-25)
A query-shaper decision: see [its record](https://github.com/steverzag/query-shaper/blob/main/docs/decisions.md).

### 029: `ValueResult2` becomes `FilterValue`; an invalid `Guid` string is rejected (2026-11-25)
A query-shaper decision: see [its record](https://github.com/steverzag/query-shaper/blob/main/docs/decisions.md).

### 030: Lexical rules for the grammar freeze: limits, case, `$`, escapes, the root (2026-11-25)
**Status:** accepted; implemented (1–5); versioning settled by 032 (roadmap Phase 4, "Grammar freeze: lexical rules").
**Context:** before freezing the grammar, its open points were checked against the parser and probed with about
120 selectors through both forms. Most rules were already settled by the code. Five weren't, and the probe found that
a long or deeply nested selector overflows the stack: 2,000 nested parentheses (4 KB), 1,000 nested functions
(15 KB) or a flat sum of 3,000 terms (18 KB) crash the process, and .NET can't catch a stack overflow.
**Decision:**
1. **Limits, checked when the selector is parsed:** a maximum length (default 2,000 characters) and a maximum depth of
   the selector tree (default 32), configurable, with the defaults in PropertySelectors itself so they hold without
   QueryShaper. Depth counts the tree, not the parentheses, so a flat sum of n terms (a left-deep tree) has depth n.
   The length is checked before anything else is scanned. Exceeding either is a `SelectorParseException`.
2. **Property names and function tokens are case-sensitive**, in both forms. Today property lookup ignores case
   (`age` finds `Age`), and two properties that differ only by case throw a raw `AmbiguousMatchException`.
3. **`$` is reserved.** Anything starting with `$` that isn't a registered function is "Unknown function '…'", never
   a property lookup. This also covers a wrongly cased token (`$fn_str_trim`) and the removed `$VAL_` forms.
4. **A property name can be escaped**, so a property whose name is also a literal (`True`, `false`) is reachable.
   Proposed form: a leading `@`, as with C# verbatim identifiers (`@True`). The arithmetic tokenizer already
   accepts `@` at the start of an operand. To confirm when implemented.
5. **Function arguments always resolve against the scope root, even when the chain starts with a literal or a
   function without a subject.** Today `5|$FN_MATH_MAX(Age)`, `"x"|$FN_STR_CONCAT(Name)` and
   `$FN_DT_NOW|$FN_DT_ADDDAYS(Age)` look the argument up on the piped value's type, because the root is searched for
   inside the piped expression and a constant has none. Fix by passing the root down instead of searching for it;
   if that turns out not to be possible, document it as a limit of the spec.
**Consequence:** breaking for any caller that relied on case-insensitive property names, and for selectors longer or
deeper than the limits. Still open for the freeze: what "frozen" promises for `0.1.0-preview` (versioning).
**Implementation note (2026-11-25), 030.1:** implemented as `SelectorLimits` (`MaxLength`, `MaxDepth`). Three details
were settled while building it:
- **Parentheses count toward depth**, although they add no node to the tree. Otherwise nesting could hide in redundant
  parentheses, which only the parser sees. The parentheses the tokenizer adds around a negated operand don't count.
- **`MaxDepth` can't be set above 256** (`MaxDepthCeiling`). An error found deep down has to travel back up through
  every level, and that has to fit on the stack too.
- **A limit error carries the whole selector and no position**, instead of being re-wrapped at each level with an
  offset. The text at fault is the selector as a whole.

**Implementation note (2026-11-25), 030.3:** both chain loops (`PropertySelector.Chain`, `PropertySelector<T>.Chain`)
now send any part that starts with `SelectorDefaults.ComplexSelectorStart` (`$`) to the registry, not only `$FN_`, so
an unregistered token is `UnknownFunction` wherever it appears. Two details:
- **A wrongly cased token names the registered one** ("Function names are case-sensitive: '$FN_STR_TRIM'."), found
  with an ordinal-ignore-case scan of the registry that runs only on the error path.
- **`SelectorDefaults.ArithmeticStart` and `ArithmeticOperation` are now `internal`.** `$ARITH_OPERATION` is only the
  `PlainValue` sentinel of an arithmetic node; nothing parses or compares it, and it can no longer be written in a
  selector. Breaking only for code that read the constants.

**Implementation note (2026-11-25), 030.2:** both forms now look a member up through one resolver,
`TypesExtensions.FindProperty`: public instance, non-indexed properties, exact (ordinal) name, walking from the type
up its base types (and, for an interface, its inherited interfaces) and taking the first match. The generic form used
it already, with `IgnoreCase`; the non-generic build (`ExpressionUtils.CreateMemberAccessRec`) used
`Expression.Property(expression, name)`, which ignores case too. Three details:
- **The two forms disagreed on visibility.** `Expression.Property(expression, name)` falls back to non-public
  properties, so an `internal` property was reachable in the non-generic form only. Both forms now reject it.
- **Walking the hierarchy fixes `new`.** A property hidden with `new` (same name in a base and a derived class) made
  `GetProperty` and `Expression.Property` throw a raw `AmbiguousMatchException`; the most derived one wins now, as in
  C#. Two properties that differ only by case did the same, and are now simply two properties.
- **A wrongly cased name names the real one** ("Property names are case-sensitive: 'Age'."), like a wrongly cased
  function token (030.3). The ignore-case scan runs only on the error path, in `TypesExtensions.PropertyNotFound`.

**Implementation note (2026-11-25), 030.4:** the `@` form is confirmed (`SelectorDefaults.PropertyNameEscape`).
Four details:
- **The escape stays in `PlainValue` and is removed where a name is looked up.** Both lookups (`GetPropertyType`
  in the generic form, `CreateMemberAccessRec` in the non-generic build) go through
  `TypesExtensions.UnescapePropertyName`. So `ToString()` round-trips with no extra code, and error positions point
  at the name itself, one past the `@`. The parser needs no change: a part starting with `@` is never a literal and
  never a function, so it already reaches the property path.
- **Per segment, not per part.** `Inner.@True` and `@Inner.@True` are allowed, as in C# (`a.@class`). Only the first
  segment of a part can collide with a literal, but allowing it everywhere keeps the rule one sentence.
- **Allowed on any name.** `@Age` is `Age`. Rejecting a "needless" escape would make callers know the literal list.
- **Known gap:** a selector built in code with a literal-looking name (`new PropertySelector<T>("True")`) prints
  `True`, which parses back as the literal. `ToString()` doesn't add the escape, because the base `SegmentToString`
  is shared with the value selectors. Parsed selectors aren't affected.

### 031: Function arguments resolve against the scope root; `:` is reserved for aliases (2026-11-25)
**Status:** accepted. Part 1 confirms what is implemented; part 2 implemented (2026-11-25); part 3 is an experiment for later.
**Context:** after the root-lost fix (030.5), the question was what an argument should resolve against when the chain
has moved into something else: in `Phones|$FN_ELM_FIRST|Id|$FN_MATH_MIN(Id)` on `AppPerson`, is the argument's `Id`
the phone's or the person's? The generic chain carries two types: the piped value's type (`currentIterationType`),
which is the function's subject, the type of the piped placeholder and what a property part after `|` is looked up on
(022); and the root type (`T`), which the arguments are typed against (018). Three options were weighed: (A)
arguments against the root, (B) arguments against the piped value, (C) A plus an explicit way to name a value from
the chain.
**Decision:**
1. **Keep A.** The chain moves the subject; every function argument resolves against the scope root, which is the
   query's row type, wherever the function sits in the chain. The ordering functions are the exception: their arguments
   resolve against the collection's element (018, `ArgumentScope.TargetElement`). So in the example above the
   argument's `Id` is `AppPerson.Id`, and the phone's `Id` is reached through the chain (`…|Id|$FN_MATH_MIN(5)`).
   Why: it keeps D7's equivalence `X|$FN_F(a)` ≡ `$FN_F(X, a)` (in the static form `a` can only mean the root's `a`),
   and it serves the common case of combining a value with another column of the row (`Created|$FN_DT_ADDDAYS(TrialDays)`).
   B was rejected: it breaks that equivalence and makes the column case impossible.
2. **Reserve `:`** outside quoted strings, before the grammar freeze, so that aliases can be added later without
   changing what any valid selector means. Today an unquoted `:` has no meaning (it is read as part of a property name
   and fails as "not found").
3. **Experiment for later: aliases** (option C). A chain step could be named and an argument could start from it, for
   example `Phones|$FN_ELM_FIRST:a|Id|$FN_MATH_MIN(:a|Id - 1)`: `:a` after a step names its value, and `:a` at the start
   of an argument refers to it. To settle when it's tried: the exact syntax, the scope of a name (inside the chain only,
   or also in nested arguments), name rules, interaction with the ordering element scope, how the declared type flows
   to the generic form, `ToString()`, and whether EF translates the repeated subexpression well (an alias is
   re-evaluated, not stored, unless it's built with a `let`-style projection).
**Consequence:** no behaviour change from part 1. Part 2 adds one rejection to the freeze work. The unused public
`SelectorDefaults.ArithmeticOperationEncloser` (`"::"`) should go in the public-API audit, so it isn't mistaken for a
use of the reserved character.

### 032: What the grammar freeze promises: versioning for `0.1.0-preview` (2026-11-25)
**Status:** accepted (2026-11-25). Closes the versioning point left open by 030.
**Context:** the lexical rules (030) are implemented, and the grammar spec is to be written next. "Frozen" needs a
definition before the spec is written, so the spec can say what it guarantees. Selectors are a wire format: they're
stored in saved reports and sent by clients that upgrade on their own schedule, so a change in what a selector
*means* is worse than a C# compile error, because nothing catches it.
**Decision:**
1. **SemVer per package, with the 0.x convention made explicit.** PropertySelectors and QueryShaper version
   independently (D6). While the major version is 0, a release that breaks anything bumps the **minor** (`0.1` → `0.2`),
   and an additive or fix-only release bumps the **patch**. Pre-release builds (`0.1.0-preview.N`) may break between
   each other, but every break is listed in the CHANGELOG under "Breaking".
2. **The grammar contract is the selector text and what it builds.** For a selector that parses today, these are the
   contract: whether it parses, the expression's result value, the declared type (generic form) and the built type,
   and `ToString()` round-tripping. Changing any of them is breaking. So are: removing or renaming a function token,
   changing a function's argument meaning or order, lowering a limit default (`SelectorLimits`), and changing the
   exception type or `Position`/`Token` of an error.
3. **Additive, so allowed in a patch:**
   - a new built-in function, a new overload, or a new literal form, **as long as every selector that already parses
     resolves exactly as before** (an overload that makes an existing call ambiguous or pick a different overload is
     breaking, 019);
   - giving meaning to text that's rejected today. This is what `$` (030.3), `:` (031.2) and `@` (030.4) are reserved
     for, and why the reserved forms reject instead of falling through;
   - raising a limit default;
   - a different SQL shape for the same result.
4. **Not part of the contract:** the wording of error messages (`Detail`/`Message`), the exact shape of the
   expression tree (as long as value, types and provider translation hold), and anything `internal`.
5. **Third-party function tokens.** A new built-in token can collide with one an application registered, and the
   registry throws on a collision at start-up. To keep this additive, built-ins never use a vendor-scoped name: the
   built-in families are `AGGR_`, `ELM_`, `ORDER_`/`THEN_ORDER_`, `MATH_`, `STR_`, `DT_` and the bare `COALESCE`, and
   applications are told to use `$FN_<VENDOR>_…` (already the advice on `SelectorRegistry`). A new built-in family
   prefix is a breaking change.
6. **The grammar spec is versioned with the package.** The "Grammar" section of `property-selectors.md` states the
   version it describes, and the CHANGELOG lists grammar changes separately from C# API changes.
7. **QueryShaper pins a PropertySelectors minor.** It depends on `[0.1.0, 0.2.0)`, since a 0.x minor may break.
   **Note (2026-11-27), as implemented:** `[0.1.0-preview, 0.2.0-a)`. A pre-release sorts below its release, so
   `[0.1.0, …` would reject `0.1.0-preview`; and `0.2.0)` would still admit `0.2.0-preview.N`, which may break, while
   `0.2.0-a` sorts below every `0.2.0` pre-release (`-alpha`, `-preview`, …). It was `0.2.0-0` at first, the true
   minimum, but nuget.org rejects a release label that doesn't start with a letter, and `a` is the lowest it accepts.
   The minimum is the released version QueryShaper is built against
   (the pack checks it), and it moves up with each PropertySelectors release. The EF add-on pins its QueryShaper
   minor the same way, `[0.1.0-preview, 0.2.0-a)`, since rule 1 lets a QueryShaper 0.x minor break it too.
**Consequence:** the reserved-prefix rules become load-bearing: anything that falls through to a property lookup
today can't be given meaning later without a breaking release. The public-API audit (Phase 4) should run before
`0.1.0-preview`, because whatever is public then is under rule 2 from 0.1 onwards.

### 033: A literal can't follow `|` (2026-11-25)
**Status:** accepted and implemented (2026-11-25).
**Context:** writing the grammar spec (grammar 0.1) showed that a literal after a pipe was accepted in both forms and
silently replaced the piped value: `Age|5` built `5`, `Name|"x"` built `"x"`. Nothing used it, and a selector like
that is almost certainly a mistake (a missing function, or a value meant as an argument). Under 032, rejecting
accepted text after `0.1.0-preview` would be breaking, so it had to be settled before the release.
**Decision:** a literal (number, string or boolean) can only start a chain. After `|` it's a `SelectorParseException`,
"A literal can't follow '|': it would discard the value before it.", positioned at the literal. This holds wherever
a chain appears: at the top level, after a group (`(Age + 1)|5`), as an arithmetic operand (`Age + Name|"x"`) and as an
argument (`$FN_MATH_MAX(Age|2, 1)`). A literal at the head of a chain keeps working (`5|$FN_MATH_SQRT`), and a property
named like a literal is reached with `@` (`Inner|@True`, 030.4).
**Implementation:** both chain loops (`PropertySelector.Chain`, `PropertySelector<T>.Chain`) throw
`PropertySelectorUtils.LiteralAfterPipe` when a part after the first classifies as a literal. Group tails go through
the same loops, so they need nothing extra. Tests: 36 in `LiteralAfterPipeTests`, both forms (all 22 rejections
failed on the old code; the 14 allowed cases pass on both).
**Consequence:** breaking only for selectors that relied on the replacement, which no test or doc example did.
Giving a literal after `|` a meaning later stays possible as an additive change.

### 034: A function's signatures are a static contract, and the table is the only model (2026-11-26)
**Status:** accepted and implemented (2026-11-26).
**Context:** the function metadata for UIs (Phase 4) has to list each function's overloads without creating it. The
table was a `protected virtual` instance property, and the parameterless constructor runs overload resolution, so it
throws for a function like `MATH_ROUND` that needs arguments. The built-ins kept the table in an `internal static
Table`, a convention that external selectors couldn't follow. The count-matching model from before 019
(`Overloads`, `InitializeOverloads`, `FunctionPropertySelectorOverload`) was still public, but no built-in used it.
**Decision:**
1. A public `IFunctionSignatures` interface with one `static abstract IReadOnlyList<FunctionSignature> Signatures`.
   Both records of a function implement it and return the same table.
2. The base records read the table through `FunctionSignatures.Of(GetType())`, cached per closed type. A selector
   without the interface throws `InvalidOperationException` when constructed.
3. `SelectorRegistry.Register` (and so `RegisterAssembly`) rejects a type without the interface with an
   `ArgumentException`, before anything is registered.
4. The count-matching model is removed: `Overloads`, `InitializeOverloads()` and `FunctionPropertySelectorOverload`.
   This supersedes 019.7. `SelectorType` always comes from the table's result rule.
**Considered:**
- **A static `Signatures` found by naming convention.** No compile-time check, and a typo would only show at runtime.
- **Creating the selector without running its constructor** (`RuntimeHelpers.GetUninitializedObject`) and reading the
  virtual property. It works, but it relies on the property not touching instance state.
- **Keeping the old model for external selectors.** Nothing outside the lab uses it before `0.1.0-preview`, and every
  function in the catalog would then need an "unknown signatures" case.
**Consequence:** breaking for an external selector written against the old model, which is acceptable before the first
release. The function catalog (Phase 4) can read every registered function's table from its type alone. Tests: 70 in
`FunctionSignaturesTests` (one table shared by both forms for every built-in, readable without an instance, the
resolved `Signature` comes from it, and rejection at registration and construction). The `Overloads` asserts in the
element and ordering tests now check `Signature`.

### 035: The function catalog, function categories, and exact targets for `DT_ADD*` and `THEN_ORDER_*` (2026-11-26)
**Status:** accepted and implemented (2026-11-26).
**Context:** the Phase 4 item "Function metadata for UIs" (design agreed 2026-11-26). The property tree can't hold
functions: they apply to a value's type, not to a property path, and a chain has no fixed length. Building the
catalog showed that two tables accepted more than the functions support. Each `DT_ADD*` took any date-like type, so
`Day|$FN_DT_ADDHOURS(1)` on a `DateOnly` and `$FN_DT_ADDSECONDS(OpensAt, 30)` on a `TimeOnly` failed only when built,
with an `InvalidOperationException`. `THEN_ORDER_*` took any collection, so `Lines|$FN_THEN_ORDER_ASC(Amount)` failed
when built with a raw `ArgumentException` from `Expression.Call`. A catalog read from those tables would offer them.
**Decision:**
1. **`FunctionCatalog`** (namespace `MetaData`), a static class over the registry:
   - `All`: every registered function, ordered by token. `Find(token)`: one, or `null` (exact token, case-sensitive).
   - A `FunctionDescriptor` has the token, category, piped form and hint, argument scope, which forms are registered,
     and the signatures. The signatures are the non-generic record's table, or the generic one closed over `object`
     when only that form is registered.
   - `After(Type)`: the overloads that can follow a value of that type with `|`, as `FunctionMatch`es. Each match has
     the arguments still to write (without the piped one) and the result type from the table's rule, given the piped
     type and unknown other arguments; `null` when it depends on them. The rules are the parser's: the target must
     match; for `PipedForm.FirstArgument` argument 0 must match too; `PipedForm.Rejected` is never listed; an overload
     whose result rule rejects the type is left out.
2. **`FunctionCategory`** on `[SelectorToken]` (`Category = …`): `Aggregation`, `Element`, `Ordering`, `Math`,
   `String`, `Date`, `Null`, and `Other` as the default for custom functions. Every built-in sets one.
3. **Each `DT_ADD*` accepts only the date types that have that method**, found by reflection the same way the call
   is built. Its description lists them, so the parse error says what was expected ("must be a DateTime or
   DateTimeOffset, not a TimeOnly").
. **`ArgumentConstraint.Accepts(Type)`** (added the same day): true unless the constraint rejects the type, so a UI
   can pick the properties that fit an argument. Literal-only constraints accept no type (`IsLiteral` says why).
   `FunctionCatalog.After` uses it. `Match` stays public for now; whether it and `ConstraintMatch` become internal
   is left to the public-API audit. Tests: 33 in `ArgumentConstraintAcceptsTests`.
**Considered:**
- **Functions as nodes of `SelectorsMetaDataTree`.** The tree would need every function under every node, and again
  under each result, without end.
- **Leaving the tables as they were and filtering in the catalog.** The catalog would then hold its own copy of the
  rules, and the parse errors would stay late and raw.
**Consequence:** 3 and 4 move errors from build time to parse time and make them `SelectorParseException`s. No selector
that used to work is rejected. Tests: 43 in `FunctionCatalogTests`, including a cross-check that every match for
twelve subjects (numbers, nullables, strings, dates, collections, an ordered collection) parses with sample arguments
and declares the type the catalog reported. The two `THEN_ORDER_*` tests and the `DT_ADDSECONDS`-on-`TimeOnly` test
that pinned the build-time error now expect the parse-time one, in both forms.

### 036: The property tree follows the parser, flags collections, and carries display names (2026-11-26)
**Status:** accepted and implemented (2026-11-26).
**Context:** the last step of "Function metadata for UIs". A probe of `PropertiesExplorer<T>` showed that the tree
didn't list what a selector can reach. Under a `List<Phone>` it listed `Capacity`, `Count` and the indexer `Item`
(and `Item`'s properties); under an `int[]`, `Length`, `Rank` and `SyncRoot`. None of these parse: after the first
segment a path projects over the elements (`Phones.Count` is "Property 'Count' was not found on type 'Phone'").
Under a `DateTime?` it listed `HasValue` and `Value`, with the date parts under `Value`, while `Deleted.Year` is
the form that works. Each node's `SelectorType` was the property's own type, but the parser lifts and projects:
`Deleted.Year` declares `int?`, `Phones.Number` `IEnumerable<string>`, `Orders.Lines.Notes` `IEnumerable<string>`.
A property whose type was already on the path (`Friends: List<Person>` on `Person`, `Deleted.Date`) was dropped.
Nodes had no path, and `System.Type` doesn't serialize.
**Decision:**
1. Children follow the parser's lookup: a collection node lists its element's properties, a nullable node its
   underlying type's. Indexers are skipped. Fields stay out (properties only, as for the non-generic form).
2. Each node gets its `Path`, the selector text. A name that reads as a literal (`true`/`false` in any case) gets the
   `@` escape (030.4).
3. `SelectorType` is the type the path declares, computed by `TypesExtensions.GetPropertyType`, the same code the
   parser uses, so the two can't drift.
4. `IsCollection` and `ElementType` describe the node's own type, so `Phones.Number` is a collection of `string`.
5. The cycle guard ends the walk instead of hiding the property: a type already on the path is listed as a leaf.
6. Display names: a public `TypeDisplay.Name(Type)` writes C#-style names with keyword aliases (`int?`,
   `List<Phone>`, `string[,]`). Nodes have `TypeName` and `ElementTypeName`, and `FunctionMatch` has
   `ResultTypeName`. No built-in JSON shape: a caller maps to its own DTO. Error messages keep .NET names
   (`String`, `Int32`), since they're read by developers.
**Considered:**
- **Keeping the property's own type on each node and adding the declared type beside it.** Two types per node, and
  `After` needs the declared one anyway.
- **Using .NET names (`Int32`) for display too**, to match the error messages. Names a UI shows its users should
  read like the C# that declared the properties.
**Consequence:** the tree's shape and types change for collections and nullable values, which nothing outside the
tests used. Tests: 46 in `PropertiesExplorerTests` and `TypeDisplayTests`, including a cross-check that every
node's path parses (generic form) and builds (both forms) to the node's type, and that every collection node is
offered `AGGR_COUNT` by the catalog.

### 037: Target frameworks and the production versioning model (2026-11-26)
**Status:** accepted (2026-11-26). Settles D2.
**Context:** every project targets `net9.0` (`Directory.Build.props`), with EF Core and DI abstractions 9.x. The
roadmap recommended `net8.0` + `net9.0`. Both reached end of support on 2026-11-10; .NET 10 is the current LTS.
EF Core releases a major per .NET release, but its target framework doesn't always match it (EF Core 9 targets
`net8.0`), and `Microsoft.Extensions.*` keep the yearly numbering while multi-targeting.
**Decision:**
1. **`0.1.0-preview` ships on `net9.0`**, as the projects are today. No retargeting before the preview.
2. **From 1.0, a hybrid model:**
   - `Steverzag.QueryShaper.EntityFrameworkCore`: its major follows EF Core's major (EF Core 11 → 11.x), and it
     targets what that EF Core major targets. This is where the coupling is real: what translates changes per EF
     major.
   - `Steverzag.PropertySelectors` and `Steverzag.QueryShaper`: independent SemVer (032), multi-targeting every
     supported .NET version, adding and dropping targets on Microsoft's support schedule. Expression trees and
     `IQueryable` change little between releases, so a yearly major would announce changes that didn't happen.
   - Only the newest major of each package receives fixes.
3. The mapping between the EF add-on's major and the QueryShaper/PropertySelectors versions it pins (032) is
   written down per release, in the add-on's CHANGELOG.
**Considered:**
- **`net8.0` + `net9.0`** (the old recommendation). Both are out of support.
- **`net10.0` only for the preview.** Clean, but a retarget (and EF Core 10 for the lab migrations) isn't needed to
  ship a preview.
- **Every package's major follows .NET.** Clear support story, but it forces a yearly major on PropertySelectors
  with no breaks, makes a mid-year break wait for November or break the scheme, and conflicts with 032's
  "a break bumps the version".
- **Servicing several majors at once, as EF does.** Too much branch work for a solo maintainer.
**Consequence:** the preview runs on an out-of-support runtime; the README says so and names 1.0 as the point the
targets move. Phase 6 carries the move to the hybrid model.

### 038: No ambient configuration registry; an injected entry point is the direction (2026-11-26)
**Status:** accepted (2026-11-26). Settles D4.
**Context:** `AddQueryShaper<T>()` registers the `Mapper` and `BaseSearchConfiguration` in the container and also
copies them into the static `QueryShaperServices`, which `ApplySelect` and `ApplyBaseFilter` fall back to when no
instance is passed. The aim was an AutoMapper-like call site (configure once, call without passing it). The static
follows whichever container called `AddQueryShaper` last (`ConfigurationTests.TheStaticFallback_FollowsTheLastServiceCollection`),
so parallel test hosts, several hosts in one process and per-tenant configuration silently share or swap it; a
"nothing registered" test can't be written reliably; the plain `Dictionary` is written while other hosts read it.
The configuration itself is a snapshot that will be redesigned.
**Decision:**
1. **For `0.1.0-preview`: remove `QueryShaperServices`.** The `IMapper` parameter of `ApplySelect` and the
   `IBaseSearchConfiguration` parameter of `ApplyBaseFilter` become required. `AddQueryShaper` keeps registering
   both in the container, so callers inject them.
2. **Direction: one injected entry point, `IQueryShaper`**, carrying the mapper, the search configuration and future
   settings (guard rails, And/Or evaluation order). It's designed with the configuration redesign and the
   `QueryRequest` `Apply(request)` item, not before.
3. **A static default stays possible later, as an explicit opt-in** (e.g. `UseQueryShaperDefaults()`, Mapster's
   global-settings model), added only on demand. Adding it doesn't break anyone; removing a fallback after release
   would.
**Considered:**
- **Keep the static as a fallback** (the old recommendation). Easiest call site, but none of the problems go away,
  and removing it after release is breaking.
- **Design `IQueryShaper` now.** The configuration it would carry isn't settled yet.
- AutoMapper, the model the call site was based on, removed its static `Mapper` in v9 for the same reasons; its
  `IQueryable` projection (`ProjectTo`) has always taken the configuration explicitly.
**Consequence:** call sites that relied on the fallback pass the instance. `TheStaticFallback_FollowsTheLastServiceCollection`
becomes a check that the configuration is taken from what's passed. Unblocks the configurable And/Or evaluation
order, whose global setting goes on `IQueryShaper`.

### 039: One repository for the preview, one repository per product for production (2026-11-26)
**Status:** accepted (2026-11-26). Settles D6.
**Context:** both libraries share one repository and one solution (`Steverzag.Lab.sln`) by history, not by choice:
the work started as QueryShaper and PropertySelectors turned out to be a product of its own. `QueryShaper`
references PropertySelectors as a project, and the EF add-on references QueryShaper the same way. Most of the
remaining Phase 4 work touches both libraries.
**Decision:**
1. **`0.1.0-preview` ships from this repository.** Cross-library changes keep landing in one commit, tested together.
2. **When going to production (1.0), split into two repositories**, one per product: PropertySelectors in one;
   QueryShaper and its EF add-on in the other. QueryShaper then takes PropertySelectors as a package reference,
   so a change that needs both is a PropertySelectors release followed by a QueryShaper update. Each repository
   keeps the history of its own files, and `decisions.md` and the product docs are split along the same line
   (cross-cutting decisions are copied into both).
3. **For the preview, QueryShaper's package declares its PropertySelectors dependency explicitly** (a version range on
   the released minor, per 032), so packing never produces a dependency on an unreleased in-repo version.
**Considered:**
- **One repository for good** (as dotnet/efcore or `Microsoft.Extensions.*` in dotnet/runtime). Fewer moving parts,
  but the products have separate audiences (README, issues, NuGet project URL).
- **Split before the preview.** Every remaining cross-library change would become two releases while the APIs are
  still moving.
**Consequence:** Phase 5 gets the explicit dependency range; Phase 6 carries the split. The lab (`lab/`) is not a
product and goes to neither by default; where it lives after the split is decided then.
**Note (2026-11-27):** the preview packages point at this repository (`RepositoryUrl`, `PackageProjectUrl`, the
package READMEs, SourceLink), so it was made public and renamed from `exp-demo-worker` to
`steverzag/steverzag-dotnet-querying`, a name neutral between the two products. At the split, each new repository
sets its own URLs in its `Directory.Build.props`; versions already published keep pointing here.

### 040: Base search lookups must be strings (2026-11-26)
A query-shaper decision: see [its record](https://github.com/steverzag/query-shaper/blob/main/docs/decisions.md).

### 041: The `QueryRequest` contract and the `IQueryShaper` entry point (2026-11-27)
A query-shaper decision: see [its record](https://github.com/steverzag/query-shaper/blob/main/docs/decisions.md).

### 042: A `MemberFilter` hides members from the tree and rejects them in client selectors (2026-11-27)
**Status:** accepted; implemented (2026-11-27). Follows the member-filter item agreed 2026-11-26.
**Context:** `SelectorsMetaDataTree` lists everything a selector path can reach, which is right for in-memory data. On a
database it offers members that don't translate, or translate wrongly, and a client can send any of them whatever the UI
offers. What translates depends on the provider, and PropertySelectors can't know it (006).
**Decision:**
1. **One rule for both jobs.** `MemberFilter` (root namespace) has `All` (the default), `Portable`, `Allows(type,
   property)`, `Except(hide)`, `Only(allow)` and `IsAll`. The type passed is the one the member is read from: the
   underlying type of a nullable, the element of a collection projection.
2. **The tree:** `ExplorePropertiesTree(maxDepth, filter = null)` skips a hidden member and its subtree.
3. **Parsing:** `filter.Parse<T>(selector)` parses in the generic form with the filter active, and
   `TypesExtensions.GetPropertyType`, which resolves every property path the generic form parses, checks each member.
   So the head, a piped segment, function arguments, arithmetic operands and ordering arguments are all covered, and the
   error is a `SelectorParseException` at the member's position: "Property 'Ticks' on 'DateTime' is not allowed."
   The filter is a thread-static scope like `SelectorLimits`' counters. It's active only inside `Parse<T>`, so a plain
   parse is unchanged. The parsed selector is checked, not the built expression, because built-in functions produce
   member accesses of their own that the client never wrote.
4. **QueryShaper:** `QueryShaperOptions.MemberFilter`, default `All`. `IQueryShaper` parses every `field` in `filters`
   and `order` through it (`OrderParameters<T>` included), so a hidden member is a `QueryRequestException` at the
   field's path. The configured search and the mapper are server configuration and aren't filtered. A null filter
   fails when the shaper is resolved. The extensions, the trusted layer (041.6), don't filter.
5. **`Portable` is an allow-list for the framework date and time types only** (`DateTime`, `DateTimeOffset`,
   `DateOnly`, `TimeOnly`, `TimeSpan`). Any member not listed is hidden, so a member a future .NET adds stays hidden
   until it's probed. Other types are untouched. Its contents come from a probe on SQLite, SQL Server 2022 and
   PostgreSQL 17 (`tests/Steverzag.ProviderTests`, Testcontainers). The probe filters `member == value` for every
   distinct seeded value, through a plain and a nullable column, and compares the rows with the same expression in
   memory over the rows as read back. A filter is used rather than a projection, because EF evaluates an
   untranslatable final projection on the client without saying so.
   - In: `DateTime` `Year`, `Month`, `Day`, `Hour`, `Minute`, `Date`, `DayOfYear`; `DateOnly` `Year`, `Month`,
     `Day`, `DayOfYear`.
   - Out, with the reason:
     - `Second` (on `DateTime`, `DateTimeOffset` and `TimeOnly`; `TimeSpan.Seconds`): **wrong rows on PostgreSQL**.
       It rounds the fractional second instead of truncating it, so `23:59:59.999` gives 60.
     - `DayOfWeek`: not translated on SQL Server.
     - `Millisecond`: not translated on PostgreSQL.
     - `DateTime.TimeOfDay`: wrong rows on SQLite (the `TimeSpan` text format, as in 028).
     - `DateTime.Ticks`: wrong rows on SQLite, not translated elsewhere.
     - `Kind`, `Microsecond`, `Nanosecond`: not translated anywhere.
     - Every `DateTimeOffset`, `TimeOnly` and `TimeSpan` member: SQLite translates none of them.
   - The seeds are limited by storage: PostgreSQL's `timestamptz` takes only UTC offsets, and SQL Server stores a
     `TimeSpan` as `time` (under a day). The full matrix is printed by the probe's `Report` tests.
**Considered:**
- **Checking the built expression** with a visitor. It needs no parse hook, but it would blame the client for member
  accesses that built-in functions emit, and its errors have no position.
- **Walking the parsed tree** after parsing. It would duplicate the generic form's type resolution (projection,
  lifting, the argument scope of 031), and the tree doesn't keep positions.
- **A deny-list preset** (`Ticks`, `Kind`, `Nanosecond`). Simpler, but a new or forgotten member would be offered by
  default.
- **`Portable` as QueryShaper's default.** Safer for EF users, but it would break selectors that work on the provider
  in use today. It's opt-in.
**Consequence:** additive. Docker is needed to run the provider tests locally, and CI runs them (GitHub's Ubuntu
runners have it). Still to do: a matching rule for functions in `FunctionCatalog`, and a provider-specific preset from
the EF add-on. Both fit the same class later. Tests: 52 in `MemberFilterTests` (PropertySelectors), 13 in
`MemberFilterRequestTests` (QueryShaper), and 6 in `Steverzag.ProviderTests` (per provider: every allowed member filters
correctly, and the report).

### 043: Typed member rules, and one rules class per entity (2026-11-27)
**Status:** accepted; implemented (2026-11-27). Builds on 042.
**Context:** 042's only way to name a member was a predicate over `(Type, PropertyInfo)`. It's easy to write one that
checks only `property.Name`, which hides that name on every type the shaper handles. And a project with many entities
would end up with every rule in one place.
**Decision:**
1. **Typed rules on `MemberFilter`:** `Hide<T>(params Expression<Func<T, object?>>[])`,
   `Only<T>(params Expression<Func<T, object?>>[])` and `For<T>(Action<MemberRulesBuilder<T>>)`, whose builder has the
   same `Hide` and `Only`. The type is part of the rule, not of the filter. The filter stays global, and a rule on
   `Customer` applies wherever `Customer` is reached, including from another root (`Orders.Customer.PasswordHash`).
2. **Matching:** a rule applies when the type the member is read from is `T` or derives from it, and the property has
   the same name. So it covers derived types (and a `new` member with that name), but not `T`'s base types or siblings.
   `PropertyInfo` equality isn't used, because reflection returns a different object for an inherited property seen
   from a derived type.
3. **Lambdas:** only a direct property of the parameter (`x => x.Name`, with the compiler's `Convert` for value types).
   A nested path (`x => x.Home.Street`) is rejected with a hint to use `For<Address>`, because the engine can only say
   "`Street` on `Address`", which would hide it everywhere, not just under `Home`. Fields, methods, constants, other
   variables and an empty list are rejected too. Every error is an `ArgumentException` when the filter is built,
   which is at startup.
4. **Composition:** each call returns a new filter that must also pass the new rule, so the strictest result wins.
   `Hide`s add up, two `Only` lists on one type intersect, and `Only` plus `Hide` removes the hidden member from the
   allowed ones. A builder kept after `For` returns can't change the filter, because the rules are copied when it's built.
5. **One class per entity:** `MemberRules<T>` with `Configure(MemberRulesBuilder<T>)`, like EF's
   `IEntityTypeConfiguration<T>`. `Apply(params MemberRules[])` adds instances with no reflection.
   `ApplyFromAssembly(assembly)` adds every non-abstract, non-generic `MemberRules<T>` with a public parameterless
   constructor, ordered by full name (the result doesn't depend on the order). The non-generic `MemberRules` base can't
   be subclassed outside the library.
6. The predicate `Except`/`Only` stay, for rules no lambda can name, such as an attribute of the caller's own
   (`p.IsDefined(typeof(SensitiveAttribute))`). The library ships no attribute: entities often live in a project that
   shouldn't reference a query library.
**Considered:**
- **A filter bound to a root type** (`MemberFilter.PortableOf<Customer>()`). It reads well, but the filter is global,
  so it would suggest the rules apply only to `Customer` queries. Per-root filters are a separate feature: an
  overload on `IQueryShaper` or named options, if a project needs different rules per endpoint.
- **Lambdas read as paths** (hide `Street` only under `Customer.Home`). It would need the check to know the path from
  the root, which pipes and argument scopes (031) make fragile.
- **Throwing on a second `Only` for the same type.** Stricter, but it makes splitting rules across modules awkward.
  Intersecting fails safe.
- **Trimming annotations on `ApplyFromAssembly`.** The library has none yet, `SelectorRegistry.RegisterAssembly`
  included. They belong to one pass over the whole library. `Apply` is the trim-safe route.
**Consequence:** additive. Tests: 16 in `MemberRulesTests` (PropertySelectors). `MemberFilterRequestTests` now uses
the typed form.

### 044: One date/time member deep, `MemberContext`, and provider presets (2026-11-27)
**Status:** accepted; implemented (2026-11-27). Corrects 042.5 (what `Portable` promises) and builds on 043.
**Context:**
- **A probe of two-step chains found that 042's `Portable` was wrong.** On SQL Server `CreatedAt.Date.Hour` and
  `.Date.Minute` fail: EF turns `Date` into a SQL `date`, and SQL Server rejects `DATEPART(hour, date)`. `Portable`
  allowed both, because a filter decided per (type, member), and `Hour` on `DateTime` is fine on a real column.
  Translation depends on the database type of the value, and that depends on the member before it. 042's tests
  missed it: they probed members on columns only, and the explorer stops at a type it has already visited, so
  `At.Date` is a leaf.
- **The same probe, for wider presets, found more:**
  - SQL Server: `DateTimeOffset.Date` followed by `Hour`, `Minute`, `Second`, `Millisecond` or `TimeOfDay` fails the
    same way.
  - PostgreSQL: `TimeOfDay` becomes `time`, and `.Days` on it errors ("unit "day" not supported"), while
    `.TotalDays` gives wrong rows.
  - Every broken chain is useless in practice: `Date.Hour` and `TimeOfDay.Days` are always 0, and
    `TimeOfDay.Hours` is just `Hour`.
- **SQLite only:** the first probe found SQLite translates no member of `DateTimeOffset`, `TimeOnly` or `TimeSpan`, so
  `Portable` allows none of them. Projects that use SQLite only in tests asked for wider presets.
- **The docs claimed something untested:** they said such a value "can still be selected and compared", but whole
  values had never been probed.
**Decision:**
1. **`MemberContext(Type, Property, Source, SourceType)` is public.** `Allows(MemberContext)`,
   `Except(Func<MemberContext, bool>)` and `Only(Func<MemberContext, bool>)` sit next to the `(Type, PropertyInfo)`
   overloads; a lambda's parameter count picks the overload.
   - `Source` is the property the value was read from, `SourceType` the type it was read on. Both are null on the root,
     after a function or after a literal.
   - Inside a path, the source is the previous segment. Across `|` and out of a parenthesized group, it's the last
     property of the path before. The generic `Chain` records that before parsing a path part, and
     `GetPropertyType` reads it.
   - A path remembers its last property in a `ConditionalWeakTable`, only while a filter is active. So record
     equality and plain parses are untouched.
   - In the tree, a node's source is its parent.
2. **`Portable` is one date/time member deep.** A member of one of the five types can't be read from a value that
   another member of those types produced. The error says why: "… is not allowed after 'Date'." `CreatedAt.Date`
   stays, which keeps the most useful member. Rejected alternatives: hiding `Date` and `TimeOfDay` instead, or
   probing and allow-listing chain by chain.
3. **Provider presets** in the EF add-on: `ProviderMemberFilters.Sqlite`, `.SqlServer` and `.PostgreSql`, plus
   `For(DbContext)` and `For(string providerName)`. An unknown provider throws `NotSupportedException` and points to
   `Portable`.
   - They're built from the public typed API (`Only<T>` and a context `Except`), so they show it works for a
     package outside PropertySelectors.
   - Each preset allows a member if it gives the right rows on that provider through a plain and a nullable column,
     and each is one member deep. The contents are in query-shaper.md.
   - Out on the provider where they fail: `Second` on PostgreSQL (it rounds), `TimeOfDay` on SQLite (wrong rows),
     `Ticks`, and `DayOfWeek` on SQL Server.
4. **Whole values aren't members, so no filter restricts them.** They're probed and documented. On SQLite,
   `DateTimeOffset` and `TimeSpan` support only `==`: `>` and `<` aren't translated, and ordering throws
   `NotSupportedException`. Everything else (`==`, `>`, `<`, ordering on all five types) works on all three providers.
5. **What the provider tests pin, per provider:**
   - every path in the filtered tree, for `Portable` and for the preset, filters correctly;
   - every two-step chain the filter accepts, dotted and piped, filters correctly;
   - the preset allows exactly the members that pass on columns, so an EF update that changes what translates fails
     in either direction;
   - `Portable` is exactly what all three presets allow;
   - whole values behave as documented.
**Considered:**
- **Per-pair rules** (hide `Hour` only after `Date` on SQL Server). They'd be precise, but every new pair needs
  probing, and the pairs it would allow are all useless.
- **Keeping the chain rule internal**, with `InternalsVisibleTo` for the EF package. Cross-package internals couple
  the versions, and the same kind of rule is useful to callers.
**Consequence:**
- **Breaking against 042, before any release:** `Portable` now rejects `CreatedAt.Date.Year` and similar chains.
- Members read from a function result are checked by type only, and no probe covers them.
- Tests:
  - 21 more in `MemberFilterTests`: chains through `.`, `|`, groups, arguments and arithmetic; what a context
    predicate sees; context rules; no leaking across functions or parses; the tree.
  - The provider tests: 27 in all, 8 per provider plus 3 that need no database.

### 045: An order on a type the database can't sort is a request error (2026-11-27)
A query-shaper decision: see [its record](https://github.com/steverzag/query-shaper/blob/main/docs/decisions.md).

### 046: A cap on the number of filters, groups included (2026-11-27)
A query-shaper decision: see [its record](https://github.com/steverzag/query-shaper/blob/main/docs/decisions.md).

### 047: A hidden member is reported like a missing one (2026-11-27)
A query-shaper decision: see [its record](https://github.com/steverzag/query-shaper/blob/main/docs/decisions.md).

### 048: Caps on orders, search length and list values (2026-11-27)
A query-shaper decision: see [its record](https://github.com/steverzag/query-shaper/blob/main/docs/decisions.md).

### 049: The public API audit: what stays public, and how the surface is locked (2026-11-27)
**Status:** accepted; implemented (2026-11-27). Point 6 revised the same day: SDK package validation from the first release instead of the analyzer.
**Context:** the three library packages expose about 108 public types (PropertySelectors 66, QueryShaper 37, the
EF add-on 5). Nothing records which ones are meant to be public, and it isn't consistent. The aggregation, element,
ordering and arithmetic selector classes are public, while math, string and date are internal. Helpers such as
`TypesExtensions.GetPropertyType` (an extension method on `System.Type`) leak into consumers' IntelliSense. Some types
are dead. Nothing is generated as XML documentation, and nothing stops the surface from drifting once it ships.
**Decision:**
1. **A type is public only if one of three audiences needs it:**
   - callers: they parse selectors, use the catalog and the metadata tree, and call the QueryShaper extensions and
     `IQueryShaper`;
   - extension authors: they register their own functions (`FunctionPropertySelector`, `[SelectorToken]`,
     `IFunctionSignatures`, `FunctionSignature`, `ArgumentConstraint`, and the helpers a function needs to build its
     expression);
   - QueryShaper: as a sibling package it uses only PropertySelectors' public API.

   Everything else becomes internal.
2. **Every built-in selector class becomes internal**, including the aggregation, element, ordering and arithmetic
   records and their family bases (`ElementFunctionSelector<T>`, `OrderingFunctionSelector<T>`). The public way to
   reach a built-in function is its token and `FunctionCatalog`. The abstract bases `FunctionPropertySelector` /
   `FunctionPropertySelector<T>` stay public for extension authors.
3. **QueryShaper gets a small, curated public helper for building expressions, not `InternalsVisibleTo`.** This
   follows the reasoning against cross-package internals (044): the packages ship and version separately (037).
   - It covers what QueryShaper and extension authors use today: `CreateMemberAccess`, `ResolveArgument` and
     `TryGetEnumerableElementType`.
   - The rest of `ExpressionUtils` and all of `PropertySelectorUtils` and `TypesExtensions` become internal.
   - The helper's name and home are settled during the audit.
4. **Dead types are deleted:** `IGenericReturnerSelector<T>` (no uses), and QueryShaper's `FilterParameters` and
   `AggregateParameters` (no uses; `QueryRequest` replaces them). Types that are still used (`GroupByKeys`,
   `OrderParameters`, `SelectResult` and its parts) get a shape review during the audit, not just a visibility
   change. `ArgumentConstraint.Match` and `ConstraintMatch` (left open by 035) are settled the same way.
5. **Public types are sealed unless they are designed for inheritance.** Unsealing later doesn't break callers,
   but sealing later does. `SelectorDefaults` becomes `static`. Its token constants stay public: the grammar freezes
   tokens (032), so the compiler copying `const` values into callers is acceptable.
6. ~~**The surface is locked by `Microsoft.CodeAnalysis.PublicApiAnalyzers`**~~ **Revised 2026-11-27: SDK package
   validation from the first release instead.** The packages turn on `EnablePackageValidation`, with
   `PackageValidationBaselineVersion` set to the last published version, once `0.1.0-preview` exists. A pack then
   fails on a breaking change against that version. Reasons for dropping the analyzer:
   - Before the first release it protects no one: nothing has shipped, and 0.x may break (032).
   - There is one author, who reviews every change.
   - It would add several hundred lines of baseline files, and one more file to update with each API change.
   - Package validation is built into the SDK and needs no extra files or package.

   The cost: until the first release, nothing catches an accidental public change except review, and there is no
   text diff of API changes during development.
7. **XML docs are enforced:** `GenerateDocumentationFile` on, and CS1591 (a public member without XML docs) as an
   error, in the library projects only. Tests and `lab/` are untouched.
8. **Order of work:**
   1. Trim and seal PropertySelectors, then QueryShaper, then the EF add-on, with all tests green after each.
   2. Write the XML docs against the final surface.
   3. In Phase 5, after the first publish, turn on package validation (6).
**Considered:**
- **Keeping the built-in selector classes public**, so C# callers could build one without a string. The tokens and
  `ToGeneric<T>()` already cover that, and about 60 public records would freeze their constructors and properties.
- **`InternalsVisibleTo` from PropertySelectors to QueryShaper.** Less API to design, but QueryShaper would then
  depend on internals of a separately versioned package, so any internal refactoring could break it.
- **Relying on review alone to keep the surface stable.** It's cheap at first, but nothing catches an accidental
  public change. Accepted until the first release (see 6), then package validation takes over.
- **`Microsoft.CodeAnalysis.PublicApiAnalyzers`** (first chosen as 6, dropped the same day). It catches API changes
  from day one and shows each one as a diff in `PublicAPI.Unshipped.txt`, but before the first release its value is
  low (see 6).
**Consequence:** breaking for anyone who used the classes that become internal or are deleted. Nothing has shipped,
so that is acceptable before `0.1.0-preview`. Tests that use internals keep working through the existing
`InternalsVisibleTo` for the test projects. A QueryShaper test that uses a now-internal PropertySelectors type has to
go through the public helper.

### 050: The base search ignores case by default (2026-11-27)
A query-shaper decision: see [its record](https://github.com/steverzag/query-shaper/blob/main/docs/decisions.md).

### 051: A default order for paging, with the primary key as the EF fallback (2026-11-27)
A query-shaper decision: see [its record](https://github.com/steverzag/query-shaper/blob/main/docs/decisions.md).

### 052: A member filter per request, through a factory, added to the global one (2026-11-28)
A query-shaper decision: see [its record](https://github.com/steverzag/query-shaper/blob/main/docs/decisions.md).

### 053: `IMapper.Describe` exposes a map's members and selectors (2026-11-28)
A query-shaper decision: see [its record](https://github.com/steverzag/query-shaper/blob/main/docs/decisions.md).

### 054: The filter conditions each type accepts, as public API (2026-11-28)
A query-shaper decision: see [its record](https://github.com/steverzag/query-shaper/blob/main/docs/decisions.md).

### 055: A member filter narrowed to what the EF model maps (2026-11-28)
A query-shaper decision: see [its record](https://github.com/steverzag/query-shaper/blob/main/docs/decisions.md).

### 056: `ROUND` with digits on a `double` goes through `numeric` on PostgreSQL (2026-11-28)
**Status:** accepted; implemented (2026-11-28).
**Context:** `$FN_MATH_ROUND(n)` on a `double`, `float` or integer builds `Math.Round(double, int)`. PostgreSQL has
`round(numeric, int)` but no `round(double precision, int)`, so Npgsql can't translate it, and rounding an average
(`Reviews.Stars|$FN_AGGR_AVG|$FN_MATH_ROUND(2)`) was a 500 (Shapely Shop finding 2). `property-selectors.md` claimed
ROUND translated exactly on PostgreSQL, which held for `decimal` only. A probe over every math function on `double`,
`float`, `decimal` and `int` found exactly two gaps: that overload on PostgreSQL, and the four rounding functions on a
`decimal` on SQLite (already covered by `UseDecimalMathAsDouble`, 024). SQL Server translates everything.
**Decision:**
1. **`UseDoubleRoundingAsDecimal()`** in the EF add-on, a query interceptor beside `UseDecimalMathAsDouble`. It
   rewrites `Math.Round(double, int)` to `(double)Math.Round((decimal)x, n)`, which PostgreSQL runs as
   `round(x::numeric, n)::double precision`. No other call is touched.
2. **It checks the provider itself** and does nothing unless the context is Npgsql. On SQL Server a cast to
   `decimal` defaults to two decimal places, and on SQLite `decimal` rounding doesn't translate, so registering it
   there by mistake would do harm; it's safer to make it a no-op than to rely on the docs.
3. **Rounding semantics follow the database.** In `numeric`, PostgreSQL rounds a half away from zero, as SQL Server and
   SQLite do for this case; .NET rounds to even. Documented, not changed.
4. **The provider matrix is pinned** (`MathTranslationProviderTests`): the exact set of failing selectors with no
   fallback, and with this one, on all three providers, plus the SQL and the rounded values.
**Considered:**
- **Rounding through `decimal` in the core for every provider.** It breaks SQLite, and the core can't see the provider
  (006).
- **A cast function (`$FN_CONVERT_DECIMAL`).** A grammar change, and every client would have to know when to use it.
- **A guard that turns the call into a 400.** Better than a 500, but the request still doesn't work.
**Note:** EF caches a query by its original expression, before interceptors run, so a rewrite is shared by every
context that shares EF's internal service provider. The provider tests give a context with an interceptor its own
service provider for that reason; an app should register a fallback for every context of a type.
**Consequence:** additive. Tests: 5 per provider in `MathTranslationProviderTests` (15 in all).

### 057: `filter.Next` answers "what can follow this selector?" (2026-11-28)
**Status:** accepted; implemented (2026-11-29).
**Context:** a UI that autocompletes selectors combines `PropertiesExplorer<T>` (paths from the root) with
`FunctionCatalog.After(Type)` (functions after a `|`). That covers `Reviews.Stars|$FN_AGGR_AVG|$FN_MATH_ROUND(2)`,
but nothing lists the members that can follow a function whose result is an object: after `Reviews|$FN_ELM_FIRST|`
the grammar accepts `Stars` and `Customer.Name`, and `FunctionCatalog.After(typeof(ProductReview))` lists only
`$FN_COALESCE`. Exploring the result type needs a second `PropertiesExplorer<T>` made with `MakeGenericMethod`, and
the member filter then sees another root, so it checks a different `MemberContext` than the parse does. The tree
also ends early where a UI doesn't expect it: each level under a collection counts against `maxDepth`, and a type
already on the way down is a leaf (`Order.Lines` has no children). The Shapely Shop demo (finding 18) matched result
types by their display name and got nothing for a custom function whose `ResultType` returns `null`. Design note A
puts this before a grid catalog; it needed a per-call filter, which 052 added.
**Decision:**
1. **One completion call on `MemberFilter`**, next to `filter.Parse<T>`: `filter.Next<T>(string prefix)` and
   `filter.Next(Type root, string prefix)`, in the core (`Steverzag.PropertySelectors`). `MemberFilter.All.Next<T>(…)`
   is the unfiltered form. It answers one level: what can be written next, not a tree. `FunctionCatalog` and
   `PropertiesExplorer` point to it.
2. **The prefix is split at its last top-level `|` or `.`** (outside parentheses and string literals). The part before
   it is parsed under the filter. The part after it is returned as `Partial` and **doesn't narrow the lists**: the UI
   matches it against the candidates' `Name` and replaces it with the chosen `Text` or token. An empty prefix, or one
   with no separator, asks about the root. A prefix that doesn't parse throws the filtered parse's
   `SelectorParseException`, so a hidden member in the prefix reads as "not found" (047).
3. **The chain's type comes from the parse**, falling back to the built expression's type, never from a function's
   declared result type. So after `Deleted|$FN_COALESCE(Created)|`, whose catalog `ResultType` is `null`, the members
   of `DateTime` are offered, and no client matches type names as text.
4. **What is listed:**
   - after `|`: the members the parser accepts there, and `FunctionCatalog.After(chainType)` (generic form only);
   - after `.`: members only (a function can't follow a `.`); after a function, `.` lists nothing;
   - at the root: the root's members.
   Members are those of the chain type's element (for a collection) or underlying type (for a nullable value), without
   indexers, and a member is listed **exactly when `prefix + separator + member` parses under the filter**, so the
   filter sees the same `MemberContext`, with the piped source, as a real request. `Separator` says which one was used.
5. **Result shape** (`Steverzag.PropertySelectors.MetaData`):
   - `SelectorContinuations(Prefix, Separator, Partial, ChainType, Members, Functions)`, with `ElementType` and
     `IsCollection` for `ChainType`. `Prefix` and `Partial` are the text as written; `ChainType` is `null` at the root.
   - `MemberContinuation(Name, Text, MemberType, ChainType)`, with `ElementType` and `IsCollection` for `ChainType`.
     `Text` is escaped when the name reads as a literal (`@True`). `MemberType` is the property's own type (`Stars`
     is `int`); `ChainType` is what the prefix with the member builds (`Reviews.Stars` is `IEnumerable<int>`). Both
     are named for what they cover, so finding 16's `SelectorType`/`Type` mix-up isn't repeated, whatever 16 decides.
   - `SelectorSeparator { None, Pipe, Dot }`.
   - `FunctionMatch` is reused. It already carries the CLR `ResultType`, so the demo's ask for one was a docs point.
6. **Agreement test.** A walk from the root, three levels deep through `|` and `.`, under a filter, parses every
   listed member and every listed function that takes no arguments, checks each member's `ChainType` against the
   parse, and checks that the hidden member never appears. Listing members without the filter's check failed 3 tests.
**Considered:**
- **Members in `FunctionCatalog.After(Type, filter)`, or a sibling `MembersAfter(Type, filter)`.** Smaller, but a type
  alone can't give the filter the piped source (`Replacement|Price` vs `Price` on the root), so it would allow members
  the parse rejects, and the client still has to know the chain's type.
- **A static `SelectorCompletion.Next<T>(prefix, filter)`** beside `FunctionCatalog`. Easier to find there, but
  `filter.Parse<T>` sets the pattern, and the filter is required anyway.
- **Narrowing by `Partial` in the library.** Saves the UI a filter, but matching rules (prefix vs fuzzy, case) are UI
  choices; matching on `Name` avoids redoing the escaping rules.
- **A non-generic `PropertiesExplorer.Explore(Type root, depth, filter)`.** Removes `MakeGenericMethod` but keeps the
  wrong `MemberContext` and the depth and visited-type limits; `Next` makes it unnecessary. It stays possible later.
- **Fixing the tree** (not counting levels under a collection, expanding visited types). A UI that completes step by
  step doesn't need a deep tree, and changing what the tree returns is a behaviour change at 0.1. Left for
  `Describe<T>`, which has to settle depth anyway.
- **On `IQueryShaper`**, so a factory-created shaper (052) applies its own filter. Breaking for implementers, and the
  filter is a `PropertySelectors` concept. The QueryShaper side belongs to `Describe<T>`.
**Not in this decision:**
- **Completion inside function arguments** (`$FN_ORDER_DESC(Cre`), inside a string literal, and in arithmetic
  (`Price * Pri`). Arguments resolve against the root (031.1) or the element (`ArgumentScope.TargetElement`), so the
  same split can cover them later. Such a prefix throws `ArgumentException` (`ParamName` `prefix`) for now; additive.
- **`shaper.Describe<T>(filter)`** (the map-free description, with conditions per field from `FilterConditions`,
  which lives in QueryShaper). It can be built on `Next` and decides depth and the collection-node question there.
- **Getting the effective filter of a factory-created shaper.** A server passes its own composed filter
  (`globalFilter.Only(c => roleFilter.Allows(c))`, as 052 composes it). If that proves error-prone, `Describe<T>`
  carries the filter instead.
- **Display names for functions** (the roadmap's idea from the demo's UI).
**Consequence:** additive; package validation passes. A call parses the prefix once and each candidate member once;
no cache, since filters have no identity to key by. Tests: 21 in `SelectorCompletionTests`. Documented in
`property-selectors.md` → "Metadata for UIs".

### 058: `shaper.DescribeFields<T>()` describes what a shaper lets a client send, without a map (2026-11-29)
A query-shaper decision: see [its record](https://github.com/steverzag/query-shaper/blob/main/docs/decisions.md).

### 059: `shaper.DescribeColumns<TIn, TOut>()` says what a caller can do with each mapped column (2026-11-29)
A query-shaper decision: see [its record](https://github.com/steverzag/query-shaper/blob/main/docs/decisions.md).

### 060: A configured search looks only in the lookups the shaper's member filter allows (2026-11-29)
A query-shaper decision: see [its record](https://github.com/steverzag/query-shaper/blob/main/docs/decisions.md).

### 061: `SelectorType` becomes `PartType` on a selector and `Type` on a tree node (2026-11-29)
**Status:** accepted; implemented (2026-11-29).
**Context:** `SelectorBase.SelectorType` is the type one part of the chain declares, `SelectorBase.Type` the type of
the whole chain from that part on, and `SelectorsMetaDataTree.SelectorType` the type of the whole path. The same name
meant a part on one type and a whole path on the other, and next to `Type` it read as "the selector's type". The
Shapely Shop demo read the wrong one (finding 16). Newer API already avoids it: `MemberType` / `ChainType` in 057
and 058.
**Decision:**
1. **`SelectorBase.SelectorType` → `PartType`.** Still `virtual` with an `internal init`; the XML docs give an example
   (`Phones|$FN_AGGR_COUNT`: `List<Phone>` and `int`) and point each property at the other. The internal
   `InitSelectorTypeToApply` became `InitPartType`.
2. **`SelectorBase.Type` keeps its name.** It's what almost every caller wants, it's the name the docs and 018 use
   ("declared type"), and the parts are an implementation detail most callers never walk.
3. **`SelectorsMetaDataTree.SelectorType` → `Type`**, which is what it always meant (the whole path's type), and now
   matches `SelectorBase.Type` and the node's own `TypeName`.
4. **No obsolete aliases.** Pre-0.1, breaks are allowed in a minor (032), and an `[Obsolete] SelectorType` would keep
   the confusing name in IntelliSense. Listed under **Breaking**; the two CP0002 errors are baseline-suppressed.
**Considered:**
- **`Type` → `ChainType`** too, to match 057/058. Consistent, but it breaks the member most callers use, and on a
  selector "the type" unqualified already means the whole chain.
- **Docs only.** No break, but the name stays easy to misread, and 0.1 is the cheapest time to change it.
- **`DeclaredType`** for the part. The docs call `Type` the declared type, so it would move the confusion, not end it.
**Consequence:** breaking for code that read either `SelectorType`. No behaviour change. Tests renamed (no new ones):
the existing type assertions now read `PartType` or the tree's `Type`.

### 062: A filter's `field` is checked by the shaper, like an order's (2026-11-29)
A query-shaper decision: see [its record](https://github.com/steverzag/query-shaper/blob/main/docs/decisions.md).

### 063: `AGGR_SUM`, `AVG`, `MIN` and `MAX` take a value computed per element (2026-11-29)
**Status:** accepted; implemented (2026-11-29).
**Context:** an aggregate could only run over a path, so an order's total (`SUM(quantity * unit_price)`) or an average
of a per-row function couldn't be written, over a collection navigation or on a group: `(Quantity * UnitPrice)|$FN_AGGR_SUM`
fails because `Quantity` is the whole column. The Shapely Shop demo added `SUMOF`/`AVGOF` through the extension API with
`ArgumentScope.TargetElement` (finding 11).
**Decision:**
1. **One overload each, with one argument**, on `AGGR_SUM`, `AGGR_AVG`, `AGGR_MIN` and `AGGR_MAX`:
   `Lines|$FN_AGGR_SUM(Quantity * UnitPrice)`. The four functions are now `ArgumentScope.TargetElement`, so the
   argument is typed and built on the element, as an ordering key is. The forms without an argument are unchanged;
   the scope only applies to arguments, and they had none.
2. **Built as `Select` then the existing aggregate**: `target.Select(x => arg).Sum()`, with `MIN`/`MAX`/`AVG`'s lift to
   nullable folded into the same lambda. So the result types and the empty-collection rule are 014's with the
   argument's type in place of the element type.
3. **The argument's constraint.** `SUM`/`AVG`: `int`, `long`, `float`, `double`, `decimal` or nullable, the types
   `Enumerable.Sum` has an overload for ("an int, long, float, double or decimal"); a `short` is rejected when parsed
   and can be widened with arithmetic. `MIN`/`MAX`: any value, as without an argument. The target of the new overload is
   any collection, since the element needn't be numeric.
4. **`COUNT` gets no overload.** `COUNT(predicate)` is a "count where", a different function.
**Considered:**
- **New tokens (`AGGR_SUMOF`, …)**, as in the demo. No overloading, but two names for one idea, and `FunctionCatalog`
  UIs would show both.
- **Making `(Quantity * UnitPrice)|$FN_AGGR_SUM` work** by lifting arithmetic over collections. It changes what
  existing text means (an error today, but the rule "a path under a collection is a collection" would get an
  exception) and it doesn't cover per-element functions.
- **Promoting `short`/`byte` to `int`** for `SUM`. C# doesn't, and `Stock * 1` is short to write.
**Consequence:** additive under the grammar contract (032.2), since the new text was rejected; internal types only,
so package validation passes. `FunctionCatalog.After(List<string>)` now lists `SUM`/`AVG` with an argument.
Translation checked on SQLite, SQL Server and PostgreSQL for `int`, `long`, `float`, `double`, `decimal`, nullable
`decimal` and a piped `ROUND` after the aggregate. Tests: 22 in `ElementArgumentAggregationTests`, 4 in
`ElementArgumentAggregateTests` (SQLite, group and navigation), 27 in `ElementArgumentAggregateProviderTests`; 3 existing
tests updated (`SUM(Id)` is no longer an argument-count error; two catalog/description tests pick the overload).
Found on the way: `ApplyGrouping` on a LINQ-to-objects source puts every row in its own group, because `GroupByKeys`
compares by reference (EF translates the key, so databases are unaffected). Fixed the same day: `GroupByKeys` now
is a `sealed record`, so its slots compare by value.

### 064: Grouped requests from clients, through `IQueryShaper.ApplyGrouped` (2026-11-29)
A query-shaper decision: see [its record](https://github.com/steverzag/query-shaper/blob/main/docs/decisions.md).

### 065: Date differences are `double` per unit; SQL Server and SQLite get an EF fallback (2026-11-29)
**Status:** accepted; implemented (2026-11-29).
**Context:** the date catalog had no difference, and arithmetic on dates is rejected (027), so "orders that took more
than 3 days to ship" or "days since delivery" couldn't be written. The Shapely Shop demo added `$FN_SHOP_DT_DIFFDAYS`
(`(end - start).TotalDays` as a `double`) through the extension API (finding 6). It also couldn't write an age on a
`DateTimeOffset` column, because `DT_NOW` and `DT_UTCNOW` are `DateTime`. A probe on SQLite, SQL Server and PostgreSQL
found that **only PostgreSQL translates a date subtraction** (`date_part('epoch', a - b) / 86400.0`, exact, for
`DateTime`, `DateTimeOffset` and `DateOnly.DayNumber`). SQL Server and SQLite translate none of `(a - b).TotalX`,
`.Days`, a `TimeSpan` comparison or `DayNumber`. What they do translate: on SQL Server, `EF.Functions.DateDiffMinute`
and `DateDiffMicrosecond` (exact when combined; `DateDiffSecond` alone overflows past 68 years) and `DateDiffDay` on
`DateOnly`; on SQLite, `DateTime.Ticks` through `julianday()` (about a millisecond), and nothing for `DateTimeOffset`
or `DateOnly`.
**Decision:**
1. **Four functions, one per unit:** `DT_DIFFDAYS`, `DT_DIFFHOURS`, `DT_DIFFMINUTES`, `DT_DIFFSECONDS`. The piped value
   is the end: `End|$FN_DT_DIFFDAYS(Start)` ≡ `$FN_DT_DIFFDAYS(End, Start)` is `End − Start`, negative when the end
   comes first (the demo's order, and C#'s).
2. **The result is a `double`**, the elapsed time with fractions (`TimeSpan.TotalDays` and friends), and `double?` if
   either side is nullable, `null` when either is. Not a `TimeSpan` (the roadmap's first idea): `TimeSpan` has no
   filter branch, no parts, no literal, and SQL Server and SQLite translate no `TimeSpan` arithmetic or comparison, so
   a `TimeSpan` result would work on PostgreSQL only. A `TimeSpan`-returning difference can be added later when that
   sub-family exists.
3. **Types:** two `DateTime`, two `DateTimeOffset` (compared as instants) or two `DateOnly` (whole days through
   `DayNumber`, times 24, 1,440 or 86,400 for the other units). One overload per type, so mixing types (a `DateTime`
   with a `DateTimeOffset`) is rejected when parsed. `TimeOnly` isn't accepted, since a time of day has no direction
   across midnight.
4. **`DT_NOWOFFSET` and `DT_UTCNOWOFFSET`**, `DateTimeOffset.Now` and `UtcNow`, for an age on a `DateTimeOffset`
   column. They're new tokens, since a function without arguments can't overload on its result type.
5. **The core builds the .NET expression** (`(end - start).TotalDays`), which runs in memory and on PostgreSQL. The EF
   add-on gets **`UseDateDifferenceTranslation()`**, an opt-in query interceptor like 024's and 056's: on SQL Server
   `DATEDIFF(minute)` × 60 plus `DATEDIFF(microsecond)` over the remainder, and `DATEDIFF(day)` for `DateOnly`; on
   SQLite, `Ticks` for `DateTime`. It does nothing elsewhere. The add-on doesn't reference the SQL Server provider, so
   it finds `EF.Functions.DateDiff*` by reflection, only when the context's provider is SQL Server.
6. **The arithmetic error for `End - Start`** on two dates names the function (027's consequence).
**Considered:**
- **One `DT_DIFF(unit, a, b)`** with a unit argument: one token, but the unit is a string literal that `FunctionCatalog`
  can't describe, and the type of the answer would depend on a value.
- **Boundary counts like SQL Server's `DATEDIFF`** (23:59 to 00:01 is 1 day): what SQL users sometimes expect, but not
  what .NET or PostgreSQL compute, and it can't be made to agree across providers. `DT_DIFFDAYS` on two `DateOnly` is
  that count already, and `End.Date|$FN_DT_DIFFDAYS(Start.Date)` gives it for a `DateTime`.
- **A marker method translated by an EF plugin** (`IMethodCallTranslatorPlugin`), which could emit `julianday()` for
  `DateTimeOffset` on SQLite: more machinery (an options extension and SQL expression factories per provider), and an
  app without the add-on would then fail on every provider, PostgreSQL included.
**Consequence:** additive; package validation passes for all three packages. Not done from finding 6: the extension API
notes (a one-call registration, and a custom-function example written only against public API), left on the roadmap.
SQLite still can't compute a difference on `DateTimeOffset` or `DateOnly`; it joins the SQLite `DateTimeOffset` guard
follow-up from finding 3. On PostgreSQL, `DT_NOW` against a UTC column and `DT_NOWOFFSET` fail (pinned; use the
`UTC` forms). Tests: 100 in `DateDifferenceSelectorTests`, 192 in `DateDifferenceProviderTests` (64 per provider, a new
`Span` entity in the provider model).

### 066: Weeks are elapsed; months and years are complete calendar units (2026-11-29)
**Status:** accepted; implemented (2026-11-29).
**Context:** 065 covered days to seconds. Weeks have a fixed length, but months and years don't, so .NET has no
`TotalMonths` and "months between two dates" has more than one meaning: calendar boundaries crossed (SQL Server's
`DATEDIFF(month)`: Jan 31 to Feb 1 is 1), complete units elapsed (an age or a tenure: Jan 31 to Feb 28 is 0), or a
fraction with no standard definition. Filters like "customers 18 or older" or "subscriptions running 12+ months" need
complete units.
**Decision:**
1. **`DT_DIFFWEEKS`** is the day difference / 7, a `double`, like 065's functions and through the same fallback.
2. **`DT_DIFFMONTHS` and `DT_DIFFYEARS` count complete units, as an `int`** (`int?` with a nullable side, as 065):
   `(end.Year − start.Year) × 12 + (end.Month − start.Month)`, less one while the end's day of the month and time of day
   haven't reached the start's (for a negative span, plus one while the start's haven't reached the end's, so it
   counts toward zero). Years are complete months / 12. Same piped form and types as 065.
3. **The rule compares the day and time of day, not `start.AddMonths(n) ≤ end`.** So a Feb 29 start completes its
   year on Mar 1 in a non-leap year, and Jan 31 to Feb 28 is 0 months; PostgreSQL's `age()` agrees. .NET's `AddMonths`
   clamps to the month's last day (Feb 28), but SQLite's date modifiers overflow instead (Jan 31 + 1 month is Mar 3), so
   an `AddMonths` form wouldn't agree across providers.
4. **A `DateOnly` compares days only. A `DateTimeOffset` is read through `UtcDateTime`**, so two values in different
   offsets are compared on one calendar.
5. **Built from date parts** (`Year`, `Month`, `Day`, `TimeOfDay`), which PostgreSQL translates for all three types and
   every provider translates for `DateOnly`. Two gaps go to `UseDateDifferenceTranslation()`: SQL Server has no
   `UtcDateTime`, so the fallback reads a `DateTimeOffset`'s parts through `EF.Functions.AtTimeZone(x, "UTC")`; SQLite
   doesn't translate `TimeOfDay`, so it compares two of them as ticks since midnight (`x.Ticks - x.Date.Ticks`).
   SQLite still has nothing for `DateTimeOffset`.
**Considered:**
- **Calendar boundaries (`DATEDIFF` style).** Simpler, and one SQL function on SQL Server, but an age computed that way
  is a year too high until the birthday. It can be added later under its own tokens if asked for.
- **A fractional month** (days / 30.44, or the fraction of the end's month). No definition that users and databases
  share.
**Consequence:** additive; package validation passes for all three packages. Tests: 35 more in
`DateDifferenceSelectorTests` (135), and `DateDifferenceProviderTests` now has 108 per provider (324), with five more
`Span` rows for the calendar cases (Jan 31 to Feb 28, Feb 29 to Feb 28 and Mar 1, an hour short of two months, a
negative span), offsets that differ between start and end, and months/years with and without the fallback.

### 067: An opt-in accent-insensitive search, folded by the EF add-on (2026-11-29)
A query-shaper decision: see [its record](https://github.com/steverzag/query-shaper/blob/main/docs/decisions.md).

### 068: A custom function can be registered from its table alone (2026-11-29)
**Status:** accepted; implemented (2026-11-29).
**Context:** a custom function took one signature table and two records that differ only by genericity, each with
`[SelectorToken]`, `IFunctionSignatures` and two constructors (019, 034). The Shapely Shop demo found that boilerplate
(finding 6) and that the docs' `$FN_ACME_CLAMP` example used internal helpers (`ResultTypes.Fixed`,
`Implementations.*`) a consumer can't call.
**Decision:**
1. **`SelectorRegistry.Register(token, signatures, options)`**, beside the type-based `Register` and `RegisterAssembly`.
   The table is copied. The function parses in both forms through internal `TableFunctionSelector<T>` /
   `TableFunctionSelector` records that carry the token and the table; nothing else about parsing, overload
   resolution, errors or `ToString` changes.
2. **`FunctionOptions`**, a record with the attribute's settings (`Piped`, `PipedHint`, `Arguments`, `Category`), so
   options can be added later without breaking callers, which an optional parameter list wouldn't allow.
3. **Registering again** with equal signatures (the same `FunctionSignature` instances) and equal options does nothing.
   A different table, a token already held by selector types, or selector types for a token held by a table throws
   `InvalidOperationException`, as a type conflict does.
4. `FunctionCatalog` describes a table function from its options, with both forms available.
5. The docs' example is rewritten against public API only (`$FN_ACME_PERCENT`), and `TableRegistrationTests` registers
   the same function.
**Considered:**
- **A source generator** for the two records: no runtime change, but a second package to ship and maintain before
  0.1, and the records would still exist. Phase 6 already has a generator for discovery.
- **Making `ResultTypes` public:** a one-line lambda (`(_, _) => typeof(double)`) says the same, so the example uses
  that.
**Consequence:** additive; package validation passes. A table function's selectors are all one internal type, so code
that told functions apart by `GetType()` can't; use the token (`FunctionCatalog`, `PlainValue`). 21 tests in
`TableRegistrationTests`.

### 069: Completion inside function arguments, string literals and arithmetic (2026-11-29)
**Status:** accepted; implemented (2026-11-29).
**Context:** `filter.Next<T>(prefix)` (057) threw `ArgumentException` when the text ended inside function arguments
(`Reviews|$FN_ORDER_DESC(Cre`), a string literal or arithmetic (`Price * Pri`). Those are the places a grid's
expression editor spends most of its time, and per-element aggregate arguments (063,
`Lines|$FN_AGGR_SUM(Quantity * UnitPrice)`) made them more common.
**Decision:**
1. **Complete the selector the text ends in.** One scan keeps a stack of open parentheses (a function call when a
   `$` token comes right before the `(`, otherwise a group). The selector being completed starts after the innermost
   `(`, `,` or `+ - * /` (not the sign of an exponent, as in `1e-3`), and it is completed exactly as 057 completes a
   whole selector: split at its last top-level `|` or `.`, the head parsed under the filter, each member listed only
   when it parses there.
2. **Its root is the scope the parser would use.** An operand and a group's content are read against the root, as
   the arithmetic parser reads them. An argument is read against the function's `ArgumentScope`: the scope root
   (which, inside an argument, is that argument's own scope) or, for `TargetElement` (ordering, aggregates), the
   element of the function's target: the piped value, or the scope root for a call at the head of a chain. The parser
   parses arguments as standalone selectors of that type under the same filter, with no piped source, so the members
   listed are those a request would accept.
3. **`SelectorContinuations.Argument`** (`SelectorArgument(Function, Index, ScopeType, Constraints)`) names the
   innermost open function: the argument's index as written, its scope, and the constraints at that position across
   the overloads, with the piped value counted for `PipedForm.FirstArgument`. Init-only properties, not new positional
   parameters, so the record's constructor and `Deconstruct` don't change.
4. **Nothing is offered** where only a literal fits (every constraint `IsLiteral`, e.g. `$FN_ELM_ATINDEX(`), where the
   scope isn't known (a `TargetElement` function on a non-collection, or a function with no generic form), and inside
   a string literal, which sets `InStringLiteral` with the text after the quote as `Partial`.
5. **What is checked:** the selector being completed, and for each open function its token ("Unknown function") and
   its piped value, which throw `SelectorParseException`. Earlier, complete arguments aren't parsed; the whole
   selector checks them when it's sent.
**Considered:**
- **Checking each member by closing the text** (`…(Stars)` with the missing `)` added) and parsing the whole
  selector: closest to a real request, but an incomplete call fails for its argument count or types
  (`$FN_DT_DIFFDAYS(Sta` needs a second argument), so most candidates would be dropped.
- **Filtering members by the position's constraints:** a member can lead to a matching value (`Customer.` then
  `Age`), so only literal-only positions are emptied; the constraints are returned for the UI to use.
**Consequence:** additive: those inputs threw before, and package validation passes. The old "not supported yet" test
is replaced by 21 tests in `NestedSelectorCompletionTests`.

### 070: No ASP.NET endpoint package; the app serves the description (2026-12-01)
A query-shaper decision: see [its record](https://github.com/steverzag/query-shaper/blob/main/docs/decisions.md).

### 071: Filter conditions a provider can't run are a request error (2026-12-01)
A query-shaper decision: see [its record](https://github.com/steverzag/query-shaper/blob/main/docs/decisions.md).

### 072: `TimeSpan` lists are one scalar parameter per value (2026-12-01)
A query-shaper decision: see [its record](https://github.com/steverzag/query-shaper/blob/main/docs/decisions.md).

### 073: Where nulls go in an order is server configuration (2026-12-01)
A query-shaper decision: see [its record](https://github.com/steverzag/query-shaper/blob/main/docs/decisions.md).

### 074: A grouped request's page has its own caps (2026-12-01)
A query-shaper decision: see [its record](https://github.com/steverzag/query-shaper/blob/main/docs/decisions.md).

### 075: Selector completion on the shaper (2026-12-01)
A query-shaper decision: see [its record](https://github.com/steverzag/query-shaper/blob/main/docs/decisions.md).

### 076: Null propagates through a selector chain (2026-12-01)
**Status:** accepted; implemented (2026-12-01).
**Context:** Shapely Shop findings N4 and N6. A selector's type said "never null" where SQL returned NULL: a math or
`DT_ADD*` function on a nullable value (`…|$FN_AGGR_AVG|$FN_MATH_ROUND(2)` was `double`), a value behind an optional
navigation (`Shipment.ShippedAt`). So `OrderNulls` (073) skipped them, `IsEmpty` wasn't offered or meant "equals 0", and
the descriptions reported the wrong type. A probe of 35 selectors on SQLite and in memory showed the same in more
places: string functions on a nullable string, a member after `ELM_FIRST` on objects, nullable math and date-add
arguments. SQL gave NULL every time; in memory each one threw (`InvalidOperationException` or
`NullReferenceException`). Arithmetic, date parts on a nullable struct (`Deleted.Year`) and `DT_DIFF*` already lifted.
**Decision:**
1. Null propagates like C#'s `?.`: a step whose input can be null gives null, and a value result becomes nullable. The
   declared type (parse), the built type and the value agree, and match SQL.
2. "Can be null" is: a `Nullable<T>`; a property whose C# nullable annotation says so (`Category? Parent`,
   `string? Description`), read with `NullabilityInfoContext`; anything read through one; and `ELM_FIRST` / `ELM_LAST` /
   `ELM_AT` on a collection of objects. Unannotated code counts as not null, so it keeps today's types. Collections
   aren't lifted; a value read inside a collection's elements is lifted only by its own path (`Parts.Next.Id` is
   `IEnumerable<int?>`).
3. A function that handles null itself says so (`HandlesNull` on `SelectorTokenAttribute` / `FunctionOptions`) and is
   called with the null: `COALESCE`, `STR_ISNULLOREMPTY`, `STR_ISNULLORWHITESPACE`, `STR_CONCAT`, `STR_COMPARE`,
   `MATH_MAX`, `MATH_MIN`, `DT_DIFF*`. Any other function, custom ones included, is resolved against the non-null type
   of a null-able piped value and its result is lifted.
4. Math functions and `DT_ADD*` also lift on a nullable argument, in their builders and declared types.
5. Built as a null check in front of the step (`x.P == null ? null : (int?)x.P.Id`); EF Core translates it on SQLite,
   SQL Server and PostgreSQL (`NullOrderProviderTests`).
**Considered:**
- **Fixing N6 alone (math functions):** the probe found the same bug in five more places; a second breaking release
  would follow.
- **Treating every reference as nullable:** would make every value behind a required navigation nullable. The
  annotations are what the model's author already wrote.
- **Lifting only in QueryShaper** (an `IsEmpty` that also tests the navigation): leaves the types wrong for
  descriptions, maps and in-memory evaluation.
**Consequence:** a grammar change under 032 (declared and built types), so PropertySelectors 0.3 and QueryShaper 0.4,
which pins its minor. Package validation passes (only additions to the API). Not covered: a nullable argument to a
string function (`STR_SUBSTRING(MaybeIndex)`) still throws in memory. Tests: 58 in `NullPropagationTests`, 7 in
`NullPropagationRequestTests`, 3 × 3 more in `NullOrderProviderTests`; six existing tests now expect the nullable
types.

### 077: Functions are written by name with `()`; the `$FN_` tokens are removed (2026-12-01)
**Status:** accepted (2026-12-01); spec written as grammar 0.4 in `property-selectors.md`, not implemented.
Supersedes the `$FN_` token form used since 003, the meaning of
the reserved `$` prefix (030.3) and the vendor-prefix advice (032.5).
**Context:** the `$FN_` prefix was chosen at the start. `$` because no C# property can start with it, so a function
could never be mistaken for a property; `FN_` to leave room for other `$` kinds (namespaces, static values such as an
enum argument). None of those turned out to be needed. What remains is a syntax that reads worse than LINQ: Shapely
Shop's UI converts `Reviews|$FN_ORDER_DESC(CreatedAt)|$FN_ELM_FIRST|Stars` to
`Reviews.OrderByDescending(CreatedAt).First().Stars` for people to read (`friendlySelectors.ts`, about 300 lines), and
section 6 of the roadmap lists the tokens as an adoption risk. The library has one consumer (the lab and the demo),
so the break is cheap now and expensive later.
**Decision:**
1. **A function is a name directly followed by `(`.** `()` is required, also with no arguments: `First()`,
   `Count()`, `UtcNow()`. A name is a C# identifier, matched case-sensitively, with the same case hint as properties
   (030.2): "Unknown function 'first'. Function names are case-sensitive: 'First'." A property never takes `(`, so
   the two can't be confused: `Phones|Count` is the list's `Count` property and `Phones|Count()` is the aggregate. A
   name followed by `(` is always a function, never a property lookup; an unregistered one is "Unknown function
   'Frist'". This is the guarantee `$` gave (030.3).
2. **`|` stays.** `.` navigates inside a path and `|` starts a selector on the piped value (022, 023); a function
   follows `|`. `.` after `)` is still rejected with the piped form: `First().Number` → "write 'First()|Number'". A
   literal can start a chain as before (`5|Sqrt()`), which a `.`-based call syntax couldn't give (`5.` is a malformed
   number).
3. **Everything else keeps its meaning:** arguments resolve against the scope root (031), the piped value is the
   first argument (016), the static form stays where it exists (`Coalesce(Nickname, Name)`, `Greatest(Price, 1)`), no
   space between a name and its `(` (`Round (2)` is rejected), `@` escapes a name as a property (`@First()` is "'('
   can't follow a property name"), and `:` stays reserved (031.2).
4. **`$` stays reserved** outside quoted strings, for a later use. Text in the old form gets a migration hint, not
   "Unknown function": "'$FN_ELM_FIRST' is the old syntax. Write 'First()'." Message wording isn't contract (032.4),
   so the hint can go at 1.0.
5. **A missing `()` gets a hint.** When a property isn't found and a function with that name exists: "Property
   'First' was not found on type 'List<Phone>'. To call the function, write 'First()'." The case it can't catch: the
   element type has a property with the function's name, and the path projects to it, as C# would.
6. **The names** follow one rule: a function that mirrors a .NET member takes that member's name; a name is invented
   only where .NET has none. The table is below. Built-ins can share a name as overloads (019) as long as no call is
   ambiguous. `MATH_MAX` / `MATH_MIN` become `Greatest` / `Least` (the SQL names they translate to): merging them with
   the aggregates would need the argument scope (031; aggregates and ordering resolve against the element) to vary
   per overload, and it's set per function.
7. **One owner per name, whatever the signature.** An overload added to someone else's name could change which
   overload an existing selector picks (019), so a name belongs to one registration:
   - Registering a name that's taken throws at startup, built-in or not. Registering the same table again does
     nothing, as today.
   - A name that differs from a registered one only by case is rejected, so the case hint has one answer.
   - `FunctionOptions.Replace = true` takes over a **built-in's** name explicitly: the app's function answers to it,
     and the built-in is unreachable in that process. It isn't allowed over another app registration; that clash is
     the app's own to fix.
   - Built-ins are registered before any app registration, so a clash is caught whatever the startup order.
   - A new built-in that takes a name an app registered makes that app's startup throw, with both fixes in the
     message: "'Percent' is now a built-in function. Rename yours, or register it with Replace = true to keep it."
     Never a silent change of meaning.
   - Packages expose their tables with a suggested name, and the app registers them, so the app chooses the name and
     two packages can't lock each other out. `RegisterAssembly` keeps the attribute's name; a package that wants its
     names to be the app's choice offers tables.
8. **Amends 032.5:** a new built-in name can now collide with an app's function, so it ships in a **minor** release,
   never a patch, and the CHANGELOG lists it under "New function names". A new overload on an existing built-in name
   stays additive under 032.3.
9. **Public API:** the `SelectorDefaults` constants hold the names (`SelectorDefaults.ElementFirst == "First"`);
   `FunctionStart` and `ComplexSelectorStart` go. `ToString()` writes names, always with `()`. Metadata and
   completions (`FunctionCatalog`, `SelectorContinuations`, `IMapper.Describe`, `DescribeColumns`) report names, and a
   completion inserts `Name(`. `SelectorRegistry.Register` takes a name.
10. **`STR_LENGTH` is removed.** Since 076, the `Length` property lifts through a nullable string
    (`Description.Length` is `int?`), so the function only duplicated it. `Name|Length` and `Name.Length` read the
    property.
11. **The date differences are `DiffDays` … `DiffYears`**, with the direction they have today (065, 066): the piped
    value is the end, the argument the start, so `ShippedAt|DiffDays(CreatedAt)` is `ShippedAt - CreatedAt` in days,
    the same as `DiffDays(ShippedAt, CreatedAt)`, and negative when the end comes first.
12. **Versions:** grammar 0.4; PropertySelectors `0.4.0`; QueryShaper and the EF add-on `0.5.0` (they pin the minor).
    Package validation needs suppressions for the removed and changed constants.

**Names:**

| Today | Name | Notes |
|---|---|---|
| `AGGR_COUNT` | `Count` | `Phones\|Count` (no parentheses) is the list's property |
| `AGGR_LONG_COUNT` | `LongCount` | |
| `AGGR_COUNTDISTINCT` | `CountDistinct` | no .NET member; non-null values, as today (020) |
| `AGGR_SUM` | `Sum` | `Lines\|Sum(Quantity * UnitPrice)`, the argument on the element |
| `AGGR_AVG` | `Average` | |
| `AGGR_MIN`, `AGGR_MAX` | `Min`, `Max` | aggregates only |
| `ELM_FIRST`, `ELM_LAST` | `First`, `Last` | |
| `ELM_ATINDEX` | `ElementAt` | |
| `ORDER_ASC`, `ORDER_DESC` | `OrderBy`, `OrderByDescending` | |
| `THEN_ORDER_ASC`, `THEN_ORDER_DESC` | `ThenBy`, `ThenByDescending` | |
| `MATH_CEILING`, `FLOOR`, `ROUND`, `TRUNCATE`, `SIGN` | `Ceiling`, `Floor`, `Round`, `Truncate`, `Sign` | |
| `MATH_POW`, `SQRT`, `EXP`, `LOG`, `LOG10` | `Pow`, `Sqrt`, `Exp`, `Log`, `Log10` | |
| `MATH_SIN`, `COS`, `TAN`, `ASIN`, `ACOS`, `ATAN`, `ATAN2` | `Sin`, `Cos`, `Tan`, `Asin`, `Acos`, `Atan`, `Atan2` | |
| `MATH_MAX` | `Greatest` | SQL `GREATEST`; `Price\|Greatest(1)` ≡ `Greatest(Price, 1)` |
| `MATH_MIN` | `Least` | SQL `LEAST` |
| `STR_LENGTH` | removed | the `Length` property (point 10) |
| `STR_TOUPPER`, `STR_TOLOWER` | `ToUpper`, `ToLower` | |
| `STR_TRIM`, `TRIMSTART`, `TRIMEND` | `Trim`, `TrimStart`, `TrimEnd` | |
| `STR_SUBSTRING`, `INDEXOF`, `REPLACE` | `Substring`, `IndexOf`, `Replace` | |
| `STR_CONTAINS` | `Contains` | a collection `Contains` later would be an overload of this name |
| `STR_STARTSWITH`, `STR_ENDSWITH` | `StartsWith`, `EndsWith` | |
| `STR_CONCAT` | `Concat` | |
| `STR_JOIN` | `Join` | static form only, as today |
| `STR_COMPARE` | `Compare` | `string.Compare` |
| `STR_ISNULLOREMPTY`, `STR_ISNULLORWHITESPACE` | `IsNullOrEmpty`, `IsNullOrWhiteSpace` | |
| `DT_ADDYEARS` … `DT_ADDMILLISECONDS` | `AddYears` … `AddMilliseconds` | |
| `DT_NOW`, `DT_UTCNOW` | `Now`, `UtcNow` | `DateTime` |
| `DT_NOWOFFSET`, `DT_UTCNOWOFFSET` | `NowOffset`, `UtcNowOffset` | `DateTimeOffset`; see the open question |
| `DT_TODAY` | `Today` | |
| `DT_DATETIME`, `DT_DATEONLY`, `DT_TIMEONLY` | `DateTime`, `DateOnly`, `TimeOnly` | literals: `DateTime("2025-01-31T08:30:00")` |
| `DT_DIFFDAYS`, `HOURS`, `MINUTES`, `SECONDS`, `WEEKS` | `DiffDays`, `DiffHours`, `DiffMinutes`, `DiffSeconds`, `DiffWeeks` | `ShippedAt\|DiffDays(CreatedAt)`, end minus start (point 11) |
| `DT_DIFFMONTHS`, `DT_DIFFYEARS` | `DiffMonths`, `DiffYears` | complete units (066): `Today()\|DiffYears(BirthDate)` |
| `COALESCE` | `Coalesce` | |

Examples:

```
Reviews|OrderByDescending(CreatedAt)|First()|Stars
Lines|Sum(Quantity * UnitPrice)|Round(2)
Reviews.Stars|Average()|Round(2)
UtcNowOffset()|DiffDays(CreatedAt)
Nickname|Coalesce(Name)|Trim()
(Price * 1.21)|Round(2)
Created|AddDays(TrialDays)|Year
```

**Settled while drafting (2026-12-01):** `DiffDays` over `DaysSince` (point 11), `Length()` dropped (point 10), no
rename map on `RegisterAssembly` (point 7), and `NowOffset` / `UtcNowOffset` kept: .NET spells them
`DateTimeOffset.Now` / `.UtcNow`, so there's no .NET name to follow, overloads of `Now()` can't tell the two apart (no
arguments), and these sort next to `Now` / `UtcNow` in completions.

**Considered:**
- **Keeping `$FN_` as an alias:** two spellings forever, in the docs, tests, `ToString()` and every text comparison
  (QueryShaper's duplicate-order check compares selector text). The only consumer can migrate with a script.
- **`.` instead of `|` before a call** (C#-like): `.` would mean navigation in a path and "pipe" after a call, hiding
  the difference 023 depends on (`Names.Length` vs `Names|Length`), and `5.Sqrt()` clashes with number literals. It
  would also look enough like C# to invite `.Where(x => …)`.
- **One `Max` / `Min` for aggregates and math:** resolvable by argument count and subject type, but the argument
  scope is per function. `Greatest` / `Least` avoid it and match SQL.
- **An app's function silently shadowing a later built-in:** stable for that app, but nothing tells it a built-in now
  exists, and the same text means different things in different apps. Point 7 makes the takeover explicit.
- **Requiring a vendor prefix on custom names** (`Acme_Percent()`): no collisions ever, but it brings back the
  unreadable part for exactly the functions an app cares most about.
- **`DaysSince` … `YearsSince`** (the demo's names): read well piped (`end|DaysSince(start)`), but not in the static
  form (`DaysSince(ShippedAt, CreatedAt)`). `DiffDays` reads the same in both.
- **A rename map on `RegisterAssembly`:** registering tables already lets the app choose the name; a second way to do
  it isn't needed.
**Consequence:** breaking under 032 for every function selector's text. In this repository, about 1,200 `$FN_`
occurrences in `src`, 2,100 in `tests` and 500 in `docs`, plus `samples` and `lab`, across about 215 files; then the
demo. A one-off rewrite script in `lab/` (not shipped) maps tokens to names and adds missing `()`. The demo's
`friendlySelectors.ts` shrinks to `|` ↔ `.` for display, or goes. Closes the roadmap's "Display names for functions"
and section 6's "Readability of the `$FN_` token syntax".

### 078: Built-in functions are tables, and literals are one record (2026-12-02)
**Status:** accepted; implemented (2026-12-02).
**Context:** every built-in function was a pair of records, `XSelector<T>` and `XSelector`, with the same attribute
copied on both. The generic record only held constructors and pointed at the non-generic record's table. Each literal
type (`int`, `long`, `double`, `decimal`, `bool`, `string`) was a pair too. Table registration (decision 077.7)
already gives a function both forms through one internal pair, `TableFunctionSelector<T>` / `TableFunctionSelector`,
and `FunctionOptions` carries everything the attribute does. A function type has no behavior beyond its table and
attribute: `PropertyAccess` and `SegmentToString` can't be overridden outside the library.
**Decision:**
1. Each built-in is a static class with its `Table` and a `BuiltInFunction Function` (name, table, options), listed in
   `Registration/BuiltInFunctions.All`. `SelectorRegistry.Initialize` registers that list as built-ins; it no longer
   scans the library's own assembly. `[SelectorToken]` and `RegisterAssembly` stay for custom functions.
2. The family bases `ElementFunctionSelector<T>` and `OrderingFunctionSelector<T>` are deleted (they were empty).
3. Literals are one internal pair, `LiteralSelector<T>` / `LiteralSelector`, holding the value as `object`. Code that
   needs a kind matches the value (`ILiteralSelector { Value: int }`), replacing `IIntegerLiteralSelector` and
   `IStringLiteralSelector`.
4. The table-factory cache is keyed on the table instance (by reference) and the element type, and the table carries
   its name, so parsing a function no longer allocates its name a second time.
**Considered:**
- **Non-generic segments, with `PropertySelector<T>` only as a typed front:** would remove the generic form of every
  node, arithmetic included. But the generic chain's head, and every argument parsed in the generic form, has to be a
  `PropertySelector<T>`, so the root couldn't also be the first segment. That breaks the public shape (`ChildSelector`,
  the root's `PlainValue`, `with` copies) for little gain once functions and literals are single definitions.
- **Removing the two-type extension path:** custom function types do nothing a table can't, but that's a public API
  decision, left to the next API pass.
**Consequence:** no public API or behavior change; expressions are identical. About 140 records removed. Parsing a
function measured the same within noise, with one string allocation fewer on the table path; a literal boxes its value
when parsed instead of when built. New built-ins need one line in `BuiltInFunctions.All`. Arithmetic stays a
generic/non-generic pair (one node kind, logic already shared), and so would the planned condition nodes.

### 079: Condition selectors (2026-12-03)
**Status:** accepted (2026-12-03).
**Context:** a selector can compute a number (`Price * 1.21`) but not a `bool` from two values, so "is this order
profitable", a bucket for a report or a conditional aggregate needs a database column or a hand-written expression.
The roadmap's "Before 1.0" item proposed condition selectors; the open points were settled on 2026-12-03.
**Decision:**
1. **Operators:** `==`, `!=`, `<`, `>`, `<=`, `>=`, `&&`, `||` and unary `!`, with groups. They extend the arithmetic
   parser (one expression parser), with C#'s precedence, loosest first: `||`, `&&`, `==` `!=`, `<` `>` `<=` `>=`, `+`
   `-`, `*` `/`, unary `-` `!`, then an operand, which is a whole chain (the pipe binds tighter than any operator). The
   nodes are one generic/non-generic pair, like arithmetic (078). The result is always `bool`.
2. **`||` and the pipe: longest match.** `||` is OR and a lone `|` is the pipe, as C# reads `|` / `||`. Two pipes in a
   row were an empty step before, so this is additive. `| |` (with a space) stays an empty step.
3. **Comparison types.** Numbers widen as in arithmetic. A date or time type (`DateTime`, `DateOnly`, `TimeOnly`,
   `DateTimeOffset`, `TimeSpan`) compares with the same type. `bool` and `Guid` take only `==` / `!=`. An enum compares
   with the same enum, or with a string literal holding a member name (case-sensitive, comma-separated names for
   `[Flags]`), the same rule as QueryShaper's filters (008.4); an unknown name is rejected. Strings take only `==` /
   `!=`; for ordering, the error points to `Compare()`. Nullable operands follow C#: `int? > int` is `bool`, false when
   either side is null, and `==` is true when both are null.
4. **A `null` literal,** only as an operand of `==` / `!=` against a nullable or reference operand:
   `ShippedAt == null`. Anywhere else `null` keeps its meaning as a property name; `@null` reaches a property named
   `null` inside a condition. `null == null` and a non-nullable operand are rejected.
5. **`&&`, `||` and `!` take `bool` only.** A `bool?` operand, including one lifted by null propagation (076, an
   optional navigation's `Customer.IsVip`), is rejected with a hint: write `X == true` (null counts as false) or
   `X != false` (null counts as true). No three-valued logic, so memory and SQL agree and the result maps into `bool`.
6. **Chained comparisons are rejected** (`a < b < c`, `a == b == c`), with a hint to join them with `&&`; a comparison
   inside a comparison needs explicit parentheses. A single `=` is rejected with a hint (`==`), as is a single `&`
   (`&&`).
7. **Literals in a condition are query parameters.** In a selector that contains a comparison or a logical operator,
   every literal that is an operand of an operator (`137` in `Price > 137`, `1.21` in `Price * 1.21 > Cost`) is built
   as a closure value, which EF sends as a parameter: requests that differ only by a value share one compiled query
   and one database plan. Function arguments stay constants (some providers need `Round(x, 2)`'s digits inline), and so
   do literals in a selector without a condition, as before. `null` stays a constant.
8. **Errors:** reported when the selector is parsed where the operand types are known (the generic form), otherwise
   when the expression is built, as for arithmetic, with the operator's position.
9. **`ToString()`** writes canonical spacing and only the parentheses precedence needs, plus the ones rule 6 requires.
10. **Versioning:** additive under 032, released as a minor with its own grammar section.
**Considered:**
- **`and` / `or` keywords:** collide with identifiers and would be a second spelling.
- **SQL three-valued logic for `bool?`:** matches SQL, but C# has no `&&` on `bool?`, the result would be `bool?`
  everywhere, and in-memory and SQL results could differ.
- **Literals as constants, parameters later:** every distinct value a client sends would compile a new EF query and a
  new database plan, filling both caches.
- **An enum compared with a number:** unreadable in a request or a stored view; the member name is what a client knows.
**Consequence:** a condition is an ordinary `bool` selector: QueryShaper can map, order, group and filter by it
(`Equals true`) with no change. `Where(cond)`, `Any(cond)`, `All(cond)`, `Count(cond)` and `If` / `Switch` build on
it as separate items.

### 080: Conditional values, `If` and `Switch` (2026-12-03)
**Status:** accepted; implemented (2026-12-03).
**Context:** with conditions (079), a selector can compute a `bool`, but not choose a value by one. Report buckets, a
custom sort order and conditional aggregates need SQL's `CASE`. The roadmap's "Before 1.0" item proposed two functions;
the open points were settled on 2026-12-03.
**Decision:**
1. **Two functions, one per SQL form,** in a new `FunctionCategory.Conditional`. `If(cond1, value1, …, [else])` is the
   searched form, `Value|Switch(match1, value1, …, [else])` the simple form. Both build nested `Expression.Condition`,
   which EF translates to `CASE WHEN`. Functions, not syntax: a ternary needs `:` (reserved, 031.2), and SQL keywords
   collide with identifiers.
2. **The else is optional.** An even number of pair arguments means no else: the result is null when nothing matches,
   as in SQL, and a value type is lifted to nullable (076).
3. **Values unify like `Coalesce`'s:** numbers widen, other types must match exactly, collections are rejected. The
   result is nullable if any value is nullable or there's no else.
4. **`If`'s conditions must be `bool`.** A `bool?` is rejected with the hint from 079.5 (`X == true`).
5. **A piped `If` is allowed** (`IsActive|If("Yes", "No")`): the piped value is the first condition, as for every
   function whose piped value is its first argument (016). Its first parameter is a `bool`, so `FunctionCatalog.After`
   offers `If` only after a `bool`.
6. **`Switch`'s matches follow `==`'s rules** (079.3): any operand `==` accepts against the subject, including a
   property, a chain, or an enum member name in quotes. A literal match is a query parameter, like a condition's operand
   (079.7); values stay constants, like other function arguments. A null subject matches nothing and goes to the else.
   `null` is not a match, because outside a condition it is a property name (079.4); `If(X == null, …)` covers it. The
   subject must be a single value, not a collection.
7. **Errors quote the argument** ("If: condition 2 ('Name') must be a bool, not a string.") and are reported when the
   selector is parsed in the generic form and when it's built in the non-generic form.
8. **No argument cap:** one function is one depth level whatever its argument count, so `SelectorLimits.MaxLength`
   bounds a long `If`.
9. **Versioning:** additive under 032 (new function names).
**Considered:**
- **Literal matches only for `Switch`:** simpler type checks, but narrower than `If(X == Y, …)`, which it is sugar for.
- **Rejecting a piped `If`:** avoids confusing `Status|If(…)` with `Status|Switch(…)`, but breaks the 016 rule; a
  non-`bool` piped value is rejected anyway.
- **A required else:** the result could never be null by accident, but SQL allows the short form and the mapper
  already rejects a nullable value into a non-nullable column (010.9).
- **`cond => value` pairs:** easier to read, but a new token for one function.
**Consequence:** provider probe on SQLite, SQL Server and PostgreSQL: `CASE` in select, where, order by and group by,
with mixed value types, no else, and parameterized matches, all agree with memory. SQL Server groups by a `CASE` with
parameters without error. SQLite can't order by a `decimal` result, as with any decimal (QueryShaper's
`UnsortableTypes`), and PostgreSQL orders nulls last unless `OrderNulls` says otherwise (073).

### 081: Cursor (keyset) pagination (2026-12-03)
A query-shaper decision: see [its record](https://github.com/steverzag/query-shaper/blob/main/docs/decisions.md).

### 082: Namespaces follow scenarios, not folders (2026-12-03)
**Status:** accepted; implemented (2026-12-03).
**Context:** QueryShaper's namespaces had grown with its folders (`Filtering`, `Ordering`, `Pagination`,
`Aggregating`, `Describing`, `Exceptions`, three `Configuration.*`), so one endpoint in the Shapely Shop demo needed six
`using`s. The Framework Design Guidelines group types by the scenario they're used in, keep the main scenario in the
root and advanced types in a sub-namespace, and advise against namespaces by kind of type (`Exceptions`,
`Extensions`). The packages are in preview (032), so this is the cheapest time to break.
**Decision:**
1. **QueryShaper's root, `Steverzag.QueryShaper`, holds what a client request uses:** `IQueryShaper`,
   `IQueryShaperFactory`, the requests, the filter tree (`FilterNode`, `FilterCondition`, `FilterValue`, …), orders,
   pages (`PaginatedList`, `CursorPage`, `CursorQuery`, `CursorRow`, `GroupedPage`, `GroupedQuery`, `GroupColumn`),
   descriptions, every exception, `QueryShaperOptions`, `SearchText`, and the `IQueryShaper` paging extensions. An
   endpoint usually needs only this `using`.
2. **`Steverzag.QueryShaper.Linq` holds the trusted layer (041.6):** `FilteringExtensions`, `OrderingExtensions`,
   `PaginationExtensions`, `QueryableExtensions` (grouping, having, select) and their result types `GroupByKeys`,
   `SelectResult`, `SelectValue`. These skip the member filter and the caps, so they stay out of the root: an endpoint
   that imports the root isn't offered them by IntelliSense. Named after what they are, extensions on `IQueryable`, as
   `System.Linq`; the docs say they're the unguarded layer.
3. **`Steverzag.QueryShaper.Configuration` holds startup setup,** with `Configuration.Filtering`, `.Mapping` and
   `.Ordering` merged into it: the configuration class and builder, `Mapper`, `IMapper`, `MapDescription`,
   `MappingConfiguration`, the search configuration.
4. **Registration extensions go where callers already look:** `AddQueryShaper` in
   `Microsoft.Extensions.DependencyInjection`; the EF add-on's `Use…` options in `Microsoft.EntityFrameworkCore`, next to
   `UseSqlServer`. Not `System.Linq` for the `IQueryable` extensions: that would put them in every LINQ call.
5. **The EF add-on** splits `EntityFrameworkPaginationExtensions`: the `IQueryShaper` methods (`ApplyPagedAsync`,
   `ApplyCursorPagedAsync`, `ApplyGroupedPagedAsync`) move to `EntityFrameworkQueryShaperExtensions` in the root; the
   class keeps `PaginateAsync` and moves to `Linq`. The member filters stay in `Steverzag.QueryShaper.EntityFrameworkCore`.
   Supersedes 006's "add-on extension methods share the core's namespaces (e.g. `Pagination`)": they still share the
   core's namespaces, the new ones.
6. **PropertySelectors** already splits by scenario (root: selectors and member rules; `Metadata`: tools for UIs;
   `Registration`: adding functions). Three fixes:
   - `Extensions` (one public class, `PropertySelectorExtensions`) merges into the root.
   - `MetaData` is spelled `Metadata`, as in `System.Reflection.Metadata`.
   - `ArgumentScope`, `PipedForm` and `FunctionCategory` move from `Registration` to the root. They describe a
     function, and `FunctionDescriptor`, `IFunctionSignatures` and `FunctionPropertySelector` (all in the root or
     `Metadata`) expose them, so reading the catalog needed `Registration`. `Registration` keeps `SelectorRegistry`,
     `SelectorTokenAttribute` and `FunctionOptions`.
7. **Folders don't have to match namespaces.** Folders stay as they are, for the code's organization.
**Considered:**
- **Everything in QueryShaper's root:** fewest `using`s, but the unguarded extensions would sit next to `IQueryShaper`.
- **`Steverzag.QueryShaper.Trusted` for the extensions:** states the risk, but no other .NET library names a namespace
  that way.
- **Moving PropertySelectors' function-authoring types (`FunctionSignature`, `ArgumentConstraint`, …) into
  `Registration`:** the catalog exposes them too, so reading it would need `Registration`; the root is the shared
  vocabulary.
- **Renaming `SelectorsMetaDataTree` to `SelectorsMetadataTree`:** same casing fix, but a type rename; left for its own
  decision.
**Consequence:** breaking in all three packages, source and binary (a namespace move can't be forwarded), listed
under **Breaking** in each changelog; package validation needs CP0001 suppressions until the baselines move. No
behaviour changes.

### 083: Request variables, and one report request for custom reports (2026-12-03)
A query-shaper decision: see [its record](https://github.com/steverzag/query-shaper/blob/main/docs/decisions.md).

### 084: Values from neighbor rows, `Previous(n)` and `Next(n)`, computed after reading (2026-12-03)
A query-shaper decision: see [its record](https://github.com/steverzag/query-shaper/blob/main/docs/decisions.md).

### 085: Ordering base search results by relevance (2026-12-04)
A query-shaper decision: see [its record](https://github.com/steverzag/query-shaper/blob/main/docs/decisions.md).

### 086: Method names say what they return; completion is `Complete` (2026-12-04)
**Status:** accepted (owner review, 2026-12-04); implemented 2026-12-04, unreleased: every name in the mapping,
with `[Obsolete]` forwarders for the old ones, `IQueryShaperPipeline`, docs and upgrade notes in all three CHANGELOGs.
**Context:** QueryShaper exposes about 30 methods named `Apply…` across three layers, and the name says neither what
comes back nor whether the request is checked:
- **The same names mean checked and unchecked.** `shaper.ApplyFilters(source, filters)` runs the member filter and the
  caps; `source.ApplyFilters(...)` in `Steverzag.QueryShaper.Linq` skips them. Decision 082 keeps the second out of the
  root namespace, but one `using` puts it next to the first, and on a client endpoint that's a hole in the guard rails.
- **The result is hidden.** `Apply` returns a query that hasn't run, `ApplyPaged` a list with counts that has,
  `ApplyTable` columns and a query, `ApplyTablePaged` a page; each paged one gets an `Async` twin in the EF add-on, and
  entity/DTO overloads double them.
- **Plumbing sits on the endpoint's interface.** `ApplyForPaging`, `ApplyForCursor`, `ResolvePage` and
  `ResolveGroupPage` exist so the paging extensions and the EF add-on can finish a request; endpoint authors see them
  in IntelliSense next to the methods they should call.
- **`Next` doesn't say "completion".** `filter.Next<T>(prefix)` (057) and `shaper.Next<T>(prefix)` (075) list what a
  UI can offer after a typed prefix. Read cold, `Next` suggests paging or an enumerator, and decision 084 is about to
  add `Previous(n)` / `Next(n)` as selector functions for neighbor rows: two unrelated `Next`s in one library.
**Decision:**
1. **Endpoint methods are named by what they give back.** `Query` (and `QueryTable`) build a checked query that
   hasn't run, which the caller can compose further; the nouns run it and return the result: `Page`, `CursorPage`,
   `Table`, each with an `Async` form in the EF add-on. Chosen over a `Read…` verb (`ReadPageAsync`) because the nouns
   read as what the endpoint returns (`await shaper.PageAsync(…)`). A method named like the type it returns
   (`CursorPage<T> CursorPage<T>(…)`) compiles in its own class (checked); `Table` returns a `TablePage`, and its docs
   say it reads one page.
2. **The building blocks on `IQueryShaper` lose `Apply`:** `Search`, `Filter`, `Order`, next to the existing `Map`.
   They stay checked.
3. **The trusted layer (`Steverzag.QueryShaper.Linq`) uses LINQ's verbs:** `Where`, `WhereSearch`, `OrderBy`,
   `GroupBy`, `Having`, `SelectValues`, and `Map<TIn, TOut>(mapper)`. They're overloads next to `System.Linq`'s, told
   apart by their arguments (filter trees and selectors, not lambdas), and no name is shared with a checked method on
   `IQueryShaper` (`Search`, `Filter`, `Order`). `Paginate` / `PaginateAsync` keep their names. The namespace (082)
   and the docs mark the layer as trusted; an endpoint that passes a client's input to it skips the checks. (Accepted
   first with an `Unchecked` prefix, `UncheckedWhere` and so on; the owner dropped the prefix on 2026-12-04, before
   release, so it never shipped.)
4. **The plumbing moves to its own interface,** `IQueryShaperPipeline` in a new `Steverzag.QueryShaper.Extensibility`
   namespace, implemented by the default shaper. The noun extensions and the EF add-on use it; a custom shaper or a
   decorator can implement it to support them. It's out of the endpoint's IntelliSense.
5. **Completion is `Complete`:** `filter.Complete<T>(prefix)` and `shaper.Complete<T>(prefix)`, with the `Type root`
   overloads. It matches the word UIs use (autocomplete) and the internal `SelectorCompletion`; `Suggest` was set
   aside, as it also fits relevance (085) and search. The result type keeps its name, `SelectorContinuations`: it lists
   the continuations of a prefix, and a type can't be renamed through `[Obsolete]` without a duplicate.
6. **Migration follows 032:** each old name stays as an `[Obsolete]` forwarder to the new one, with a message naming
   it, and **all of them are removed before 1.0**, in the same release as the `Group*` API (083), so a consumer that
   kept up with the warnings has nothing left to change at 1.0. The upgrade notes list every pair. On `IQueryShaper`,
   each new member is a default interface member that calls the old abstract one, so custom implementations keep
   compiling; at removal the new ones become the abstract members. **Not yet released, renamed directly with no
   forwarder (done 2026-12-04):** `ApplyTable` → `QueryTable`, `ApplyTablePaged` → `Table`, `ApplyTablePagedAsync` →
   `TableAsync`.
**Name mapping:**

*Endpoint side (checked), `IQueryShaper` and its extensions:*

| Today | New | Returns | Runs the query |
|---|---|---|---|
| `Apply<T>(source, QueryRequest)` | `Query<T>` | `IQueryable<T>` | no |
| `Apply<TIn, TOut>(source, QueryRequest)` | `Query<TIn, TOut>` | `IQueryable<TOut>` | no |
| `ApplyPaged<T>` / `<TIn, TOut>` | `Page<T>` / `<TIn, TOut>` | `PaginatedList<…>` | yes |
| `ApplyPagedAsync<T>` / `<TIn, TOut>` (EF) | `PageAsync<T>` / `<TIn, TOut>` | `Task<PaginatedList<…>>` | yes |
| `ApplyCursorPaged<T>` / `<TIn, TOut>` | `CursorPage<T>` / `<TIn, TOut>` | `CursorPage<…>` | yes |
| `ApplyCursorPagedAsync<T>` / `<TIn, TOut>` (EF) | `CursorPageAsync<T>` / `<TIn, TOut>` | `Task<CursorPage<…>>` | yes |
| `ApplyTable<T>` (unreleased) | `QueryTable<T>` | `TableQuery` | no |
| `ApplyTablePaged<T>` (unreleased) | `Table<T>` | `TablePage` | yes |
| `ApplyTablePagedAsync<T>` (EF, unreleased) | `TableAsync<T>` | `Task<TablePage>` | yes |
| `ApplyGrouped`, `ApplyGroupedPaged`, `ApplyGroupedPagedAsync` | already obsolete for the table methods (083) | | |
| `ApplySearch<T>` | `Search<T>` | `IQueryable<T>` | no |
| `ApplyFilters<T>` | `Filter<T>` | `IQueryable<T>` | no |
| `ApplyOrder<T>` | `Order<T>` | `IQueryable<T>` | no |
| `Map<TIn, TOut>` | unchanged | `IQueryable<TOut>` | no |
| `DescribeFields`, `DescribeColumns` | unchanged | | |
| `Next<T>(prefix)`, `Next(Type, prefix)` | `Complete<T>(prefix)`, `Complete(Type, prefix)` | `SelectorContinuations` | |

*Plumbing, moved to `IQueryShaperPipeline` (`Steverzag.QueryShaper.Extensibility`):*

| Today, on `IQueryShaper` | New, on `IQueryShaperPipeline` |
|---|---|
| `ApplyForPaging<T>(source, request, fallbackOrder)` | `ForPaging<T>(…)` |
| `ApplyForCursor<T>` / `<TIn, TOut>` | `ForCursor<T>` / `<TIn, TOut>` |
| `ResolvePage(page)` | `ResolvePage(page)` |
| `ResolveGroupPage(page)` | `ResolveGroupPage(page)` |

*Trusted side (`Steverzag.QueryShaper.Linq`, no checks):*

| Today | New |
|---|---|
| `ApplyLogicsFilter(nodes)` | `Where(nodes)` |
| `ApplyBaseFilter(search, configuration)` and the two `(lookups, search, …)` overloads | `WhereSearch(…)`, same parameters |
| `ApplyFilters(lookups, search, nodes, caseSensitive)` | `WhereSearch(lookups, search, caseSensitive).Where(nodes)`; the combined form is dropped |
| `ApplyOrder(selector, direction)`, `ApplyOrder(orders)` | `OrderBy(selector, direction)`, `OrderBy(orders)` |
| `ApplyGrouping(keys)` | `GroupBy(keys)` |
| `ApplyHaving(nodes)` | `Having(nodes)` |
| `ApplySelect(selectors)` on rows or groups | `SelectValues(selectors)` |
| `ApplySelect<TIn, TOut>(mapper)` | `Map<TIn, TOut>(mapper)` |
| `Paginate`, `PaginateAsync` | unchanged |

*PropertySelectors:*

| Today | New |
|---|---|
| `MemberFilter.Next<T>(prefix)`, `Next(Type, prefix)` | `MemberFilter.Complete<T>(prefix)`, `Complete(Type, prefix)` |

**Considered:**
- **Keep `Apply` and document the layers:** no migration, but it leaves the checked/unchecked name clash, which is a
  security property, not a style one.
- **A `Read…` verb for the methods that run** (`ReadPageAsync`, `ReadTableAsync`): says outright that the query runs,
  but reads as an action rather than what the endpoint returns. The owner chose nouns.
- **An `Unchecked` prefix for the trusted layer** (`UncheckedWhere`, `UncheckedOrderBy`): makes a trusted call on a
  client endpoint stand out in review, and was implemented first; the owner dropped it (2026-12-04), and the namespace and the
  docs carry the warning instead.
- **`InternalsVisibleTo` the EF add-on instead of a pipeline interface:** hides the plumbing completely, but a custom
  `IQueryShaper` or a decorator could no longer use the paging extensions.
- **Rename `SelectorContinuations` to `SelectorCompletions`:** consistent, but a type rename means a second public type
  during the transition, for little gain.
- **Removing the forwarders two minors after they ship:** sooner, but it would land at an arbitrary release; one
  removal release before 1.0, with the `Group*` API, is one migration step for consumers.
- **One method that returns a page or a table depending on the request:** rejected by 083.6 (it would return `object`).
**Consequence:** breaking at removal, obsoletions first (032); every consumer moves once. Best shipped in the same
release as the `GroupRequest` → `TableRequest` move, so clients migrate once. Docs, READMEs, samples, XML `<example>`s
and the Shapely Shop upgrade notes change with it. Leaves `Next` free for 084.

### 087: `Validate` in the root namespace; no table modes (2026-12-04)
A query-shaper decision: see [its record](https://github.com/steverzag/query-shaper/blob/main/docs/decisions.md).

### 088: Function sets in PropertySelectors; in-memory functions in QueryShaper (2026-12-04)
**Status:** accepted (owner, 2026-12-04); PropertySelectors part (1–5) built 2026-12-04, unreleased (implementation
note below); QueryShaper part (6–11) built 2026-12-04, unreleased (second note). Supersedes 084.2 (the split) and
084.5's check; the rest of 084 stands.
**Context:** 084 put `Previous(n)` / `Next(n)` and the database/in-memory split in PropertySelectors, through 083's
name-resolution hook. Both only mean something once rows are read, which PropertySelectors never does. Registering them
through the public `SelectorRegistry.Register(token, signatures, options)` (068) instead would make them global: the
registry is one static dictionary, so they'd show in every app's `FunctionCatalog` and completions, parse in filters,
and take the names `Previous` / `Next` for the whole process. Other libraries built on PropertySelectors may want their
own kinds of functions kept apart in the same way.
**Decision:**
1. **Function sets (PropertySelectors).** `SelectorRegistry.Set<TKey>()` returns the `FunctionSet` for a key, created
   on first use and the same instance afterwards. The key is a type the owning library defines (QueryShaper's is
   `IInMemoryFunctionSelector`), so two libraries can't pick the same key by accident. A set registers as the main
   registry does: `set.Register(token, signatures, options)`, `set.Register(token, genericType, nonGenericType)`,
   `set.RegisterAssembly(assembly)`. PropertySelectors only stores and looks up a set; it knows nothing of what a set
   means.
2. **The key is also the marker on a type.** `set.RegisterAssembly(assembly)` takes only the selector types that
   implement the set's key, and the main `SelectorRegistry.RegisterAssembly` skips a type that implements the key of a
   set, so a type lands in one place whichever scan runs first.
3. **A set is used only where a caller turns it on,** by passing the `FunctionSet` objects:
   `filter.Parse<T>(text, names, sets)`, in both the generic and the non-generic form. `FunctionCatalog`, `Complete`
   and the default parse are unchanged and never see a set. A function from a set that isn't on is an unknown function,
   with a hint that it exists in a set not available here (the set isn't named, so a client doesn't learn library
   internals).
4. **Names:** a name in a set can't also be in the main registry (an error when registering, either order). Two sets
   may share a name; turning both on in one call is an error that names the function.
5. **Completion with sets:** `filter.CompleteWith<T>(prefix, sets)`, a new method, not an overload of `Complete`. The
   prefix parses with the sets on, and the suggestions are every function valid at that point, from the main registry
   and the sets. Each `FunctionMatch` carries its set in a new `FunctionSet? Set` (`null` for the main registry), so
   PropertySelectors reports which set without knowing what it means. An endpoint that sends suggestions as JSON maps
   it to what its clients need (`inMemory = match.Set == SelectorRegistry.Set<IInMemoryFunctionSelector>()`), and
   doesn't send the set or its key type (3).
6. **In-memory functions (QueryShaper).** An in-memory function runs after the rows are read. QueryShaper owns the
   set (`IInMemoryFunctionSelector`) and its entry point in its configuration, `AddInMemoryFunction(…)`: a function
   written as selector types implements `IInMemoryFunctionSelector`; one from a table of signatures is given to the
   entry point. The entry point wraps each signature's `Bind`, so the built expression is a marker call around the
   function's arguments, and registers it with `HandlesNull = true`, so null propagation doesn't wrap the call and move
   a database part outside the marker (checked by reading the code, not yet by a test: `NullPropagation.Guard` wraps
   only when `HandlesNull` is false; `GuardAll` copies the marker into both branches, which the split handles by
   replacing every copy; pin both with tests first). The marker keeps what it needs to rebuild the call in memory: for
   a per-row function, the original `Bind` applied to stand-ins for its arguments, so the function's own expression is
   the in-memory body; for `Previous` / `Next`, the offset and the direction, resolved by the reader.
7. **The split (QueryShaper):** after the column is built, a visitor finds the markers. Their arguments are database
   parts, read as hidden values (each distinct part once); everything from the markers up is compiled for LINQ to
   Objects and runs after reading. A plain function after an in-memory step (`Sum(Amount)|Previous()|Round(2)`) runs in
   memory too.
8. **Two kinds:** per-row in-memory functions (only the row's own values, such as an app's `DateToString(format, x)`)
   are open to app developers through the entry point. Across-row ones need the row window and the read-around paging
   (084.6), so they stay closed: QueryShaper's `Previous(n)` and `Next(n)` only.
9. **Where they're allowed:** QueryShaper turns the in-memory set on for report table columns only. Filters, order and
   `Having` parse without it, so an in-memory function there is an unknown function at its position (084.5, by
   construction).
10. **`CompleteWithInMemory`** on `IQueryShaper`: everything valid at that point, plain and in-memory, with the prefix
    parsed with the in-memory set on; each suggestion says whether it runs in memory. `Complete` is unchanged.
11. **084's open points, settled (owner, 2026-12-04):**
    - **Grouped default order:** a grouped table with an in-memory function and no order is ordered by its group keys,
      in the order `groupBy` lists them. Requiring an explicit order (a 400) was set aside: "previous quarter" over
      `[Year, Quarter]` should work without one.
    - **`Previous` with a cursor:** not supported for now; `Previous(n)` on a cursor-paged table is a 400 at the
      column, while `Next(n)` reads ahead. A reverse read (a second query for the `p` rows before the cursor) comes
      when tables page by cursor.
    - **A DTO map member using an in-memory function** is rejected when the map is registered (at startup), where its
      selectors are already parsed (053), not on first use.
**Considered:**
- **Functions carried in `SelectorNames`** (`names.AddFunction(…)`): per-parse, but every call has to pass the
  functions themselves, and nothing groups them by owner.
- **One registry with a flag** (`FunctionOptions.InMemory`): one set of names, but PropertySelectors would know a
  concept only QueryShaper's readers act on, and other libraries couldn't add their own kinds.
- **Registry instances** instead of the static registry: the largest change; everything assumes one registry.
- **Overloads with the key** (`Register<TKey>(…)`, `RegisterAssembly<TKey>(…)`): a twin for every registration method,
  and the key repeated as a bare type argument wherever the set is registered or turned on.
- **A set field in `FunctionOptions` / `SelectorTokenAttribute`** (`Set = typeof(…)`): where a function lands depends on
  one property; a type that implements the key but forgets the property lands in the main registry silently.
- **Turning sets on through `SelectorNames`** or a new parse-context type: mixes names with functions, or adds a third
  thing to pass beside `MemberFilter` and `SelectorNames`.
- **Returning only the in-memory functions from completion,** merged with `Complete` by the endpoint: breaks once the
  prefix holds an in-memory step. In `Sum(Amount)|Previous()|`, `Complete` can't parse the prefix, and the in-memory
  list lacks `Round`, so the union misses the plain functions that are valid there.
- **A flag on the suggestion** (`InMemory`) instead of the set: PropertySelectors can't know "in memory", so it would
  be `FromSet` (which set?) or a QueryShaper type wrapping `FunctionMatch`, more types for the same information.
- **Other names:** "Deferred" (the working name; LINQ's "deferred execution" means something else), `AfterRead` /
  `PostRead` (exact, awkward as an adjective), `ClientSide` (suggests the HTTP client), `Result` (vague).
**Consequence:** additive in both. PropertySelectors gains `FunctionSet`, `SelectorRegistry.Set<TKey>()`, the
`Parse` overload with sets and `CompleteWith` (a minor under 032); QueryShaper gains the in-memory set,
`AddInMemoryFunction`, `Previous` / `Next` and `CompleteWithInMemory`. 084.2's use of the name-resolution hook goes;
hidden values are read by QueryShaper as extra projected values.
**Implementation note (2026-12-04), PropertySelectors (088.1–5):** built, unreleased.
- **As decided:** `FunctionSet` with both `Register` forms and `RegisterAssembly`; `SelectorRegistry.Set<TKey>()`;
  `MemberFilter.Parse<T>(text, names, params sets)`; `CompleteWith<T>(prefix, params sets)` and
  `CompleteWith(Type, prefix, params sets)`, mirroring `Complete`; `FunctionMatch.Set`. A set is on for the call
  only (a thread-local scope, as names are), and a set's function resolves wherever the parse reads a function,
  in the generic chain and in an argument parsed in the non-generic form. `FunctionCatalog`, `Complete` and the other
  parses turn sets off, also when called inside a set's scope.
- **"Whichever scan runs first" (2):** the main scan can only skip a key it knows, so a marked type registered in the
  main registry before `Set<TKey>()` first runs moves to the set when the set is created. Once a set exists, the main
  `Register` with a type it marks throws `ArgumentException`. The key must be an interface (an `ArgumentException`
  otherwise), since a selector type can only implement one.
- **Names (4):** `Replace` doesn't apply in a set. Names that differ only by case are rejected across the main
  registry and the set being registered into (the main registry checks every set); two sets aren't compared, since
  they may share names anyway.
- **Null handling:** the build used to look a piped function's `HandlesNull` up by name, which outside the parse
  call can't see a set. It's now read from the registration when parsing and kept on the selector.
- **Not added:** a non-generic `MemberFilter.Parse(Type, …)` with sets; there's no non-generic `Parse` without sets
  either. Tests: 24 in `FunctionSetTests`. Package validation passes against `0.7.0-preview`.

**Implementation note (2026-12-04), QueryShaper (088.6–11):** built, unreleased; needs the PropertySelectors minor.
- **As decided:** the set keyed by `Extensibility.IInMemoryFunctionSelector`; `AddInMemoryFunction(name, signatures,
  options)` and `AddInMemoryFunctions(assembly)` on the configuration builder; `Previous(n)` / `Next(n)` with `n` an
  integer literal from 1; table columns only; `CompleteWithInMemory<T>` and the `Type` form as default interface
  members; a DTO map member using one fails when the map is registered (the map parses without sets).
- **Deviation, `HandlesNull` (6):** each wrapped function keeps its own value instead of a forced `true` (owner's
  choice); `Previous` / `Next` set `true` themselves, so a null value reaches them and a null neighbor is `null`.
- **The split (7):** every column of a table with an in-memory column goes through it. Each maximal subtree without a
  marker is projected once (deduplicated by its text) and the rest compiles into one function over the window.
  Division by zero gives `null` in the in-memory part of the grammar's arithmetic, not inside an app function's own
  body. A marker inside an aggregate's argument, or inside any lambda, is a 400 at the column.
- **Reading (8–9):** `TableQuery.ForPage(page)` returns a `TablePageQuery` (`Count`, `Rows`, `ToPage(rows, total)`;
  working names): `Table` and `TableAsync` read the page with the rows around it through it, for every table.
  `TableQuery.Rows` throws `NotSupportedException` when a column is computed. `QueryShaperOptions.MaxNeighborOffset`
  (12; also in `QueryLimits`) caps a column's reach, nested offsets added; above it is a 400 at the column.
- **Order (11):** ordering by a computed column is a 400 at `order[i].column`. Grouped tables already add the
  sortable keys as the default order; a table that reads neighbors with no order at all (every key unsortable) is a
  400 at `order`. The cursor 400 has nothing to attach to: tables don't page by cursor yet.
- Tests: 23 in `InMemoryFunctionTests` (LINQ to objects and SQLite), two requests added to
  `TableRequestProviderTests`. Package validation passes for both packages.

### 089: Named sources and unions chosen by the request (2026-12-04)
A query-shaper decision: see [its record](https://github.com/steverzag/query-shaper/blob/main/docs/decisions.md).

### 090: Relations between named sources; joins in the request later (2026-12-05)
A query-shaper decision: see [its record](https://github.com/steverzag/query-shaper/blob/main/docs/decisions.md).

### 091: Joins in the request (2026-12-05)
A query-shaper decision: see [its record](https://github.com/steverzag/query-shaper/blob/main/docs/decisions.md).

### 092: The table request's data source (2026-12-06)
A query-shaper decision: see [its record](https://github.com/steverzag/query-shaper/blob/main/docs/decisions.md).

### 093: Row sets, blends of data sources, and conversion functions (2026-12-06)
**Status:** accepted (owner, 2026-12-06); not built. Takes up "Joins and unions with in-memory collections"
(ROADMAP, discussed 2026-12-02). Additive in QueryShaper; the casts (7) are a PropertySelectors minor of their own.
Amends 088.9 for row sets and a blend's top layer (5, 9).
**Context:** a report builder needs data the database doesn't hold, such as a sheet of monthly spends a user
uploads, next to a report of monthly sales, joined on the month to get net revenue. EF 9 can't join a query with a
local list of objects (ROADMAP), so a join inside one query is a dead end. In-memory functions (088) now run work
after reading, which opens another way: compute each data source to its final rows, then join the results in
memory, as Looker Studio's blends do. The same mechanism joins data from another `DbContext` or database, which
091's joins can't do, and leaves room for other providers later.
**Decision:**
1. **Two layers in QueryShaper (owner, 2026-12-06).** Not a separate package: a blend is one request (a kind of data
   source in 092's wrapper, its sides data sources, its top layer a table request), so checks, error paths,
   completion, descriptions and limits must cover the whole document; and it needs no dependency (006 holds). First
   **row sets** (rows the app hands over), useful on their own; then **blends** on top.
2. **Row sets are text (owner, 2026-12-06).** QueryShaper knows nothing of sheets: the app gives column names and
   `string?[]` rows, no types and no conversion. The rows go into a fixed slot type (`TextRow`, working name, like
   `UnionRow`: `SlotsPerType` string slots, 64, and the row's position `Index`), with names rewritten to slots. No
   runtime types (`Reflection.Emit`). Typed rows the app already has go through `AddSource` with a CLR list, which
   works today. A typed row-set form waits for a need.
   - **Names (owner):** the app provides them; QueryShaper checks they're valid member names, unique ignoring case,
     no more than `MaxRowSetColumns`, and that each row has one value per name. A failure is the app's bug: an
     exception naming the column or row, not a 400. No labels: the app made the names.
   - **Visibility:** every column the app hands over is usable; no member rules and no per-call filter (it's written
     against a CLR type's members, here slots). An app hides a column by not handing it over.
   - **Request:** `"dataSource": { "rowSet": "<key>" }`, a third kind next to `source` and `union`, with neither (a
     400 at `dataSource`), no `join` (a row set has no relations), and not in a union branch for now (it would be
     concatenated with database branches, EF's limit again). Rows never travel in the request.
   - **Order, paging, search:** row-by-row reads end with `Index` as the last tie-breaker, so with no order the rows
     keep the app's order; cursor paging is a 400, as on unions and joins. `search` covers every column: the reasons
     against searching every string property (ROADMAP: guessable hashes, columns added silently) don't apply to text
     the app chose to hand over.
3. **The resolver (owner, 2026-12-06).** One per configuration (a second registration throws):
   ```csharp
   builder.AddRowSets(async (ReportContext ctx, string key, CancellationToken ct) => …);   // ValueTask<RowSet?>
   public sealed record RowSet(IReadOnlyList<string> Columns, IEnumerable<string?[]> Rows);
   ```
   - **The key is opaque (owner):** QueryShaper passes the request's string through; the app gives it meaning
     (`upload:spends-2026`, `import:42`) and routes it. A structured key (`{ "kind": …, "id": … }`) was set aside.
   - **The context** is any type the app binds with `WithContext`, as for `AddSource`; it carries what the app needs
     (its databases, storage, the user).
   - **Authorization is the resolver's job:** the key comes from an untrusted client. `null` is a 400 at
     `dataSource.rowSet` with the same message whether the row set is missing or not allowed.
   - **Async only:** row sets work through `TableAsync` and the async entry points; completion and descriptions get
     `CompleteAsync(dataSource, prefix, …)` and `DescribeSourceAsync(…)`. The sync forms throw
     `InvalidOperationException` for a row set (an app mistake, caught in testing).
   - **`Rows` is lazy and read once.** Completion and descriptions read `Columns` only; a table read takes up to the
     cap + 1 rows into `TextRow`s and runs count, order and page on that list. `IEnumerable`, not
     `IAsyncEnumerable`: the resolver's await covers the I/O, and parsing is bounded by the cap.
4. **Row-set limits (owner, 2026-12-06):** `MaxRowSetColumns` (at most `TextRow.SlotsPerType`, which is the
   default, 64) and `MaxRowSetRows` (50,000; reading stops at the 50,001st row). Size is the data's: a 400 at
   `dataSource.rowSet` ("the row set 'x' has more than 50,000 rows"). Shape is the app's: an exception (2).
5. **Blends join data sources, not sources (owner, 2026-12-06).** Each side is computed to its final rows on its own;
   the join runs in memory on those rows; a top layer runs on the joined rows. A side is a table request on any data
   source: `source` (typed, any LINQ provider), `union`, or `rowSet` (text). Text or typed is the side's data source,
   not the blend's.
   ```json
   { "dataSource": { "blend": [
       { "as": "sales", "dataSource": { "source": "Orders" }, "groupBy": ["Month"],
         "columns": { "Month": "Month|Format(\"MMM yyyy\")", "Sales": "Sum(Amount)" } },
       { "as": "s", "kind": "full", "on": [["sales.Month", "s.Month"]],
         "dataSource": { "rowSet": "upload:spends-2026" },
         "columns": { "Month": "Month", "Spend": "Spend|ParseDecimal()" } } ] },
     "columns": ["sales.Month", "sales.Sales", "s.Spend"], "order": [{ "column": 0 }] }
   ```
   - **`blend`** is a fourth kind in `TableDataSource`, with no other kind (a 400 at `dataSource`).
   - **A side** is its own type, modeled on `UnionBranch`: `as`, `dataSource`, named `columns`, `filters`,
     `search`, `groupBy`, `having`; and `kind` and `on` from the second side on. No `order` or `page`: a side is read
     in full (capped). A side's data source can't be a blend for now (a 400).
   - **The top layer (owner)** is the rest of the `TableRequest`, unchanged: `columns`, `filters`, `groupBy`,
     `having`, `order`, `page`, run in memory, so a value that only exists after the join (net revenue) is a column,
     a filter or an order like any other.
6. **The join (owner, 2026-12-06).** Keys are output columns, equality only: `on` is a list of pairs
   `[earlier side's column, this side's column]`, all of which must match; the left one may be on any earlier side,
   so sides join left to right. No expressions in `on`: a conversion is a column on its own side. Key types must
   match, compared on slot types (8), else a 400 at the pair; `null` never matches. Kinds `inner` (the default),
   `left`, `right`, `full`; no `cross`. An unmatched side's columns are `null`. A hash join, linear in the rows.
7. **Two families of conversion functions (owner, 2026-12-06),** with different names, since 088.4 keeps a set's
   names out of the main registry and one name with two behaviours would confuse a client anyway.
   - **Casts, in PropertySelectors' main registry:** strict, translated by the provider, no culture: `ToInt()`,
     `ToLong()`, `ToDecimal()`, `ToDouble()`, `ToText()`. Number to number and number to text translate cleanly;
     text to number translates (`CAST`) but fails differently per provider (an error on SQL Server and PostgreSQL, 0
     on SQLite, `FormatException` in LINQ to Objects), so it gets a provider probe first. No date casts until a
     probe. `ToText`, not `ToString`, which .NET reads as "always works".
   - **Parsing, QueryShaper's in-memory functions:** safe, with culture and format: `ParseInt(culture?)`,
     `ParseLong(culture?)`, `ParseDecimal(culture?)`, `ParseDouble(culture?)`, `ParseDate(format?, culture?)` (gives
     `DateOnly?`; with a format an exact match, without one the culture's parsing) and `Format(format, culture?)`, the
     other way, for numbers and dates. Text is trimmed; empty or unparsable text gives `null`. The default culture is
     invariant; an unknown culture (or any, on a server in invariant-globalization mode) is a 400 at the column,
     checked when the request is parsed.
   - **A cast that fails during an in-memory read** (`ToDecimal()` on a row set's "n/a") is a 400 at the column, not
     a 500; the docs point text to the Parse family.
   - **The in-memory set is on everywhere** on a row set and in a blend's top layer (filters, order, `having`), since
     everything there already runs in memory: amends 088.9 there only.
8. **References in the top layer (owner, 2026-12-06).** Every side's columns are `alias.Column`, the first side's
   included: no side is special. A bare name is a 400 even when only one side has it, so a column added to another
   side later can't break a saved report. Aliases are plain identifiers, unique ignoring case (a 400 at
   `blend[i].as`); a side's column names are unique ignoring case. Errors and response columns use the client's text.
   Completion and descriptions offer the aliases and each side's columns with their types (async when a side is a
   row set). **Built from what exists:** each side's output goes into a `UnionRow`, as a union branch's named
   columns do, and the sides are joined into 091's nested `JoinRow`, with aliases rewritten to paths
   (`s.Spend` → `Right.M0`). So a side has the union's caps (`MaxUnionColumns` per type), counting only the columns
   it selects, and number keys of different widths match (an `int` slot is a `long`).
9. **Other databases and providers (owner, 2026-12-06).** `WithContext` binds one object, which needn't be a
   `DbContext`: the app binds its own composite (`record ReportContext(SalesDb Sales, HrDb Hr, …)`) and registers
   sources and row sets on it. No new API. **One side is one query:** joins, relations and unions inside a side
   can't cross contexts (EF throws; the core can't see EF to check, 006), and the docs say so; across a blend's
   sides any mix works. Sides run one after another (two on one `DbContext` can't run at once, and the core can't
   tell). Future providers: any LINQ provider already plugs in through `AddSource`; others come in as row sets. The
   blend is built on an internal side contract (column names and types, rows), so a new kind of data source touches
   only that; it stays internal until a second real kind exists.
10. **Blend limits (owner, 2026-12-06),** all 400s, since the request or its data decides them:
    - `MaxBlendSides`, 4 (0 turns blends off): a 400 at `dataSource.blend[4]`.
    - `MaxBlendSideRows`, 50,000: a 400 at `dataSource.blend[i]` ("the side 'sales' has more than 50,000 rows; group
      or filter it"). A database side reads `Take(cap + 1)`; a row-set side is under this and `MaxRowSetRows`,
      whichever is lower.
    - `MaxBlendRows`, 100,000: the join counts as it goes and stops past the cap, a 400 at `dataSource.blend[i].on`
      ("joining 's' gives more than 100,000 rows; check that its keys are unique").
    - Time is the app's `CancellationToken` and request timeout.

11. **Proposed in the write-up, accepted (owner, 2026-12-06):**
    - Cursor paging on a blend's top layer is a 400, as on unions, joins and row sets.
    - A blend's top layer with no order is ordered by the sides' positions: each side's own order of reading (`Index`
      on a row set, the group keys on a grouped side, the key otherwise, as 091.d), joined left to right.
    - `search` on the top layer is a 400: a blend has no search configuration of its own, and each side has
      `search`.
12. **A side's keys are its own columns (owner, 2026-12-06, during the build).** A side's `groupBy` lists names of
    its `columns`: those columns are read on each row and are the keys; every other column is read on the group. So
    every column a side outputs has a name, grouped or not, and a key needs no text of its own. A key on a database
    side can't use an in-memory function (the database groups), a 400 at the column; on a row-set side it can.
    Amends the example in 5: the sales side's key is `"Month": "Month"`, the sheet side parses its month
    (`"Month": "Month|ParseDate(\"MMM yyyy\")"`) so the key types match, and the top layer formats it
    (`"sales.Month|Format(\"MMM yyyy\")"`).
    - Considered: keys computed after reading (the database groups by the part before an in-memory function, which
      then runs on each key): 5's example works as written, but two keys that format alike give two rows with the
      same key, which a join then multiplies. Named keys as an object (`"groupBy": { "Month": "Month" }`): a second
      shape of `groupBy` next to the top layer's list.
13. **The casts, after the provider probe (owner, 2026-12-06).** The probe (`CastProbeProviderTests`; EF Core 9, SQLite,
    SQL Server 2022, PostgreSQL 17) found more differences than 7 assumed, so the casts are narrower. Amends 7:
    - **No text to number.** `int.Parse` and friends translate nowhere, and `Convert.ToInt32(string)` and friends not on
      SQLite; where they translate, one bad row fails the query, and the providers disagree (`""` is 0 on SQL Server,
      `"0x1F"` is 31 on PostgreSQL, SQL Server's decimal is `decimal(18, 2)`). Text goes through the Parse family, in
      memory.
    - **`ToInt()` and `ToLong()` take any number and truncate on every provider** (PostgreSQL's cast rounds: the cast
      is built on `Math.Truncate`). On SQLite, truncating a `decimal` needs `UseDecimalMathAsDouble`, as `Truncate()`.
      Out of range is an error, never a wrapped value (a checked conversion in memory).
    - **`ToDouble()` takes any number.**
    - **`ToDecimal()` takes integers only** (from a `double`: `decimal(18, 2)` on SQL Server, text on SQLite).
    - **`ToText()` takes integers, `decimal` and `bool`**, not `double` (six significant digits on SQL Server); a
      decimal keeps the scale the database stores. Dates, `Guid`, `char` and enums wait for a probe.
    - **The 400 of 7 is now an overflow:** on a row set or a blend's top layer, `ToInt()` or `ToLong()` out of range is
      a 400 at the part of the request that holds it (`columns[i]`, `groupBy`, `filters`, `having`, `order`), and at
      the side's column for a side. Piped only, in the new `FunctionCategory.Conversion`.
    - Considered: rounding, or integers only with an explicit `Round()|ToInt()` (truncating matches C#'s cast and
      three of four engines); `ToDecimal()` from a `double` with the differences documented.

**Considered:**
- **A lookup through an app-written in-memory function** (a dictionary from the sheet, keyed by the month): works
  today for one known sheet, but an app can't foresee a report builder's sheets and keys, and it can't add rows
  that exist only in the sheet.
- **A join inside one query** (the 2026-12-02 options): a two-step join that filters the database by the sheet's
  keys, or a temporary table. Both keep the sheet inside one provider's query; blends don't need to.
- **A report over another report's result** (one database side, then a join): a special case of blends, with one
  side treated differently.
- **A separate package on top of QueryShaper:** splits one request across two libraries; the core grows by the same
  amount either way.
- **Typed row sets with app-declared column types** and runtime-generated row types: friction for the app (it must
  parse culture-dependent text) and `Reflection.Emit` for every column list.
- **A delegate on the upload's name**, and a structured key: the first ties row sets to uploads, the second is more
  API for what a string already carries.
- **The conversion functions as one family** (in-memory `ToInt` and friends): would take the names PropertySelectors'
  casts need (088.4).
- **One `Cast("int")`** (the result type on a string literal), **`AsInt`** (C#'s `as` doesn't convert),
  **`TryParseInt`** (long, and .NET expects a `bool` back), **`TryInt`** / **`TryDate`**.
- **Bare names in the top layer when unambiguous**; **an unprefixed first side**, as 091's source.
- **A new `WithContext` form for several contexts:** the app's composite does the same with no API.
- **`blend` as its own property of the table request,** beside `dataSource` (owner, 2026-12-06): one level less, but
  it brings back flat fields with rules between them (092), needs completion and description overloads that take
  the blend or the whole request, and leaves a nested blend (a side that's a blend) nowhere to live.

**Consequence:** QueryShaper gains `AddRowSets`, `RowSet`, `TextRow`, the `rowSet` and `blend` kinds of
`TableDataSource`, the blend side type, the Parse family and `Format`, `CompleteAsync` / `DescribeSourceAsync`, and
five options (`MaxRowSetColumns`, `MaxRowSetRows`, `MaxBlendSides`, `MaxBlendSideRows`, `MaxBlendRows`); a minor
under 032. PropertySelectors gains the casts in a minor of its own, after their probe. Names
(owner, 2026-12-06): the working names are kept (`TextRow`, `rowSet`, `blend`, `AddRowSets`, `RowSet`, the five
options), as are the function names. The side type's C# name is settled in the build.

### 094: QueryShaper and the EF add-on move to `net10.0` and EF Core 10 (2026-12-07)
**Status:** accepted (owner, 2026-12-07). Amends 037.1 for QueryShaper and the EF add-on. From Shapely Lens finding R2.
**Context:** both packages target `net9.0` with EF Core 9.0.10. .NET 9 went out of support on 2026-11-10, and the
Shapely Lens demo runs on EF Core 10.0.15 with nothing documented about it. 037 kept the preview on `net9.0` until 1.0.
**Decision:**
1. `Steverzag.QueryShaper` and `Steverzag.QueryShaper.EntityFrameworkCore` target `net10.0` only, on EF Core and
   `Microsoft.Extensions.*` 10.0.15. `0.13.0-preview` is the last release for `net9.0`; it stays on NuGet and its tags
   mark the source. No `net9` branch: one is cut from the tag if a fix is ever needed.
2. `Steverzag.PropertySelectors` stays on `net9.0`: it has no dependencies, runs unchanged on .NET 10 and needs no
   release for this.
3. The provider presets and the docs' tables are re-measured on EF Core 10. `MemberFilter.Portable` (PropertySelectors)
   isn't widened: it doesn't depend on EF and stays as measured on EF Core 9, so it is a subset of every EF 10 preset
   (`DateOnly.DayNumber` now works on all three providers but stays out of it).
**Considered:**
- **Multi-target `net9.0;net10.0`:** two EF majors to test for a runtime nobody should start on.
- **A README line only:** leaves the presets measured on an EF version consumers no longer use.
- **Widening `Portable`:** a PropertySelectors release, and a `Portable` that's wrong on EF 9.
**Consequence:** breaking for consumers on .NET 9 (package validation's PKV006, suppressed). The EF 10 re-measure
widens the presets (SQL Server: `Microsecond`, `Nanosecond`, `DayNumber`; SQLite: `DayNumber`), drops `decimal`
from SQLite's unsortable types and `ulong` `In` / `NotIn` from its unsupported conditions; `DateOnly` differences
translate on every provider without `UseDateDifferenceTranslation`, and `IsEmpty` on a complex property translates.
EF Core 10 also sends a value list as one parameter per value instead of one JSON parameter.

### 095: Remove every obsolete member and the `$FN_` hint before 1.0 (2026-12-09)
**Status:** accepted (owner, 2026-12-09). Prerelease sprint, theme 1. Ends the obsolete periods of 077 (the `$FN_`
hint), 083 (the `Group*` API) and 086 (the `Apply…` and `Next` names, the members moved to `IQueryShaperPipeline`).
**Context:** about 45 `[Obsolete]` members across the three packages, each with a replacement shipped at least five
previews ago, plus `LegacySyntax`: a table of the grammar 0.3 tokens that turned `$FN_ELM_FIRST` into "Write
'First()'". Both demos had moved off all of them. Removing them is allowed while the packages are `0.x` (032).
**Decision:**
1. Every `[Obsolete]` member and type is removed: PropertySelectors' `MemberFilter.Next` and
   `FunctionDescriptor.Token`; QueryShaper's `GroupRequest`, `GroupOrder`, `GroupedQuery`, `GroupedPage`,
   `GroupColumn`, `GroupColumnKind`, `ApplyGrouped(Paged)`, the `Apply…` names on `IQueryShaper` and the trusted
   extensions, `IQueryShaper.Next`, and the `IQueryShaper` members that moved to `IQueryShaperPipeline`; the EF
   add-on's `ApplyGroupedPagedAsync`, `ApplyPagedAsync` and `ApplyCursorPagedAsync`.
2. `IQueryShaper`'s `Search`, `Filter`, `Order` and both `Query` lose the default bodies that forwarded to the old
   names: a hand-written shaper implements them. `Complete` keeps a default body, which throws
   `NotSupportedException` as the other describe members do.
3. `QueryShaperPipeline.For` returns the shaper when it implements `IQueryShaperPipeline` and throws
   `NotSupportedException` otherwise; the adapter over the old members goes.
4. `$` stays reserved (077.4). Text in the grammar 0.3 form gets the generic error at its `$`, with no migration
   hint.
5. The upgrade notes for these removals stay in the changelogs (the release that obsoleted each one); the guides drop
   their "From `GroupRequest`" section.
**Considered:**
- **Keep the obsolete members until 1.0:** carries code, tests and docs for consumers who already moved.
- **Keep the `$FN_` hint for selectors saved before grammar 0.4:** only previews up to 0.3 wrote them; such a
  selector still fails at the right position.
**Consequence:** breaking for anyone still on the old names (package validation's CP0001 / CP0002, suppressed) and for
a hand-written `IQueryShaper`, which implements the five members and `IQueryShaperPipeline` to use the paging
extensions. Internally, the grouped planner's two wordings become the table's.

### 096: PropertySelectors offers what .NET can express; apps hide functions and operators per piped type (2026-12-09)
**Status:** accepted (owner, 2026-12-09). Prerelease sprint, theme 2, item 1. Answers the 📌 item "functions that
some providers can't run" in Phase 3, and extends 044 (member filters) and 071's guard model to functions.
**Context:** PropertySelectors knows nothing about databases (section 1), yet a function was added only if SQLite,
SQL Server and PostgreSQL all ran it: `ToDateOnly()` refuses `DateTimeOffset` and `ToTimeOnly()` was taken out. The
rule wasn't held either: grammar 0.8's `Add…`, comparisons and `Min` / `Max` on a `DateTimeOffset` fail on SQLite
with a 500, and a selector's `==` on one compares the stored text (wrong rows, no error). Members, orders and filter
conditions have a per-provider guard; functions and operators had none, and `MemberFilter` could only hide
properties. `Replace` took over a built-in's name for every piped type, and the built-ins are internal, so a
replacement for one type had to reimplement the others.
**Decision:**
1. PropertySelectors offers what .NET can express. Which functions an app exposes is the app's decision (QueryShaper,
   and through its presets the EF add-on), not the library's.
2. The mechanism is in PropertySelectors, on `MemberFilter` (its name is for theme 4): rules that hide functions,
   next to `Except` / `Only` for members, composing the same way (the strictest wins). Every path that takes the filter
   (parse, `Complete`, describe, groups, joins, blends) applies them. The presets stay in the EF add-on, built from a
   probe as 071's are.
3. A rule sees `FunctionContext(Name, PipedType, IsBuiltIn)`: the function's grammar name, the type of the piped
   value (`null` for a function with none, such as `Now()`), and whether the overload that accepts that type is a
   built-in. Not the full overload: no known provider gap depends on argument types; a field can be added later.
4. A hidden function is reported plainly, as a `SelectorParseException` at its position ("'AddDays' isn't available
   for a DateTimeOffset value.", wording to settle), a 400 at the field's path in QueryShaper. Unlike a member it
   isn't masked as missing: functions are the documented grammar, not the app's model. `Complete`,
   `FunctionCatalog.After` and the descriptions leave it out for that piped type.
5. Provider presets hide built-ins only (`IsBuiltIn`). A function the app registers is the app's responsibility; it
   can hide it with its own rule.
6. `Replace` becomes an override per name and piped type, the unit exclusion uses: an app's overloads under a
   built-in's name win for the piped types they accept, and the built-in keeps the rest. An app that declares every
   type takes the whole name. When both accept a piped type, the app's wins; no ambiguity error. The option's name is
   for theme 4.
7. Operators inside a selector (`==`, `!=`, `<`, `<=`, `>`, `>=`, arithmetic) go through the same rules: the symbol
   is the name, the left operand's type the piped type, and `IsBuiltIn` is always true (no registration takes a
   symbol).
**Considered:**
- **Keep offering only what every provider runs:** blocks `ToDateOnly()` for apps whose timestamps are all
  `DateTimeOffset` (the Shapely Shop), and doesn't hold for what already shipped.
- **The guard in QueryShaper only (`QueryShaperOptions.UnsupportedFunctions`):** `Complete` and the catalog would be
  filtered after the fact, and an app using PropertySelectors alone gets nothing.
- **A separate `FunctionFilter` type:** a second object through the ~60 places that take the member filter, more
  overloads on `Parse` / `CompleteWith`, and two presets per provider.
- **Name only, or whole signatures:** a name is too coarse (`ToDateOnly()` on `DateTime` vs `DateTimeOffset`);
  signatures are finer than any known gap and harder to fill while completing.
- **Mask a hidden function as unknown:** protects nothing, and confuses a client reading the docs.
- **Make the built-in selectors public so a replacement can delegate:** a large API to freeze for one use.
- **A separate operator rule, or operators left out:** a second API for the same idea, or the wrong-rows case stays
  silent.
- **Turn EF's translation error into a 400 in the add-on:** only after the query runs, no help for `Validate` or the
  descriptions, and wrong-rows cases never throw.
**Consequence:** with no preset configured (`MemberFilter.All`), the database still throws, as it does for members.
Functions waiting on the guard can be built: `ToTimeOnly()` from a `DateTime`, `ToDateOnly()` / `ToTimeOnly()` from a
`DateTimeOffset`; the shipped `DateTimeOffset` gaps and the `Diff…` gaps (065) get preset rules. `FunctionCatalog`
lists an overridden name's overloads from both sources. Breaking for an app relying on `Replace` taking every type:
it now keeps the built-in for the types it doesn't declare.
**Settled in the build (2026-12-10, step 4a, with 109.2, 113, 114 and 125):**
8. The piped type a rule sees, and that picks between an app's function and a built-in (6), is the value the function
   works on: the target for a function that takes it as its target, the piped value or else the first argument for one
   that takes it as its first argument (`Round(Price, 2)` sees `decimal`, as `Price|Round(2)` does), and `null` for one
   that refuses a piped value. A nullable's underlying type; a collection as it is. `FunctionContext` has no argument
   types (3), so `Lines|Max(At)` shows the rule a collection of rows, not `At`'s type; a preset that needs it is for 4b.
9. The non-generic form parses before types are known: there the app's function is used, and a rule sees a `null`
   piped type. QueryShaper builds generic selectors only (108), so requests aren't affected.
10. The wording: "'AddDays' isn't available for a DateTimeOffset value.", "'Now' isn't available here." for a
    function with no piped value, and the same for an operator ("'==' isn't available for a DateTimeOffset value."),
    each with the name as the error's `Token` at its position. An operator's rule always sees `IsBuiltIn` true.
11. Added beside 113.1: `OperatorCatalog.After(type, policy)`, since completion and descriptions offer operators too.
    `FunctionDescriptor.IsBuiltIn` and `FunctionMatch.ShadowsBuiltIn` (working names) carry 125.2's mark;
    `FunctionCatalog.Find(name)` returns the app's function when there is one.
12. The shaper's policy adds the preset's function rules to the app's (`OnlyFunctions(preset.Allows)`), as it already
    did for members; `IQueryShaper.Policy` (113.2) is that policy, with the relations of a shaper bound to a context.

### 097: The EF add-on makes what the libraries build run; provider fallbacks move into per-source presets (2026-12-09)
**Status:** accepted (owner, 2026-12-09). Prerelease sprint, theme 2, item 2. Builds on 096 (function rules and
overrides on `MemberFilter`); replaces the fallbacks of 065 (`UseDateDifferenceTranslation`) and the decimal and
double rounding fallbacks.
**Context:** the EF add-on holds provider-specific code of two kinds. `ValueOverflow` turns a database overflow from a
request's casts or arithmetic into a 400, recognizing SQLSTATE `22003` and SQL Server's errors 8115 / 232 (by type
name and reflection). Three interceptors (`UseDateDifferenceTranslation`, `UseDecimalMathAsDouble`,
`UseDoubleRoundingAsDecimal`) rewrite EF's query tree so `Diff…` and the rounding functions run on SQL Server, SQLite
or PostgreSQL; they rewrite every matching expression in the context, the app's own LINQ included, and must be
registered for every context of a type because EF caches by the original expression. A fourth,
`UseAccentInsensitiveSearch`, rewrites only the libraries' own `SearchText.FoldAccents` marker (`unaccent()` on
PostgreSQL, `COLLATE` on SQL Server, an error on SQLite), but shares the setup on the context and the reflection
lookups (added to this decision the same day, from theme 2 item 3). The member filter is one per
shaper, so a report builder reading databases on different providers (Shapely Lens' blends) can't give each its
preset.
**Decision:**
1. The line: the EF add-on makes what the libraries build run on the providers it supports, and reports what the
   libraries build going wrong as a request error. Patching a provider for the app's own queries is the app's job.
2. `ValueOverflow` stays: recognizing a provider's overflow codes for the casts and arithmetic the libraries built is
   the add-on's job; reflection keeps it free of provider packages.
3. Each fallback becomes a provider version of the conflicting built-in, an ordinary LINQ expression built when the
   selector is parsed, carried by the provider preset next to its hide rules (096): `Diff…` on SQL Server
   (`EF.Functions.DateDiffMinute` plus microseconds) and SQLite (ticks), `DiffMonths` / `DiffYears` where they need
   it, `Round` / `Ceiling` / `Floor` / `Truncate` on a `decimal` on SQLite (in `double`), and `Round(n)` on a `double`
   on PostgreSQL (in `numeric`). Which build wins: the app's own override (096.6), then the preset's, then the
   built-in. The built-in definition is unchanged and is the one that runs in memory. Accent-insensitive search
   (`ignoreAccents`) the same way: the preset carries the provider's way to fold accents (`unaccent()`, `COLLATE`),
   built with the search expression; with none (SQLite), an `ignoreAccents` search is refused.
4. The four interceptors and their `Use…` methods are removed.
5. A source can carry a preset: `AddSource(name, factory, preset)`. It combines with the shaper's filter: hiding takes
   the strictest of both (the shaper's holds the app's rules, the source's the provider's), and the provider versions
   come from the source's preset. A source with none uses the shaper's filter alone; an app on one database can keep
   setting the preset on the shaper. `Complete` and the descriptions read the preset from the registration, so they
   need no context. Each blend side parses with its own source's preset; the top layer stays in memory with the
   built-ins. **Amended by 099 (same day):** the preset goes on a store (a group of sources one query engine reads),
   not on each source; the top layer in memory applies the shaper's filter (the app's rules), not `All`.
**Considered:**
- **Keep the interceptors, document that they reach the app's queries:** crosses the line of 1, and keeps the
  "register it for every context of a type" caveat.
- **Detect the provider from the `DbContext` at read time:** describing and completing have no context, and the
  choice would be invisible in code.
- **One preset per shaper only:** a report over databases on different providers gets the wrong rules on all but one.
**Consequence:** breaking for apps calling the four `Use…` methods: they set the preset instead (on the shaper or the
source). SQL Server's `EF.Functions` is still found by reflection (per-provider packages: theme 2, item 3). Where
QueryShaper evaluates in memory, and unions across contexts: theme 2, item 4. `MemberFilter` now also carries provider
versions of functions, which weighs on its name (theme 4).

**Settled in the build (2026-12-10, step 4b, with 098.4, 101 and 116.3; names confirmed by the owner the same day):**
6. A provider version is `SelectorPolicy.RewriteBuiltIn(name, appliesTo, rewrite)`: when the built-in
   `name` is chosen at parse time for a piped type `appliesTo` accepts, the expression it builds goes through `rewrite`.
   The result must have the same type (an `InvalidOperationException` otherwise, naming both types: a bug in the
   preset, not a request error); an app's function under the name is never rewritten; several rewrites of a name run
   in the order added. The built-in itself is unchanged, so memory runs it as defined (099.2).
7. The shaper's policy is `options.SelectorPolicy.And(preset.Policy)`: members and functions
   pass where both allow them, and the rewrites of both apply, the app's first. It replaces 096.12's
   `OnlyFunctions(preset.Allows)`, which couldn't carry rewrites. `IQueryShaperFactory.Create(policy)` composes the
   same way.
8. Accent folding is `QueryPreset.FoldAccents`, a `Func<Expression, Expression>?`. The shaper's search
   replaces each `SearchText.FoldAccents` call on a row's value with it; the search text stays folded in .NET, which
   EF sends as a parameter. The default folds in .NET (in memory). `null` means the database can't fold, and a shaper
   whose configured search ignores accents then fails at startup (`InvalidOperationException`), as 3 asks.
   `WhereSearch(…, ignoreAccents: true)` used directly on an EF query, outside the shaper, isn't translated.
9. The presets: SQL Server rewrites `Diff…` (`DateDiffMinute` plus microseconds, `DayNumber` through `DateDiffDay`,
   `UtcDateTime` through `AT TIME ZONE`) and `Round`, and folds with `COLLATE Latin1_General_100_CS_AI`; PostgreSQL
   rewrites `Round` and folds with `unaccent()`; SQLite rewrites the decimal math (`Round`, `Ceiling`, `Floor`,
   `Truncate`, `ToInt`, `ToLong`) into `double` and `Diff…` on `DateTime` into ticks, hides `Diff…` and `Add…` on
   `DateTimeOffset`, and has no fold.
10. Fixed on the way: an order the client sent as text was parsed a second time without the policy, which dropped
    the rewrites; the shaper now applies the order it checked.
11. Left open: an app's own default orders and tiebreakers, configured in code, are still parsed without the
    policy; and a rule still can't see an aggregate's argument type (096.8), so SQLite's `Min` / `Max` on a
    `DateTimeOffset` and `Lines|Max(At)` aren't covered by the preset.

### 098: One preset per provider, a promise for supported providers, and a package per EF provider (2026-12-09)
A query-shaper decision: see [its record](https://github.com/steverzag/query-shaper/blob/main/docs/decisions.md).

### 099: Stores group sources under one preset; in memory, the app's rules apply (2026-12-09)
A query-shaper decision: see [its record](https://github.com/steverzag/query-shaper/blob/main/docs/decisions.md).

### 100: A table order names a column or a field (2026-12-09)
A query-shaper decision: see [its record](https://github.com/steverzag/query-shaper/blob/main/docs/decisions.md).

### 101: The numeric promise, and `Round` rounds half away from zero everywhere (2026-12-09)
**Status:** accepted (owner, 2026-12-09). Prerelease sprint, theme 3, item 5. Complements 098.2's promise; changes
the in-memory result of 024's `Round` at midpoints.
**Context:** `decimal` is exact in memory, on SQL Server and on PostgreSQL, and stored as text on SQLite, where EF
can't order it or take its `Min` / `Max` and the rounding functions run in `double` (024's fallback, a provider
version since 097). `double` is IEEE everywhere. The built-in `Round` builds `Math.Round(x)` / `Math.Round(x, n)`,
which .NET rounds half to even, while SQL Server, PostgreSQL and SQLite round half away from zero; it was documented
as a provider fact. With blends and row sets evaluated in memory, the same report could give `10.3` from a database
side and `10.2` from the top layer, which 098's "runs right" promise doesn't allow.
**Decision:**
1. **The numeric promise**, stated next to 098.2's: `decimal` is exact wherever the engine computes in decimal (in
   memory, SQL Server, PostgreSQL); on SQLite, which stores it as text, the rounding functions work in `double`
   precision, and what SQLite can't do on a `decimal` (order, `Min` / `Max`) is a 400 through its preset. `double`
   is IEEE double everywhere; its last digits may differ between engines. Types aren't combined with silent loss: a
   `decimal` with a `double` is refused in a union (089) and, since 103, in arithmetic and the functions that pick a
   common type (a literal takes the other operand's type).
2. **`Round` rounds a half away from zero everywhere** (`2.5` → `3`, `10.25` to one digit → `10.3`), the rule every
   supported database and Excel's `ROUND` use. In memory it builds `Math.Round(x, n, MidpointRounding.AwayFromZero)`.
   Whether EF translates that overload is checked when building; where it doesn't, the provider preset carries a
   version that emits the plain `Math.Round`, which the database already rounds away from zero (097).
**Considered:**
- **Keep .NET's to-even in memory, documented:** one function with two answers depending on where it runs.
- **A rounding mode argument (`Round(2, "even")`):** API nobody asked for, and the even mode would need its own
  translation. Banker's rounding can come later as its own function if asked for.
**Consequence:** breaking in memory at exact midpoints (mostly `decimal`): a compiled selector, a row set or a blend's
top layer now gives `3` for `Round(2.5)`. Databases are unchanged. Without a preset, a database whose EF provider
doesn't translate the `MidpointRounding` overload fails where the plain call worked (098.3: no preset, no promise).
The docs that call the difference a provider fact (`property-selectors.md` under `Max` / `Min`, `query-shaper.md`
under "`ROUND` with digits on PostgreSQL") change when it's built.

**Settled in the build (2026-12-10, step 4b):**
3. None of the three EF providers translates the `MidpointRounding` overload, `int` included. Their presets rewrite
   `Round`: SQL Server and SQLite to the plain `Math.Round` (on SQLite, a `decimal` through `double` as well, 097),
   PostgreSQL through `numeric`, since it rounds a `double precision` half to even. The provider tests compare each
   preset with memory at midpoints. The markdown docs change with step 7.

### 102: Nullability rules confirmed; optional navigations come from the EF model (2026-12-09)
**Status:** accepted (owner, 2026-12-09). Prerelease sprint, theme 3, item 6. Confirms 076, 079.5 and 090b; extends
076.2 through 099.6's model.
**Context:** null propagates like `?.` (076), and "can be null" is a `Nullable<T>`, a reference whose C# nullable
annotation says so, or anything read through one; unannotated code counts as not null (076.2). `&&`, `||` and `!`
refuse a `bool?` with a hint (079.5); relation keys of `int` and `int?` are lifted at registration (090b); a cast in
the non-generic form declares no type until built. All of them hold together. The gap: in an app without nullable
annotations, a value read through an optional navigation (`Shipment.ShippedAt`, a `DateTime`, on an order without a
shipment) is declared non-nullable, SQL returns `NULL`, and EF fails to materialize it, a 500 against 098.2's
promise (in memory, a `NullReferenceException`).
**Decision:**
1. 076, 079.5, 090b and the casts' rule are confirmed unchanged.
2. A member filter can say a member can be null even when its type and annotation don't (a provider-neutral hint in
   PropertySelectors, read wherever 076.2 decides "can be null").
3. The EF add-on fills it from the model the store's preset already holds for `MappedOnly` (099.6): a navigation
   whose foreign key isn't required can be null, annotated or not. Then 076's lifting does the rest: `ShippedAt`
   reads as `DateTime?`.
**Considered:**
- **Document it only (turn on nullable annotations):** the 500 stays for unannotated apps, common in older EF code.
- **Every unannotated reference nullable:** rejected in 076; every value behind a required navigation would become
  nullable.
**Consequence:** in unannotated apps, values behind optional navigations change from `T` to `T?` in declared types
and descriptions (breaking for those, and what SQL already returned). Without a store model (no preset or no
`MappedOnly`), 076.2's annotation rule alone applies.

**Settled in the build (2026-12-10, step 4c):**
4. The hint is `SelectorPolicy.MayBeNull((type, property) => …)` (name confirmed): the type the member is read on and
   the member. It applies to references other than collections (a value type already says whether it can be null),
   hides nothing, keeps `IsAll` false, and `And` joins two hints with "or". A selector keeps the hint it was parsed
   under, as it keeps its custom members, and building puts it back in scope, so the declared type, the built type and
   the value agree (076).
5. `MappedOnly` fills it: a reference navigation whose foreign key isn't required (on the dependent), or whose
   dependent isn't required (on the principal), can be null. Collections are left alone.
6. What 102's context called a 500 is, for a table, a column declared `DateTime` that reads `null` (tables read
   boxed values); a typed result fails. With the model, it's declared `DateTime?`.

### 103: Numeric types combine by C#'s promotion; a literal takes the other operand's type (2026-12-09)
**Status:** accepted (owner, 2026-12-09). Prerelease sprint, theme 3, item 7. Confirms the literal forms (`42`,
`5L`, `9.99`, `9.99m`); changes how arithmetic, `Coalesce`, `If` / `Switch` and `Max` / `Min` pick a common type.
**Context:** literals follow C#: an integer is `int` (`long` if it doesn't fit), a `.` or an exponent makes a
`double`, `L` a `long`, `m` a `decimal`. The common type comes from one rank list (`byte` < `short` < `int` < `long`
< `float` < `double` < `decimal`, signed and unsigned sharing a rank), which departs from C# three ways: a `decimal`
with a `double` gives `decimal` (C# refuses it, and a union refuses it, 089); `byte + byte` stays `byte`, which
expression trees don't define `+` on, so it fails when built rather than as a 400; and `int` with `uint` gives
whichever operand comes first, so `a + b` and `b + a` differ.
**Decision:**
1. Types below `int` (`byte`, `sbyte`, `short`, `ushort`) are promoted to `int`, as in C#.
2. `uint` with a signed type gives `long`; `ulong` with a signed type is a 400 with a cast hint (`ToLong()`). The
   result no longer depends on the operands' order.
3. A `decimal` with a `double` or `float` is a 400 with a hint (`ToDecimal()`), as in a union.
4. A numeric literal takes the other operand's type: `Price * 1.1` on a `decimal` is `Price * 1.1m`; `Count() * 2.5`
   stays `double`. Only two non-literal values of different families need an explicit cast. A literal that doesn't
   fit the other operand's type (`1e30` with a `decimal`) is a 400 at the literal.
5. Integer division stays as in C# and SQL (`7 / 2` is `3`).
**Considered:**
- **Keep the rank list:** silent `double` → `decimal` conversions, a failure on `byte`, and order-dependent types.
- **C#'s rules with no literal convenience:** `Price * 1.1` becomes a 400 that every report author would hit.
**Consequence:** breaking for selectors that combine a `decimal` value with a `double` or `float` value (a cast is
needed; literals are unaffected) and for `ulong` mixed with signed types. Small integers and `uint` change only in
cases that failed or depended on the order. Declared types and descriptions follow. 101.1's "no silent loss" now
holds in arithmetic too.

**Settled in the build (2026-12-10, step 4d):**
6. The hint of 3 is `ToDouble()` on the `decimal` value ("Cast the decimal one: 'Price|ToDouble()'"), not
   `ToDecimal()`: `ToDecimal()` takes integers only (101), so `Ratio|ToDecimal()` is itself an error.
7. A literal adapts where C# would refuse the pair, and where C# converts an integer constant to an unsigned type
   (`Unsigned + 1` is `uint`). It's refused only where C# would refuse the pair: `Unsigned * -1` is `long`, as in C#,
   and `Price * 1e30` is the error at the literal, quoted as written.
8. Values of one type keep it in `Coalesce`, `If`, `Switch`, `Greatest` and `Least` (`If(c, Tiny, Tiny)` is `byte`), as
   C#'s `??`, `?:` and `Math.Max` do; only arithmetic promotes `byte + byte` to `int`. `-` gives `int` below `int`,
   `long` on a `uint`, and is refused on a `ulong`.
9. Comparisons keep their widening (`Price > Ratio` compares as before): 103 names arithmetic and the value functions.
10. In conditions, a literal is a parameter and adapts the same way (`Price * 1.1 > 10.5`). The selector's text keeps
    the literal as written (`Price * 1.1`, not `1.1m`).

### 104: A cursor is for stable paging; it covers grouped tables and joins (2026-12-09)
A query-shaper decision: see [its record](https://github.com/steverzag/query-shaper/blob/main/docs/decisions.md).

### 105: Trusted keyset paging; no trusted `let` or `Previous` / `Next` (2026-12-09)
A query-shaper decision: see [its record](https://github.com/steverzag/query-shaper/blob/main/docs/decisions.md).

### 106: Neighbors and in-memory functions in union branches and blend sides (2026-12-09)
A query-shaper decision: see [its record](https://github.com/steverzag/query-shaper/blob/main/docs/decisions.md).

### 107: What the client chooses is read asynchronously (2026-12-09)
A query-shaper decision: see [its record](https://github.com/steverzag/query-shaper/blob/main/docs/decisions.md).

### 108: QueryShaper builds generic selectors only; PropertySelectors keeps both forms (2026-12-09)
**Status:** accepted (owner, 2026-12-09). Prerelease sprint, theme 4, PropertySelectors generic vs. non-generic.
To build.
**Context:** a non-generic `PropertySelector` can be built directly: members and types are checked when built,
names (`:total`) can't be built, and overloads are resolved again then. Its original need inside QueryShaper
(grouped selects, `PropertySelector<IGrouping<K,T>>` couldn't resolve `Key`) went away with 023. The member filter
isn't a difference between the forms: only `filter.Parse<T>()` checks members, and a plain generic parse doesn't
either.
**Decision:**
1. PropertySelectors stays as it is, with both forms. The non-generic form is for types known only at runtime
   (build against an `Expression` parameter of a `System.Type`, no reflection). Its docs state the trade-off: checked
   when built, no names, and members filtered only through `Parse<T>` in either form.
2. QueryShaper builds generic selectors only. The request path already does (`ToGeneric<T>` / `filter.Parse<T>`).
   The one public exception, the trusted `OrderBy<T>(IQueryable<T>, PropertySelector, OrderDirection)`, takes a
   `PropertySelector<T>`; a string still converts implicitly, so calls read the same.
3. DTO fields that carry a selector (`FilterNode.Field`) and the JSON converter stay non-generic: they carry text and
   are converted before anything is built.
**Consequence:** breaking only for callers that pass an already-parsed non-generic selector to `OrderBy`
(`selector.ToGeneric<T>()` fixes it). No change in PropertySelectors beyond docs.

### 109: Naming pass (2026-12-09)
**Status:** accepted point by point (owner, 2026-12-09). Prerelease sprint, theme 4, naming. To build. Groups: A,
names from this sprint (unreleased); B, released working names; C, consistency across both libraries.
**Decision:**
1. **`MemberFilter` becomes `SelectorPolicy`.** Since 096 it rules members, functions and operators, carries extra
   members and names and the "can be null" hint, and is what `Parse<T>` checks against: "member" understates it, and
   "filter" clashes with QueryShaper's row `filters`. Follows: `SelectorPolicy.All`, `policy.Parse<T>(text)`,
   `QueryShaperOptions.SelectorPolicy`, `IQueryShaperFactory.Create(SelectorPolicy)`. `MemberContext`,
   `FunctionContext` and `MemberRulesBuilder<T>` keep their names. Rejected: `SelectorRules` (clashes with
   `MemberRulesBuilder`), `SelectorFilter` (keeps the clash), `SelectorGrammar` (suggests the syntax itself).
2. **Function rules are `ExceptFunctions` / `OnlyFunctions`** on `SelectorPolicy`, over `FunctionContext`, next to
   `Except` / `Only` for members. Operators go through them too, named by their symbol (`f.Name == "/"`), documented
   once; no `ExceptOperators`. Rejected: overloads of `Except` / `Only` (a lambda reading a property both contexts
   have doesn't compile without the parameter type), `HideFunctions` (mixes verbs with `Except`; `Hide<T>` already
   names members of `T`).
3. **`Replace` becomes `Override`** (`FunctionOptions.Override`, `[SelectorToken(Override = true)]`), with 096's
   meaning: the app's overloads win for the piped types they accept, and the built-in keeps the rest, as a C#
   override replaces its own signature. Still opt-in: a built-in's name registered without it is an error. Rejected:
   keeping `Replace` (promises the whole function), `OverridesBuiltIn` (longer; it only applies to built-ins).
   **Amended by 125 (same day):** the flag is removed; an app's function always shadows a built-in per piped type.
4. **`Store` stays** (099): `b.Store(name, preset, …)`, its builder, and `store` in source descriptions. It covers a
   database, an in-memory list or any `IQueryable` provider. A clash with an app's own `Store` entity stays in
   different namespaces. Rejected: `DataStore` (longer, generic), `Database` (a list isn't one), `Engine` /
   `QueryEngine` (sounds like part of QueryShaper), `Connection` (EF's word, suggests an open connection).
5. **Presets.** The type stays `ProviderPreset` (still a preset once the app adjusts it). Each provider package holds
   its presets in a static class of its own (`SqlitePresets.Default`, `SqlServerPresets.Default` with server
   variants beside it, the PostgreSQL one named after its package, point 6). The shaper's option is
   `o.ProviderPreset` (`o.Provider` read as picking EF's provider). **Amends 098.3–4:** `ProviderPresets.For(name)`
   is removed, since the base package can't see the provider packages; an app that picks its database at deploy time
   writes a `switch` over the packages it references. Rejected: `ProviderProfile`, `ProviderRules`.
6. **Provider packages are named by database**, as EF's own providers are: `Steverzag.QueryShaper.EntityFrameworkCore`
   plus `.Sqlite`, `.SqlServer` and `.PostgreSql` (not `.Npgsql`), with `SqlitePresets`, `SqlServerPresets` and
   `PostgreSqlPresets`. One provider per database is supported (098.6), so the name is unique; a second one would
   take a qualified suffix. Casing follows the .NET guidelines and our own types (`PostgreSql`, not Npgsql's
   `PostgreSQL`; NuGet IDs ignore case).
7. **`CursorPaginate` / `CursorPaginateAsync` stay** (105): `Page` → `Paginate` as `CursorPage` → `CursorPaginate`,
   listed next to `Paginate`. Rejected: `KeysetPaginate` (a second word for what the client calls a cursor),
   `PaginateAfter` (odd for the first page, which has no cursor).
8. **Released working names are kept** (group B): `IQueryShaper.Limits` / `QueryLimits`, `FunctionSet.Hint`,
   `SelectorMembers.AddUnavailable`, `SelectorMembers.WithMaxDepth`, `QueryShaperOptions.MaxDescribeDepth`,
   `TableQuery.ForPage` / `TablePageQuery`, `DataSourceKind`, `TextRow`, "in-memory" (`IInMemoryFunctionSelector`,
   `CompleteWithInMemory`) and `ToDateOnly()`. `Relevance()` isn't built; it's named when it is.
9. **The policy's `Apply` pair becomes `WithRules(rules)` / `WithRulesFromAssembly(assembly)`** (group C, after 086),
   next to `WithMembers` and `WithMaxDepth`: the policy is immutable and returns a new one. The other assembly scans
   keep their type's convention: the registry's `Register` / `RegisterAssembly`, the QueryShaper builder's
   `AddInMemoryFunction(s)` (every builder method is `Add…`).
10. **Cursor-table types follow their methods:** `TableCursorPage` becomes `CursorTablePage` and `TableCursorQuery`
    becomes `CursorTableQuery`, sorting next to `CursorTable` / `QueryCursorTable`. `PaginatedList<T>` stays: it's
    shared with `Paginate` and is a list; `Page<T>` would sit next to Razor's `Page` in endpoint files.
11. **The explorer:** `PropertiesExplorer<T>` becomes `MemberExplorer<T>`, `ExplorePropertiesTree(maxDepth, filter)`
    becomes `Explore(maxDepth, policy)`, `SelectorsMetaDataTree` becomes `MemberTree`, and its `Selectors` become
    `Members`: it lists custom members too, "MetaData" didn't match the `Metadata` namespace, and the nodes are members.
    It stays apart from QueryShaper's `Describe…`: the explorer lists what a path can reach, a description what a
    client may use.
**Consequence:** breaking renames, all before 1.0; `[Obsolete]` forwarders where a type isn't renamed (a renamed
type can't forward), and the upgrade notes list every one.

### 110: A preset reads its model from the context type (2026-12-09)
A query-shaper decision: see [its record](https://github.com/steverzag/query-shaper/blob/main/docs/decisions.md).

### 111: Namespaces for the sprint's new types (2026-12-09)
**Status:** accepted (owner, 2026-12-09). Prerelease sprint, theme 5, namespaces. To build with the types.
**Context:** 082 holds in the demos: a read endpoint needs only `Steverzag.QueryShaper`; completion and describe
endpoints add `Steverzag.PropertySelectors.Metadata` (UI tools, by design). A Lens endpoint's import of the EF
namespace is stale.
**Decision:** following 082, `SelectorPolicy` and `FunctionContext` go in PropertySelectors' root; `ProviderPreset`,
its building blocks, `MappedOnly<TDbContext>()` and every provider package's presets class in
`Steverzag.QueryShaper.EntityFrameworkCore` (one namespace whatever the database, as EF's providers share
`Microsoft.EntityFrameworkCore`); the `Store` builder in `Steverzag.QueryShaper.Configuration`; `CursorPaginate` /
`CursorPaginateAsync` in `Steverzag.QueryShaper.Linq`; `CursorTablePage` / `CursorTableQuery` stay in the root.

### 112: `PaginatedList<T>` carries its items in `Items` (2026-12-09)
A query-shaper decision: see [its record](https://github.com/steverzag/query-shaper/blob/main/docs/decisions.md).

### 113: The function catalog through a policy; `IQueryShaper.Policy` (2026-12-09)
**Status:** accepted (owner, 2026-12-09). Prerelease sprint, theme 5, demo helpers. To build with 096.
**Context:** Shapely Shop lists the functions a UI offers per type with the static `FunctionCatalog.After(type)`.
Once 096 hides functions per provider, that list offers what the shaper refuses; completion and descriptions already
go through the policy. Filtering it by hand means building a `FunctionContext` per function and running the policy's
rules.
**Decision:**
1. `FunctionCatalog.After(Type pipedType, SelectorPolicy policy)` leaves out what the policy hides, as
   `MemberExplorer.Explore(maxDepth, policy)` does for members. Without a policy it lists the grammar, and the docs say
   so.
2. `IQueryShaper.Policy` exposes the shaper's `SelectorPolicy`, next to `Limits`: what this shaper accepts.
**Consequence:** additive.

### 114: The in-memory function set is public (2026-12-09)
A query-shaper decision: see [its record](https://github.com/steverzag/query-shaper/blob/main/docs/decisions.md).

### 115: Contracts kept apart inside one package, ready to split (2026-12-09)
A query-shaper decision: see [its record](https://github.com/steverzag/query-shaper/blob/main/docs/decisions.md).

### 116: The provider recipe: tests assert the preset, probes draft it (2026-12-09)
A query-shaper decision: see [its record](https://github.com/steverzag/query-shaper/blob/main/docs/decisions.md).

### 117: The EF family versions in lockstep; the test kit is a package (2026-12-09)
A query-shaper decision: see [its record](https://github.com/steverzag/query-shaper/blob/main/docs/decisions.md).

### 118: Provider packages are built on public API only (2026-12-09)
A query-shaper decision: see [its record](https://github.com/steverzag/query-shaper/blob/main/docs/decisions.md).

### 119: Three kinds of error; failures caused by the data are a 400 (2026-12-09)
A query-shaper decision: see [its record](https://github.com/steverzag/query-shaper/blob/main/docs/decisions.md).

### 120: Division by zero gives `null` everywhere (2026-12-09)
**Status:** accepted (owner, 2026-12-09). Prerelease sprint, theme 7. To build. Amends 119.3: division by zero is no
longer a data error.
**Context:** `x / 0` is `null` on SQLite and in in-memory columns, and fails the whole read on SQL Server,
PostgreSQL and in memory on `int`.
**Decision:**
1. A division (`/`) builds as `b == 0 ? null : a / b`, translated to a `CASE`; one zero row gives one empty
   cell, as a spreadsheet's `#DIV/0!` marks a cell without failing the sheet.
2. Its declared type is nullable (`decimal` → `decimal?`), under 102's rules: the value can be missing.
3. Same in every engine: SQLite, SQL Server, PostgreSQL, in memory and in-memory columns.
**Considered:** a 400 everywhere (after 119): types unchanged, but one zero row fails the whole report and every
author writes `If(Orders == 0, null, Revenue / Orders)`.
**Consequence:** breaking for declared types of divisions; a `CASE` per division in the SQL.

**Settled in the build (2026-12-10, step 4d):**
4. A division by a literal other than zero (`Quantity / 2`, `Price / 100`) has no guard and keeps its type: it can't
   divide by zero. A division by a zero literal (`Price / 0`) is guarded, and gives `null`.
5. There is no `%` in the grammar, so nothing else divides.
6. `DivisionProviderTests` in the kit holds each provider to it: `int`, `double` and `decimal` divided by a value
   that's zero on one row give `null` there and the in-memory values elsewhere, and `x / y == null` filters in SQL.

**Amended (owner, 2026-12-17, finding R33):**
7. In a request, `Sum` of a value that is always `null` is `0`, and `Min` and `Max` are `null`, with nothing read: what rows in memory give.
   Some databases refuse an aggregate of a bare `NULL`. The rule is the core's, since it's true of any source; a version per preset was
   considered. The app's own selectors (maps, default orders) don't have it. `Max(If(Flag, Id / 0, Id / 0))` and
   `Max(DateOnly("2000-01-01"))` still fail on SQL Server: after 1.0.

### 121: A client reads only messages the libraries wrote (2026-12-09)
A query-shaper decision: see [its record](https://github.com/steverzag/query-shaper/blob/main/docs/decisions.md).

### 122: Safe defaults for a public endpoint; blends are opt-in (2026-12-09)
A query-shaper decision: see [its record](https://github.com/steverzag/query-shaper/blob/main/docs/decisions.md).

### 123: Property-based tests for the parser and the request binder (2026-12-09)
**Status:** accepted (owner, 2026-12-09). Prerelease sprint, theme 8, fuzzing. To build.
**Context:** no test project uses property-based or fuzz testing; the parser has some 120 probe selectors (030),
the binder its example tests.
**Decision:**
1. CsCheck property tests (MIT, shrinks a failure to its smallest form), on invariants, not expected outputs.
2. **The parser:** random strings and grammar-shaped ones (real tokens, then mutated). It parses or throws
   `SelectorParseException` (never another exception or a stack overflow), within a time budget; what parses
   round-trips through `ToString()`; the generic and non-generic forms agree on validity.
3. **The binder and the shaper:** valid sample requests (grid, table, union, blend, cursor) mutated (wrong JSON
   types, huge or negative numbers, deep nesting, nulls, unknown fields). Binding gives the request or a
   `JsonException`; shaping gives a result or a `QueryRequestException`; every message passes 121's check; each case
   ends within its budget.
4. A few hundred cases per property in the normal run; a `Fuzz` category with many thousands before each release. A
   failing seed becomes a regular regression test.
**Considered:** coverage-guided fuzzing (SharpFuzz with libFuzzer) now: a separate harness and long runs; a later
item if the property tests keep finding bugs.
**Settled in the build (2026-12-10, step 5b):**
5. 2 is `ParserPropertyTests` (PropertySelectors tests, CsCheck 5.0.2) over a model with every scalar kind, a
   navigation and collections. Text comes from five generators: grammar-shaped (paths, literals, functions, operators,
   groups, nested to depth 3), the same with one edit (a token put in, a piece taken out or repeated, cut short), token
   soup, random characters, and deep text past the limits (3,000 parentheses, minus signs, pipes, operands). The time
   budget is one second a parse. A round trip compares `ToString()` written twice and the expressions built from both;
   a guard test checks that at least 15% of grammar-shaped text parses, so the round trips aren't empty. 300 cases a
   property in the normal run; the `Fuzz` category comes with 5c.
6. Sweeps of 100,000 cases a property found six bugs, fixed in the build, each now a regular test (4): a piped number
   with a signed exponent (`1E+30|Sign()`) recursed to the depth limit; a piped negative literal lost its parentheses
   in `ToString()`; `-(0)` was written `-0`, which reads back as `0`, so a minus before a number in parentheses now
   folds into it as one without parentheses does; a grouped literal piped in a condition was a parameter, not a
   constant (079.7); `(null)` piped in a condition threw `ArgumentNullException` (generic) or parsed (non-generic), and
   is refused; a division by a literal past `decimal` overflowed in the division-by-zero check (120).
**Settled in the build (2026-12-10, step 5c):**
7. 3 is `RequestPropertyTests` (QueryShaper tests): twelve valid requests (grid, cursor, table, grouped table, a named
   source, a union, a blend, cursor tables) mutated one to three times at the JSON level (a value replaced by one of
   the wrong types, extremes, long text, deep nesting, nulls; a property removed, renamed or added; an array item
   repeated; the text cut short), then bound and run on the SQLite test database through `SqlitePresets.Default`, as
   124's promise holds with a preset. Binding gives a request or a `JsonException`; running gives a result or a
   `QueryRequestException` that passes 121's check (`MessageLeakTests`' pattern), within five seconds. A test checks
   that each unmutated sample runs. About 45% of mutated requests bind.
8. The `Fuzz` category is a `[FuzzFact]` in each test project, skipped unless `FUZZ` is set:
   `$env:FUZZ=1; dotnet test --filter Category=Fuzz`. It runs the same properties with 100,000 cases (parser; 10,000
   for deep text) and 20,000 (requests). A failure becomes a regular test of the shrunk input, named for what it
   checks, rather than a replayed seed: the seed depends on the generators, which change.
9. The request sweeps found one bug, fixed: a filter or `having` condition with an empty `field` threw a
   `NullReferenceException`; it's a 400 ("The field can't be empty.", as a table order already said). The empty
   selector stays the root itself (the grammar's `empty` rule, frozen by 126); QueryShaper refuses it where a field
   is needed.

### 124: The trust model in one place; `MaxValueLength` (2026-12-09)
A query-shaper decision: see [its record](https://github.com/steverzag/query-shaper/blob/main/docs/decisions.md).

### 125: An app's function shadows a built-in of the same name; no `Override` flag (2026-12-09)
**Status:** accepted (owner, 2026-12-09). Prerelease sprint, theme 9, grammar freeze. To build with 096. **Amends
109.3:** the `Override` flag (formerly `Replace`) is removed.
**Context:** 077.8 ships a new built-in name in a minor release; 109.3 made registering a built-in's name without
`Override` a startup error. Together, an app that registered `Median()` at 1.0 would fail at startup on the minor
that adds a built-in `Median()`.
**Decision:**
1. An app's function always shadows a built-in of the same name, for the piped types it accepts (096's rule); the
   built-in keeps the rest. No flag: `FunctionOptions.Override` and `[SelectorToken(Override = true)]` go away.
2. Completion and the catalog mark a shadowed built-in, so it isn't a surprise.
3. Adding a built-in can't break an app; 077.8 holds.
   The other startup errors that compare an app's names with built-ins follow: a function in a set (an in-memory
   function, 114) shadows a built-in of the same name instead of failing, and the "differs only by case" error applies
   among the app's own functions only (an app's `median` beside a later built-in `Median` both stay, each called by
   its exact name).
4. The grammar's other future space is already safe: text rejected today can gain a meaning later (032), so no more
   punctuation is reserved beyond `$` and `:`.
**Considered:** keeping `Override` with built-ins added after 1.0 yielding silently (two rules, each built-in
carrying its version); app functions under a prefix such as `app.Median()` (a grammar change; `.` after a name
navigates).
**Consequence:** an accidental clash is no longer an error; the catalog shows it.

### 126: Grammar 1.0 keeps both forms (2026-12-09)
**Status:** accepted (owner, 2026-12-09). Prerelease sprint, theme 9, grammar freeze.
**Context:** since 016 every function with a subject takes the piped form, and some keep a static form
(`Round(Price, 2)` ≡ `Price|Round(2)`). After 1.0 a kept form is kept for good.
**Decision:**
1. Both forms stay. The static form reads naturally for math and symmetric functions and is what spreadsheet users
   expect (`ROUND(x, 2)`); the parser tells them apart, and `PipedFormTests` checks they build the same expression.
2. Grammar 0.8 with the sprint's changes (101 `Round` away from zero, 103 numeric promotion, 120 division by zero,
   125 shadowing) ships as grammar 1.0 with PropertySelectors 1.0; later changes follow 032.
**Considered:** static forms only for symmetric operands (`Max`, `Pow`, `Concat`…): one way per subject, but it
breaks saved selectors and buys no clarity.

### 127: Caches are keyed by what the app defines, never by client text (2026-12-10)
**Status:** accepted (owner, 2026-12-10). Prerelease sprint, theme 10, performance. To build.
**Context:** a cache keyed by client text (a parsed selector, a built expression per `(type, text)`) can be filled by
a client sending endless distinct requests. An inventory of `src/` found no such cache: every key is a type, a
registration, a fixed name (the `UnionRow` slots) or a blend width bounded by `MaxBlendSides`. The one cache a client
reaches is EF Core's query cache, keyed by expression shape and bounded by EF; it stays small only while client
values go in as parameters (`ParameterHolder`, 079) and not as constants.
**Decision:**
1. The libraries cache only by keys the app defines: types, registrations, configuration. Nothing is keyed by client
   text or values, and 1.0 has no cache of parsed requests or plans. Parsing is cheap next to a database round trip;
   the benchmark baseline checks that, and if it doesn't hold, a bounded plan cache comes back as its own decision.
2. A test guards the parameters: the same request with different values gives the same SQL with parameters, not
   literals (or one entry in EF's query cache), so a value leaking in as a constant is caught.
3. Security and Performance document what is cached and why a client can't grow it.
**Considered:** a bounded LRU cache of parsed selectors and plans (eviction policy, memory, invalidation when the
configuration changes; no measured need yet).
**Consequence:** every request is parsed and bound again; EF's cache does the expensive part.
**Settled in the build (2026-12-10, step 5a):**
4. 2 is `ParameterProviderTests` in the kit, run on every provider: a request with two values gives the same SQL once
   the parameter declarations are taken out, and neither value appears in it. It covers grid requests (number,
   decimal, string, `Guid` and `In` filters, dates and times, nested groups, the search, a condition's literals, a
   literal variable), table requests (filters, columns and `having` with literals), table pages and cursors. A request
   the preset refuses (SQLite's `DateTimeOffset` comparisons) passes, since it sends no SQL.
5. Shapes that change with the value, on purpose: page 1 (no offset) and page 2 (offset equal to the size, one
   parameter in EF) are shapes of their own, from page 3 on one shape; literals outside a condition and function
   arguments stay constants (079.7), date literals (`DateTime("…")`) included, even inside a condition (kept by the
   owner, 2026-12-10: EF bounds its cache, and the rule stays one rule).

### 128: No AOT promise for 1.0; the limits are annotated (2026-12-10)
**Status:** accepted (owner, 2026-12-10). Prerelease sprint, theme 10, performance. To build.
**Context:** QueryShaper builds queries at run time from client text; EF Core's AOT path (precompiled queries) needs
queries known at compile time, so QueryShaper can't be AOT-compatible by design. PropertySelectors reflects over the
root type's members and calls `MakeGenericMethod` / `MakeGenericType` on types chosen at run time (`Sum<decimal>` over
a client's path), which native AOT can't do for value types it didn't see at compile time; `Compile()` falls back
to the interpreter under AOT and isn't the blocker.
**Decision:**
1. 1.0 promises no AOT support for either library; the docs say so. Supported: server apps on the JIT.
2. The limits are explicit: PropertySelectors' public entry points carry `[RequiresDynamicCode]` and
   `[RequiresUnreferencedCode]`, reflected type parameters carry `[DynamicallyAccessedMembers]`; QueryShaper's entry
   points carry the same. An app that trims or publishes AOT gets a warning at its call to our API, not a failure at
   run time.
3. AOT-friendly PropertySelectors (a source generator for known root types) stays a long-run item (section 3), not
   1.0.
**Considered:** `IsAotCompatible` with every warning fixed (not reachable without the generator); saying nothing
(apps find out at run time).
**Consequence:** trimming and AOT users see warnings up front; nothing changes for JIT apps.
**Settled in the build (2026-12-11, step 5d):**
4. An entry point is what an app can call before reaching any other annotated one. Class-level (constructors and static
   members): `SelectorExpressions`, `PropertySelectorExtensions`, `MemberExplorer<T>`, `FunctionCatalog`,
   `OperatorCatalog`, `SelectorRegistry`; `AddQueryShaper`'s class, `FilteringExtensions`, `OrderingExtensions`,
   `QueryableExtensions`, `Mapper`. Method-level: both `string` → selector conversions,
   `SelectorPolicy.WithRulesFromAssembly`, `CursorPaginate`, `ForCursor`, `CursorPaginateAsync`. Not annotated: the
   extensions on `IQueryShaper` (a shaper comes from `AddQueryShaper`, which warns) and `Paginate` (plain `Skip` /
   `Take`). `[DynamicallyAccessedMembers(PublicProperties | PublicFields)]` on the `T` of `PropertySelector<T>` and
   `MemberExplorer<T>`: an app's generic code that passes its own type parameter is asked to annotate it too.
5. The libraries keep the trim analyzer off (128's "considered": every internal warning fixed isn't reachable); the
   messages name decision 128. `TrimmingAnnotationTests` in both test suites hold the inventory, and `lab/TrimCheck`,
   an app with the trim and AOT analyzers on, shows IL2026 and IL3050 on each call. It stays out of the lab solution,
   so a solution build has no warnings.
6. The analyzer doesn't report a user-defined conversion, so `PropertySelector<Row> s = "Name"` doesn't warn though
   the operator is annotated. A selector does nothing until it's built, through `SelectorExpressions` or the shaper,
   which warn.

### 129: The shape of the docs for 1.0 (2026-12-10)
**Status:** accepted (owner, 2026-12-10). Prerelease sprint, theme 11, docs as a product. To build.
**Context:** `query-shaper.md` (~1,900 lines) and `property-selectors.md` (~1,200) grew release by release; tutorial,
reference, security and provider quirks are mixed in each.
**Decision:**
1. Package READMEs (NuGet): what the package does, the install, one example of 10–15 lines, links. Nothing more.
2. Per library, `docs/` splits into four kinds of page:
   - Getting started: zero to a first request in an ASP.NET app with EF.
   - Guides / recipes: the report builder (sources, unions, joins, blends), cursor paging, a public endpoint
     checklist, adding a provider, custom functions.
   - Reference: the grammar, the request JSON, options and limits with their defaults, functions per provider.
   - Concepts: the trust model and security (124), the kinds of error (119), what is cached (127).
3. Plain markdown in the repo for 1.0 (GitHub renders it); a docs site (DocFX / MkDocs) may come later and take the
   files unchanged.
**Considered:** keeping one guide per library (one page to search, but no path for a newcomer); a docs site for 1.0
(tooling to maintain before there are readers).
**Consequence:** the two guides are rewritten into the new pages; links into the old anchors break once.

### 130: The function reference is generated from the catalog (2026-12-10)
**Status:** accepted (owner, 2026-12-10). Prerelease sprint, theme 11, docs as a product. To build with 129.
**Context:** the function tables in the guides are written by hand and nothing checks them against the code;
`FunctionCatalog` already knows each function's name, category, piped types, arguments, signatures and null behavior.
**Decision:**
1. The functions reference page is generated: a small tool in `lab/` writes it from `FunctionCatalog.All`, one table
   per category (name, both forms, argument types, result type, null behavior).
2. A test generates the page in memory and fails when it differs from the committed file ("run the generator"), so
   the page is always current and a function change shows in the docs diff.
3. Provider support stays hand-written prose beside the generated table, linking to it: it lives in the presets and
   the provider tests (116) check it.
**Considered:** hand-written tables with a test that only checks every name appears (drift in signatures stays
unseen); generating at doc-site build time (no site for 1.0, 129).
**Consequence:** adding or changing a function means rerunning the generator; the test says so.
**Note (2026-12-11, owner):** amends 1: the generator lives in the PropertySelectors test project beside the staleness
test, not in `lab/`, so it moves with the library at the repository split (039); the page is
`docs/property-selectors/reference/functions.md`.

### 131: Changelogs per package, one "Moving to 1.0" guide, decisions as history (2026-12-10)
**Status:** accepted (owner, 2026-12-10). Prerelease sprint, theme 11, docs as a product. To build with 129.
**Context:** each package's `CHANGELOG.md` carries upgrade notes inline with every break. The sprint (096–130) is one
large break across three packages; a preview user going to 1.0 would piece it together from many entries.
**Decision:**
1. The changelogs stay, one per package, Keep a Changelog format: the release-by-release record.
2. One migration guide for all three packages, `docs/upgrading-to-1.0.md`: old → new tables for every rename and
   removal in the sprint, grouped by area (setup, requests, results, presets, grammar). Each changelog's 1.0 entry
   links to it instead of repeating it. Every later major gets the same kind of guide.
3. `decisions.md` and `ROADMAP.md` stay in the repo as design history, outside the reader's path (129); the Concepts
   pages link a decision only where the why helps (the trust model, division by zero).
**Considered:** upgrade notes only in the changelogs (scattered for a jump of several previews); one changelog for
the family (the packages version apart outside the EF family, 117).
**Consequence:** the sprint's builds collect their old → new rows into the guide as they land.

### 132: A preset can write client values of some types as constants; SQL Server does for decimal (2026-12-11)
**Status:** accepted (owner, 2026-12-11). Prerelease sprint, step 6d (expression trees). Amends 079.7 and 127 for the
types a policy names.
**Context:** a client value is an EF parameter (079.7, 127) and EF gives the parameter the store type of what it's
compared with. On SQL Server a decimal parameter is `decimal(18,2)`, from the column or EF's default for a computed
expression, so `Amount < 10.504` ran as `Amount < 10.50` and missed rows that memory, SQLite and PostgreSQL return.
The same holds for a filter value, a decimal `In` list, a cursor value, a union slot value and a double variable
compared with a decimal (converted in the SQL). The provider kit's new `DecimalLiteralProviderTests` showed it.
**Decision:**
1. `SelectorPolicy.InlineValuesOf(params Type[])` returns a policy that writes the client values of those types into
   the expression as constants, not parameters: literals in a condition, filter and having values, `In` lists, cursor
   values, union slot values and request variables. `InlinedTypes` reads them; `And` and every other policy method keep
   them. A nullable type counts as its underlying type.
2. Only the types in `SelectorPolicy.InlinableTypes` can be named; another is an `ArgumentException` when the policy is
   built. The list is `decimal` alone. A type joins it only with a provider probe in the kit that shows a parameter of
   that type changes the answer, and a line here. This keeps an app from inlining a common type such as `int` and losing
   query caching everywhere.
3. `SqlServerPresets.Default` inlines `decimal`. SQLite and PostgreSQL keep parameters (PostgreSQL's `numeric` has no
   default scale).
4. A numeric literal in a comparison takes the other side's type at parse, as in arithmetic (103.4): `Amount < 10.504`
   compares two decimals. Under the policy, a client double converted to an inlined decimal (`Amount < :d`) is
   converted before the query is built.
5. The trusted Linq APIs, which take no policy, keep parameters.
6. Cost: on SQL Server each distinct decimal value compiles its own query. The provider parameter tests skip the
   decimal cases where the preset inlines decimals.
**Considered:** a bool switch for decimals only (a second method per type later); a set with no allowlist (an app could
inline `int`); a flags enum of the allowed types (compile-time check, but the other policy methods take types);
leaving it to the app (each SQL Server app would hit the rounding first).
**Consequence:** other types whose parameters have a fixed precision (`datetime`/`datetime2(n)` and `real` on SQL
Server) aren't inlined; widening the kit's probe to them is the way to find out whether one should be. A `varchar`
column losing Unicode characters isn't fixed by a constant and stays out of this decision.

### 133: A condition field compared with true or false is the condition itself (2026-12-11)
A query-shaper decision: see [its record](https://github.com/steverzag/query-shaper/blob/main/docs/decisions.md).

### 134: Selectors the app writes in code are parsed under the preset of the store they read (2026-12-11)
A query-shaper decision: see [its record](https://github.com/steverzag/query-shaper/blob/main/docs/decisions.md).

### 135: A preset's versions apply only where the database runs them (2026-12-11)
**Status:** accepted (owner, 2026-12-11). Shapely Lens finding R21 against `0.16.0-preview`, and the in-memory case
found while building 134. Applies 099.2 to the app's own in-memory sources. To revisit (owner): how rounding half away
from zero, and built-ins like it, are kept equal across .NET and each database; see the ROADMAP note.
**Context:** each preset's `Round` drops `MidpointRounding.AwayFromZero`, since EF translates `Math.Round(x, d)` to
the database's `ROUND`, which rounds half away from zero on all three, but not the `AwayFromZero` form. The stripped
call still runs in .NET in two cases, where it rounds half to even: (a) a call that reads no row (`Round(2.5)`, a
rounded `let` value), which EF computes in .NET before translating, so `Round(2.5)` was 2 on SQL Server while
`Round(Amount)` of 2.5 was 3; (b) an in-memory source read through a shaper with a database preset
(`shaper.Query(list.AsQueryable(), request)`), where the whole query runs in .NET under the preset.
**Decision:**
1. A preset's rewrite of `Round` (and SQLite's decimal math as `double`) leaves a call alone when none of its
   arguments reads a row: it keeps the built-in, which EF computes in .NET with the built-in's result.
2. An in-memory source the app hands the shaper (`Provider is EnumerableQuery`), directly or as a named source, is
   read under the app's rules without any preset, as 099.2 already does for row sets and blends: no preset's
   versions, hidden members or functions, unsortable types or unsupported conditions. The caller's rules still apply
   to a client's selectors; maps and default orders on it are built with no preset (134's "none").
3. The kit checks per provider that `Round(2.5)`, a rounded `let` value and the filter `Round(2.5) == 3` give the
   built-in's result.
**Considered:** for (a), an away-from-zero form the databases translate (`Sign(x) * Floor(Abs(x) * 10^d + 0.5) /
10^d`), right in .NET too but a different SQL shape and `double` precision issues; for (b), documenting that a
database preset isn't for in-memory lists (it would stay wrong quietly).
**Consequence:** built 2026-12-11: each preset's rewrite checks `RowRead.In(call)` (a parameter anywhere in it);
`DefaultQueryShaper.InMemoryShaper(source)` gives a shaper on `_options.InMemory(_appPolicy)` for an `EnumerableQuery`
source, at each public entry point and for named sources (maps and default orders on it get no preset). Kit
`ColumnFreeRoundProviderTests`: all 18 fail on the three providers without the fix, SQLite included (its `double`
math dropped the argument too). Core tests that showed a preset on an in-memory list now use a database-like source
(`DatabaseLike.AsDatabase()`). An app that relied on a preset's hides or unsupported conditions over an in-memory list
loses them there; its own `SelectorPolicy` still applies.

### 136: `PaginatedList<T>` is renamed `Page<T>` (2026-12-11)
A query-shaper decision: see [its record](https://github.com/steverzag/query-shaper/blob/main/docs/decisions.md).

### 137: With stores and no app-wide preset, every source needs a store with a preset (2026-12-11)
A query-shaper decision: see [its record](https://github.com/steverzag/query-shaper/blob/main/docs/decisions.md).

### 138: `Round` is C#'s `Math.Round`; the database's `ROUND` is the database's (2026-12-11)
**Status:** accepted (owner, 2026-12-11). C# semantics review, point P1 with R1–R3. Reverses 101. Amends 135.
**Context:** 101 made `Round` round half away from zero in memory, so memory matched the databases' `ROUND`. That put
a database's behavior into PropertySelectors, a C# library with no providers, and made each preset strip
`MidpointRounding.AwayFromZero` again so EF could translate it, which broke where EF computes in .NET (R21).
**Frame (owner):** PropertySelectors' built-ins mean what C# means, except documented safety rules; a provider's
preset adapts them to its database, and the kit records where a database can't match
([csharp-semantics-review.md](csharp-semantics-review.md)).
**Decision:**
1. `Round` builds `Math.Round(x)` / `Math.Round(x, digits)`: half to even, as C#.
2. The presets don't emulate C# in SQL: `Round` on a column is the database's `ROUND`, half away from zero on SQLite,
   SQL Server and PostgreSQL, as with plain EF. Documented in the function notes; the kit asserts it at midpoints.
3. SQL Server's rewrite (`PlainRound`) is removed. PostgreSQL keeps rounding a `double` in `numeric` (it has no
   `round(double, int)`); SQLite keeps its decimal math in `double`.
4. A `Round` that reads no row is computed in .NET (135), so it gives C#'s result: `Round(2.5)` is 2 there.
5. An app that wants half away from zero in memory registers its own `Round`.
**Considered:** each preset rewriting `Round` to a half-to-even SQL expression (memory and SQL equal, at the cost of
bigger SQL and a C# emulation in every provider).
**Consequence:** built 2026-12-11. PropertySelectors 3114, QueryShaper 1996, provider tests 1592 pass. The kit's
midpoint test expects the databases' rule; `ColumnFreeRoundProviderTests` expects C#'s.

### 139: `CountDistinct` stays the grammar's own: distinct non-null values (2026-12-11)
**Status:** accepted (owner, 2026-12-11). C# semantics review, point P2.
**Context:** `CountDistinct` builds `Where(x != null).Distinct().Count()`. Under 138's frame it looked database-shaped,
since C#'s `Distinct().Count()` counts null as a value. A probe on SQLite, SQL Server and PostgreSQL (values [date,
date, null]) showed plain EF translating `Distinct().Count()` as `COUNT(*)` over `SELECT DISTINCT` (3, as C#) for a
whole table or per row over a navigation, but as `COUNT(DISTINCT x)` (2) over a group's rows, the shape of a grouped
report.
**Decision:** C# has no `CountDistinct`, so it's the grammar's own function and keeps its definition: distinct
non-null values, the same in memory and every shape on every database. The function notes say how it differs from
`Distinct().Count()`.
**Considered:** following `Distinct().Count()` (memory 3, SQL 3 or 2 by shape), with presets rewriting the grouped
shape to add the null (a C# emulation in SQL, declined for `Round` in 138).

### 140: `ToInt()` and `ToLong()` are C#'s cast; PostgreSQL's preset truncates first (2026-12-11)
**Status:** accepted (owner, 2026-12-11). C# semantics review, point P5.
**Context:** the casts built `(int)Math.Truncate(x)` for a `double` or `decimal`. C#'s cast already truncates; the
`Truncate` was there for PostgreSQL alone, whose cast rounds (`2.7::int` is 3). SQL Server and SQLite truncate.
**Decision:** PropertySelectors builds the plain checked cast. `PostgreSqlPresets` rewrites `ToInt` and `ToLong` on a
`double`, `float` or `decimal` to truncate first. No result changes in memory, on SQL Server or SQLite, or on
PostgreSQL through its preset; without the preset, PostgreSQL rounds. The kit compares casts through the preset.

### 141: A cast out of range stays an error: a correctness rule (2026-12-11)
**Status:** accepted (owner, 2026-12-11). C# semantics review, point P4.
**Context:** `ToInt()` and `ToLong()` build a checked cast, so a value out of range is an `OverflowException` in memory.
C#'s default explicit cast is unchecked: an integer wraps to a wrong number, a `double` saturates or is unspecified.
SQL Server and PostgreSQL fail with an overflow; SQLite returns the wide value, which EF fails to read.
**Decision:** the cast stays checked, C#'s `checked` form, documented as a grammar correctness rule: a cast never gives
a wrong value; out of range is an error, in memory and on every database. The review lists it apart from the safety
rules, which avoid failing on a row.

### 142: Division by zero gives null for `double` too (2026-12-11)
**Status:** accepted (owner, 2026-12-11). C# semantics review, point P6. Confirms 120.
**Context:** 120 makes a division by zero `null`. For `int` and `decimal` C# throws, so it's a safety rule. For `double`
C# gives `Infinity` or `NaN` without throwing, while SQL Server and PostgreSQL fail the query and SQLite gives `NULL`.
**Decision:** `double` keeps `null`, as a safety rule (one row doesn't fail the query): following C# would leave
memory alone with `Infinity`, need each preset to emulate it in SQL, and give a value System.Text.Json refuses by
default. The grammar reference says it covers `double` on purpose.

### 143: The casts not offered stay out of 1.0, explained in C# terms (2026-12-11)
**Status:** accepted (owner, 2026-12-11). C# semantics review, point P3. Closes the review.
**Context:** text → number, `double` → `decimal`, `double` → text, some date casts, `Guid`, `char` and enums were left
out because the databases disagree: a database reason inside PropertySelectors.
**Decision:** they stay out of 1.0: a function can be added later without a breaking change, one shipped can't be taken
back, and no app has asked. The function notes give the C# reason first (text → number throws on a bad row and reads
the culture; `double` → text depends on the format; a `DateTimeOffset`'s date depends on local or UTC) and keep the
database findings as why a preset would refuse each one if it's added.
**Consequence of the review (138–143):** PropertySelectors' built-ins mean what C# means, with documented exceptions:
safety rules (null propagation, empty aggregates, missing elements, division by zero for every type), a correctness
rule (checked casts) and the grammar's own functions (`CountDistinct`, `Greatest`/`Least`, `DiffMonths`/`DiffYears`).
Each preset adapts to its database; where a database's function means something else (`ROUND`), the function notes
say so and the kit asserts it.

### 144: Stores are required and bound to their context; sources and relations live in them (2026-12-12)
A query-shaper decision: see [its record](https://github.com/steverzag/query-shaper/blob/main/docs/decisions.md).

### 145: The shaper's checks run when the host starts (2026-12-15)
A query-shaper decision: see [its record](https://github.com/steverzag/query-shaper/blob/main/docs/decisions.md).

### 146: `Round`'s digits are C#'s range, everywhere (2026-12-15)
**Status:** accepted (owner, 2026-12-15); built 2026-12-15. Settles N25; follows 138.
**Context:** .NET takes 0 to 28 digits for a `decimal` and 0 to 15 for a `double`, and throws
`ArgumentOutOfRangeException` past them: a 500 from a row set, a blend or a literal. The databases accept other ranges, so
`Subtotal|Round(-1)` worked in SQL and nowhere else.
**Decision:**
1. Digits written as a number must be in C#'s range for the value's type, whatever runs the selector. Out of range is a
   `SelectorParseException` (a 400 in QueryShaper) that names the range and the type.
2. `Round(-1)` is rejected on a database too (owner). `(Price / 10)|Round() * 10` rounds to tens.
3. The generic form checks when it parses. The non-generic form, which doesn't know the value's type then, checks when
   the expression is built, with the same message, like its type errors.
4. The digits stay any selector that gives an integer, a member or a computed value (owner): `Round(Price, Digits)`.
   Their value is known only when they run. Out of range in .NET, they're a data error (119), `DataError.DigitsOutOfRange`
   (name confirmed by the owner): the EF readers give a 400 that lists the request's `Round()` calls, a `let` value one at
   its path, and row sets and blends one at the column. A database applies its own rule.

**Considered:** only written digits (simpler, but rejects a column of digits, valid today); `DataError.Overflow` for 4 (its
message blames casts, the shop's complaint).

### 147: A hidden member is named as hidden to the app, never to a client (2026-12-15)
A query-shaper decision: see [its record](https://github.com/steverzag/query-shaper/blob/main/docs/decisions.md).

### 148: An app's own functions: one C# lambda per type, and a preset's override where a database differs (2026-12-16)
**Status:** accepted in discussion (owner, 2026-12-16); built 2026-12-16. `OverrideFunction` confirmed by the owner.
Parts: the function and the policy that carries it, in PropertySelectors (`SelectorPolicy.WithFunctions`); `AddFunction` in QueryShaper;
`OverrideFunction` on the policy and the preset (was `WithVersion`, which said too little: owner).
Settles Lens's rounding ask. Amends 097 (a rewrite is no longer only for a built-in) and corrects 138.5.
**Context:** an app's function is a signature table in the static `SelectorRegistry`. It has one body for every database,
since presets rewrite built-ins only. 138.5 tells an app that wants half away from zero to register its own `Round`, but
a probe on 2026-12-16 (plain EF; SQLite, SQL Server, PostgreSQL) showed `Math.Round(x, d, AwayFromZero)` failing to
translate in a filter or a group key on all three; as an output column, EF computes it in .NET. Neither demo has a
function that runs in SQL, so no app has tried this path.
**Principle (owner):** a function is declared once and works everywhere in QueryShaper. A preset overrides it only where
its database needs something else, and no app has to write one.

```csharp
public static readonly SelectorFunction RoundAway = SelectorFunction
    .Define("RoundAway", (decimal value, int digits) => Math.Round(value, digits, MidpointRounding.AwayFromZero))
    .Overload((double value, int digits) => Math.Round(value, digits, MidpointRounding.AwayFromZero));

b.AddFunction(RoundAway);
b.Store((AppDb db) => db,
    SqlServerPresets.Default.OverrideFunction(RoundAway, (decimal value, int digits) => Math.Round(value, digits)),
    s => …);
```

**Decision:**
1. **Definition.** A function is a name and one lambda per overload, typed by its parameters; the lambdas are its meaning.
   The type lives in PropertySelectors.
2. **Which overload.** An exact match of the argument types; otherwise the one C#'s implicit conversions reach (`int` to
   `decimal` or `double`, never `double` to `decimal`); `double` when both fit, as for the built-in math. A number written in the selector also fits a `decimal`, as it adapts beside one
   in arithmetic (owner): `Price|Percent(12.5)`. A `double` property doesn't. When none fits,
   a built-in of that name takes the call (125), or it's a parse error that names the accepted types.
3. **Nulls.** Parameters are written as plain types, and a null argument gives null. An overload that handles null itself
   declares a nullable parameter. Only value types can (`decimal?`): a lambda keeps no nullable annotation, so it can't
   tell `string?` from `string`. The first parameter is nullable in every overload or in none.
4. **Registration.** `AddFunction` in QueryShaper's configuration, beside `AddInMemoryFunction`. The function belongs to
   the shaper, not to the static registry, and is available in every store, source and request position, in the app's own
   selectors (maps, default orders, search), and in describe and completion. `SelectorRegistry` stays for apps that use
   PropertySelectors alone. Functions are added before the maps, default orders and searches that call them, which are
   checked when they're registered; `ForMember` takes the selector's text, so it can be parsed with the functions. Maps
   and default orders can call a function `o.SelectorPolicy` hides from clients; a search skips a lookup that does (060).
5. **A preset's override.** `OverrideFunction` replaces one overload, matched by the lambda's parameter types. With no override,
   the overload's own lambda is used. Stores on the same engine may differ, as each carries its preset.
6. **Where an override applies.** Only to a call that reads a row of that store's source. In memory (lists, row sets,
   blends), and in a call that reads no row, which EF computes in .NET (135), it's the function's own lambda.
7. **Setup mistakes.** An override that matches no overload, or returns another type, throws when the preset is built. A
   different function of a name already added, or an in-memory function's name, throws in `AddFunction`; the same one again
   does nothing. An override of a function that wasn't added fails with the startup checks (145).
8. **Exposure.** An added function is open to clients, as built-ins are, unless `o.SelectorPolicy` or a store's preset
   hides it. A preset hides one its database can't run.
9. **Tables stay** for what a lambda can't say: functions over collections, over any type, or with any number of arguments.
10. **Rounding.** `Round` stays C#'s (138). An app that wants half away from zero defines its own `Round`, with an override
    per database. The advice in the function notes, the upgrade guide and the changelog is corrected.

**Limits:**
- A lambda, or an override, can use only what EF translates, `EF.Functions` included. A SQL function EF doesn't know must
  still be mapped in EF.
- A `Round` defined only for `decimal` also takes an `int` (point 2), and its result is then a `decimal`.
- Nothing checks that a database can run a function: one that needs an override and has none fails when a filter uses it.
  Left out of 1.0 (owner): a function doesn't always run on a database.

**Rounding digits (owner, 2026-12-16):** in a row set or a blend, digits out of range in an app's own rounding are a 400 at the
column, as for the built-in (146): the check knows `Math.Round` and `decimal.Round`, with a rounding mode too. Nothing else is
checked: on a database its own rule applies, written digits included. Declaring a parameter's range was considered, and can
be added later.

**Considered:**
- `WithVersion` as the name: it doesn't say what it does (owner).
- Opening `RewriteBuiltIn` to the app's functions: the rewrite must take the built expression apart.
- The function listing its body per database: it must know the databases, and two stores on one engine can't differ.
- EF's `HasDbFunction` as the way to vary by database: ties the function to each `DbContext` (owner).
- A typed object per overload: the compiler would check an override's types, but one function becomes several variables.
- A generic-math lambda: EF can't translate it.
- For rounding alone: presets that strip `AwayFromZero` from a rewritten built-in, or a switch; this covers it and more.

### 149: A query that ran with no preset says so when it fails (2026-12-16)
A query-shaper decision: see [its record](https://github.com/steverzag/query-shaper/blob/main/docs/decisions.md).

### 150: One rule picks the preset, for the client's selectors and the app's (2026-12-17)
A query-shaper decision: see [its record](https://github.com/steverzag/query-shaper/blob/main/docs/decisions.md).

### 151: In memory, a value one row can't give is what the databases agree on, or a 400 (2026-12-17)
A query-shaper decision: see [its record](https://github.com/steverzag/query-shaper/blob/main/docs/decisions.md).

### 152: A date filter value is sent as the kind its field takes (2026-12-17)
A query-shaper decision: see [its record](https://github.com/steverzag/query-shaper/blob/main/docs/decisions.md).

### 153: `Max` and `Min` of a `bool` run on every database (2026-12-17)
A query-shaper decision: see [its record](https://github.com/steverzag/query-shaper/blob/main/docs/decisions.md).

### 154: A whole number that overflows in memory is a 400 (2026-12-17)
A query-shaper decision: see [its record](https://github.com/steverzag/query-shaper/blob/main/docs/decisions.md).

### 155: A filter reads `.DateTime` of a `DateTimeOffset` as `UtcDateTime` on PostgreSQL (2026-12-17)
A query-shaper decision: see [its record](https://github.com/steverzag/query-shaper/blob/main/docs/decisions.md).

### 156: A column or key of a `DateTimeOffset`'s date is a UTC `DateTime` on PostgreSQL (2026-12-17)
A query-shaper decision: see [its record](https://github.com/steverzag/query-shaper/blob/main/docs/decisions.md).

### 157: A real number computed in C# that is `NaN` or infinite is a 400 (2026-12-18)
A query-shaper decision: see [its record](https://github.com/steverzag/query-shaper/blob/main/docs/decisions.md).

### 158: PostgreSQL rounds a `double` in `numeric` through its text, keeping every digit (2026-12-18)
**Status:** accepted (owner, 2026-12-18); built 2026-12-18. Amends 138.3.
**Context:** PostgreSQL has `round(numeric, int)` and no `round(double precision, int)`, so its preset rounds a `double` or `float` that reads a
row in `numeric` (138.3). A probe on PostgreSQL 17 found two differences from C#: the cast `float8::numeric` keeps 15 significant digits, so
`123456789.12345678` rounded to 7 places gave `123456789.123457`; and a `double` stored just below a half (`2.675` is 2.67499999…) becomes the
decimal it's displayed as, so it rounds up (2.68, where C# gives 2.67). Also `1.005` → 1.01 and `0.285` → 0.29.
**Decision:**
1. The preset converts through text: `round(x::text::numeric, d)`. Since PostgreSQL 12 a `double`'s text is the shortest form that reads back
   as the same `double`, so no digit is lost.
2. A value that displays as a half rounds as displayed, half away from zero (`2.675` → 2.68). Kept (owner): it's the database's `ROUND` (138.2),
   and it rounds the number as written. Documented in the function notes.
3. A session that sets `extra_float_digits` to 0 or below makes the text 15 digits again, and the loss with it. Documented.
**Consequence:** `PostgreSqlRoundTests` (provider tests) pins the digits and `Round` over an aggregate. PostgreSQL provider tests 664 pass.

### 159: PropertySelectors targets `net10.0` from 1.0 (2026-12-18)
**Status:** accepted (owner, 2026-12-18); built 2026-12-18. Amends 094.2.
**Context:** 094 moved QueryShaper and the EF family to `net10.0` and kept PropertySelectors on `net9.0`, which needed no release for it.
.NET 9 went out of support on 2026-11-10. A survey of similar libraries before 1.0 found nothing else that should change for 1.0; a 1.0
on an unsupported framework would be the first thing a reader notices.
**Decision:** PropertySelectors targets `net10.0` only, as the rest. `0.14.1-preview` is the last release for `net9.0`. No `net8.0` or
`netstandard` targets for reach: both are out of support or would limit the code to older APIs.
**Consequence:** package validation's PKV006 suppressed against `0.14.1-preview` (`CompatibilitySuppressions.xml`), as in 094.
PropertySelectors 3179 and QueryShaper 2184 tests pass; every project builds.

### 160: `SelectorExpressions.CreateLambda` builds the whole lambda (2026-12-19)
**Status:** accepted (owner, 2026-12-19); built 2026-12-19.
**Context:** `CreateMemberAccess` gives only a body. Every caller made a parameter, built the body and wrapped it with
`Expression.Lambda<Func<T, TResult>>`, guessing a result type the selector already knows (`Type`). A wrong guess was a
bare `ArgumentException` from `System.Linq.Expressions` that didn't name the selector. QueryShaper doesn't build lambdas
this way; this is for any caller of PropertySelectors.
**Decision:**
1. Two overloads on `SelectorExpressions`, the expression helper 049.3 made public, rather than members of
   `PropertySelector<T>`:
   - `CreateLambda<T, TResult>(PropertySelector<T>, string parameterName = "x")` gives `Expression<Func<T, TResult>>`;
   - `CreateLambda<T>(PropertySelector<T>, string parameterName = "x")` gives a `LambdaExpression` typed by the selector,
     for a result type known only at run time.
2. `TResult` must be the selector's type, with two exceptions that don't change the query: a value type's nullable form
   (a `Convert` is added, `decimal` → `decimal?`, common since 102 and 120), and a base type or interface of a reference
   type (no node is added). Anything else, including a value type boxed to `object`, is an `ArgumentException` on
   `selector` that names the selector and both types.
3. A `null` selector is an `ArgumentNullException`. `CreateMemberAccess` still treats it as empty.
**Considered:**
- Members of `PropertySelector<T>` (`ToLambda<TResult>()`): one more member on a public record that package validation
  freezes, while the expression helpers already have a home.
- Boxing to `object` for a dynamic `OrderBy`: the untyped overload covers a type not known when you compile, and a
  boxing `Convert` is one more node a provider must strip.
- Widening numeric conversions (`int` → `long`): they change the value's type in SQL; a selector can cast instead.
- A non-generic `CreateLambda(Type, PropertySelector)`: nothing needs it yet, and it's additive when something does.
- A compiled-delegate helper: `Compile()` on the result is one call.
**Consequence:** additive, so a minor release. The package README and getting-started use it. 11 new tests in
`SelectorExpressionsTests`; PropertySelectors 3203 tests pass.

### PS-160: Filters on collections, `Where`, `Any`, `All` and `Count(cond)`, and `$` for the element (2026-12-19)
**Status:** accepted (owner, 2026-12-19); built 2026-12-19, unreleased. Amends 063.4; gives `$` (030.3) its meaning.
**Context:** the grammar can aggregate and order a collection but can't filter or test it, so "orders with a returned
line", "count of late shipments" or "sum of the returned quantities" need a database column or a hand-written
expression. 079 listed `Where(cond)`, `Any(cond)`, `All(cond)` and `Count(cond)` as follow-ups of conditions; `Sum(If(…))`
(080) covers only part of it. Item 1 of the post-1.0 wish list.
**Decision:**
1. **Four functions,** piped on a collection, each taking a `bool` condition read on the element:
   - `Lines|Where(cond)` keeps the elements that match: same element type, so it chains like the orderings
     (`Lines|Where(Returned)|Sum(Quantity)`, `Reviews|Where(Stars > 3)|OrderByDescending(CreatedAt)|First()`).
   - `Tags|Any(cond)` and `Lines|All(cond)` give `bool`. EF translates them to `EXISTS` / `NOT EXISTS`.
   - `Orders|Any()`, with no condition, is "not empty". `All()` with no condition is left out for now: it only means
     something on a collection of `bool`s, and `All($)` covers that.
2. **`Count(cond)` and `LongCount(cond)` are overloads** of the existing functions, as in C#. Amends 063.4, which said
   a "count where" would be a different function: one name for one idea is what 063 itself chose for `Sum(arg)`.
   `CountDistinct` gets no overload.
3. **The existing scope rule holds** (031, 063): a function that builds a lambda over the elements reads its arguments
   on the element, and every other function reads them on the scope root. The four new functions build such a lambda,
   so they are element-scoped, like the orderings and `Sum`/`Average`/`Min`/`Max` with an argument. Inside an element
   argument the element is the scope root, so functions nested in it resolve against the element too. The outer row
   can't be reached from inside; that waits for chain aliases (031.3).
4. **`$` is the element.** In the argument of an element-scoped function, `$` is the element itself and `$.Name` one of
   its members: `Tags|Any($ == "x")` on a `List<string>`, `Lines|Where($.Quantity > 5)`. A bare name keeps working
   (`Where(Quantity > 5)` is the same selector); `$` is needed for a collection of values, which has no member to name,
   and is optional elsewhere. It works in every element-scoped function, the existing eight included
   (`Lines|Sum($.Quantity * $.UnitPrice)`, `Tags|OrderBy($)`).
   - In nested functions `$` is the innermost element: in `Orders|Any($.Lines|Any($.Quantity > 5))` the second `$` is
     a line.
   - `$` outside an element-scoped argument is a parse error that says where it works. Anything else that starts with
     `$` (`$FOO`, `$5`, `$FN_…`) keeps 030.3's "reserved" error and 077's migration hint; `$` inside quotes stays text.
   - `$` can start a chain (`$|Round(2)`, `$.Name|Length()`) but can't follow `|`, like a literal (033).
   - Policies apply to `$.Member` exactly as to a bare member.
   - `ToString()` keeps the `$` as written.
5. **Null follows 076, unchanged.** 076 treats a collection as never null, also after an optional navigation, so
   `Customer.Orders|Any()` is `bool` and `Customer.Orders|Count(cond)` is `int`, as `Count()` already is (EF reads a
   missing navigation's collection as empty). A null *element* value inside the condition follows 079 (`Checked == true`).
6. **The condition must be `bool`.** A `bool?` (an optional navigation's flag) is rejected with 079.5's hint. A literal
   compared inside the condition is a query parameter (079.7), since it's an operand, not a function argument.
7. **Category:** a new `FunctionCategory.Filtering` for `Where`, `Any` and `All`; `Count(cond)` and `LongCount(cond)`
   stay under `Aggregation`.
8. **Completion** (069) offers `$` at the start of an operand inside an element-scoped argument, the element's members
   after `$.` (the innermost element's, filtered by the policy), what follows a value of the element's type after `$`,
   and never `$` elsewhere.
9. **Versioning:** additive under 032.3: new function names, an overload for text that was rejected, and meaning for
   the reserved `$`. Released as PropertySelectors `1.1.0`; package validation against `1.0.0` must pass.
**Considered:**
- **Root-scoped arguments for the new functions, `$` for the element:** argued for to keep "arguments read the root"
  everywhere, but eight functions already read the element (063, the orderings), so it would make a third kind: a
  function that runs per element but reads the row. `Lines|Sum(Quantity)` and `Lines|Count(Quantity > 0)` would read
  `Quantity` on different types, and a name on both the row and the element (`Status`) would be read from the row,
  the same for every line, without an error.
- **Moving the existing eight to root scope in 2.0, so `$` is always required inside:** one rule, but it breaks every
  stored `Sum(arg)` and ordering key for no gain in what can be written.
- **`$root` for the outer row:** spends the reserved `$` on something narrower than aliases.
- **`Count(cond)` as a new name (063.4):** two names for one idea, as 063 said of `SUMOF`.
**Consequence:** the docs state the scope rule once, in general ("a function that builds a lambda over the elements"),
rather than listing the kinds, and the function reference marks element-scoped functions. QueryShaper gets "has a
line that …" filters and per-row filtered aggregates as ordinary `bool` and number fields, with no change of its own.

### 161: JSON and binding support covers the non-generic `PropertySelector` only (2026-12-19)
**Status:** accepted (owner, 2026-12-19); built 2026-12-19. Wish list item 13.
**Context:** System.Text.Json, ASP.NET binding and configuration binding ignore implicit operators, so a DTO field or
an options property can't be a selector today: callers take a `string` and parse it themselves, catching
`SelectorParseException` to turn it into a 400. Item 13 adds the converters. The generic form looked like the better
fit (`PropertySelector<Order>` in a DTO, unknown properties rejected while binding, names resolved), but binding runs
before the caller's code and can't know which `SelectorPolicy` applies. Parsing without one accepts members the policy
hides.
**Decision:**
1. Converters and binding support are added for the non-generic `PropertySelector` only. It checks syntax and
   functions when bound; members are checked once a policy parses it against a type.
2. `PropertySelector<T>` gets no binding support. A caller binds the non-generic form and converts it where the type
   and policy are known: `policy.Parse<T>(selector.ToString())`, or `ToGeneric<T>()` when no policy applies.
3. This matches 108.3: fields that carry a selector stay non-generic and are converted before anything is built.
**Considered:**
- A generic converter factory given a policy when registered in `JsonSerializerOptions`: one policy for every endpoint
  that shares the options.
- An attribute naming the policy per property (`JsonConverterAttribute` subclass): ties DTOs to the security setup and
  needs the policy as a static field.
- A policy found through the request (`IHttpContextAccessor`): hidden ambient state, against the direction of wish
  list item 22.
- Each of these needs a rule for a DTO with no policy configured. Together they were judged too much machinery for
  what `ToGeneric<T>` already does in one line.
**Consequence:** the non-generic path parses twice (binding, then the generic parse of `ToString()`), which costs
little next to a query; no benchmark measures it yet. Generic binding stays additive if a need appears.
QueryShaper's DTOs carry selectors as `string` (its `SelectorTextJsonConverter` only checks for a string), so nothing
there changes; whether it moves to this converter is its own decision.
**Settled in the build (2026-12-19):**
4. Three ways in, one parse: a public `PropertySelectorJsonConverter` named on the type with `[JsonConverter]` (public,
   so System.Text.Json source generation and an app's own options can use it), an internal `TypeConverter` for
   configuration and MVC binding, and an explicit `IParsable<PropertySelector>` for minimal API route and query values
   (owner, 2026-12-19). Explicit, so `PropertySelector<T>` shows no `Parse` that returns the non-generic form.
5. An invalid selector is a `JsonException` with the selector's message and the `SelectorParseException` inside; the
   type converter and `IParsable.Parse` throw the `SelectorParseException` itself; `TryParse` gives `false`. A JSON
   value that isn't a string is "A selector must be a string, not …", QueryShaper's wording.
6. The generic form: System.Text.Json doesn't apply a base type's `[JsonConverter]`, so `PropertySelector<T>` gets its
   own "could not be converted" `JsonException`. `TypeDescriptor` does inherit `[TypeConverter]`, so the converter
   refuses `PropertySelector<T>` with a message that says what to bind instead, rather than return the wrong type.
7. The empty selector (`""`, the root itself) is `null` in the non-generic form, so JSON and the type converter give
   `null`, as the implicit operator does. `IParsable` promises a value: `TryParse("")` is `false`, `Parse("")` a
   `SelectorParseException`. Minimal APIs treat an empty query value as missing before either is called.
8. No trimming attributes on the converters or `IParsable`: the framework calls them by reflection, so they would warn
   no one, and the analyzer is off in the libraries (128.5). As in 128.6, the warning comes when the selector is built.
**Built:** `Serialization/` (the converters and the shared parse), `PropertySelectorBindingTests` (28 cases), guide
`docs/property-selectors/guides/json-and-binding.md`. The ASP.NET behaviour (400s for a bad body or query value,
configuration binding) was checked in a scratch app, not in the test project, which doesn't reference ASP.NET.
PropertySelectors 3231 tests pass; package validation passes against 1.0.0.

### 162: A compile-time analyzer for selector text, checking only what is wrong whatever the policy (2026-12-19)
**Status:** accepted (owner, 2026-12-19); built 2026-12-19. Wish list item 14.
**Context:** the headline idiom, a string converted to `PropertySelector<T>`, compiles whatever the text says, and a
typo throws only when the line runs. A Roslyn analyzer can report it at build time, but it runs inside the compiler:
it targets `netstandard2.0`, can't reference the library (`net10.0`, 159), and sees types as Roslyn symbols, not
`System.Type`. The parser resolves members and overloads through reflection while it parses (`GetPropertyType`,
`SelectorRegistry.TryResolveGeneric`, the signature checks), about 400 calls over 79 files, so it can't be reused for a
full check. Functions registered at run time (`SelectorRegistry.Register`) and policies (`WithMembers`,
`WithFunctions`) add names the analyzer can't see.
**Decision:**
1. A separate `Steverzag.PropertySelectors.Analyzers` project (`netstandard2.0`, Microsoft.CodeAnalysis 4.8) ships
   inside the library's package under `analyzers/dotnet/cs`. It has no package of its own and adds no dependency.
2. It reports only what the library rejects whatever the policy and the registered functions: an error from the
   analyzer is always an exception at run time. Three rules:
   - PSEL001 (error): syntax. Unbalanced parentheses and unclosed strings over the whole text; an empty part and a
     group after a pipe, by the library's own split of a pipe chain (ported from `AnalyzePropertySelector`, so text is
     classified as arithmetic exactly when the library does).
   - PSEL002 (error): a property `T` doesn't have, in the member paths before the first function, literal or
     operator, looked up as `GetPropertyType` does (public instance properties without parameters, exact name, base
     types or inherited interfaces, the element of a collection, through `Nullable<T>`). The messages and hints are
     the library's.
   - PSEL003 (warning) and PSEL004 (suggestion): a call to a function that isn't built in or declared (5), anywhere in
     the text. Never an error, because a registered function is valid; split by how likely a typo is (8).
3. Checked: string constants converted to `PropertySelector<T>` (all rules) or `PropertySelector` (all but PSEL002), and the `selector` argument of `SelectorPolicy.Parse<T>` (PSEL001 only, since a policy may add members and
   functions). An open type parameter, a collection implementing `IEnumerable<T>` more than once, and everything after
   the first function aren't followed.
4. Function arguments, types, properties inside arguments or arithmetic, policy rules and limits aren't checked. A full
   check would need the parser's type layer to work over both `Type` and `ITypeSymbol`: a 2.0-sized change, close to
   wish list item 22.
**Considered:**
- Grammar only, without properties: misses the most common typo, a misspelt property, for little less code.
- Unknown functions as errors: would fail the build of every project that registers its own functions.
- Sharing the library's source files with the analyzer: they use `net10.0` APIs (`SearchValues`, ranges, generated
  regexes) and ambient state; the ported text pass is about 150 lines.
**Consequence:** the analyzer copies the built-in function names and the first text pass. `BuiltInFunctionsTests`
fails when the names drift from `FunctionCatalog`; `AgreementTests` parses a corpus and 1,500 random texts with both
and fails if the analyzer reports anything for text the library accepts, or an error for text it doesn't reject with a
`SelectorParseException`. A grammar change to the first pass needs the same change in `SelectorText.cs`.
**Settled in the build (2026-12-19):**
5. PSEL003 knows custom functions from two sources (owner, 2026-12-19): `[SelectorToken("Name")]` on classes in the
   compilation and in referenced assemblies that reference the library (what `RegisterAssembly` registers), read once
   per compilation and only when a selector calls a function; and the `.editorconfig` key
   `propertyselectors.functions`, names separated by commas, semicolons or spaces, read per file. Both count for "did
   you mean". The message became "isn't a known function".
6. Constant names passed to `SelectorRegistry.Register` aren't read: registration usually sits in another project
   (app startup) than the selectors, so it would cover little; the `.editorconfig` list covers those.
7. In a project with `TreatWarningsAsErrors`, a warning for an unlisted custom function fails the build. Item 8 keeps
   that to names close to a known one; the guide gives the ways out (list it, `WarningsNotAsErrors`, severities).
8. An unknown function is a warning only when it's likely a typo (owner, 2026-12-19): PSEL003 when a known function
   differs from it by case or within two edits, with "did you mean"; PSEL004, a suggestion (`Info`), when none is that
   close, since it's most likely registered at run time. A suggestion shows only in the editor, so an unseen custom
   function doesn't fail a build by default, while `Summ` still does under `TreatWarningsAsErrors`. Two IDs, not one
   with a varying severity, so each is set on its own in `.editorconfig`. A custom function named close to a built-in
   (`Rounds`) still warns until it's declared or listed.
   Considered: one rule as a suggestion: no build ever breaks, but a typo is a faint mark in the editor and nothing in
   CI, which is most of what the rule is for.
**Built:** `src/Steverzag.PropertySelectors.Analyzers`, `tests/Steverzag.PropertySelectors.Analyzers.Tests` (78 tests),
guide `docs/property-selectors/guides/analyzer.md`. Checked against the existing test project: the 15 errors on its
literals are all inside tests that expect a `SelectorParseException`. Of 21 unknown-function warnings at first, 10
went once `[SelectorToken]` counted (5), and 10 became PSEL004 suggestions with 8: 9 functions those tests register
through `Register` or `SelectorFunction.Define`, and `Length()`, which a test expects to fail. One PSEL003 warning is
left, `Nope()` ("did you mean 'Now'"), also in a test that expects it to fail. A scratch app built against the packed
package with `TreatWarningsAsErrors` fails on `Summ` and not on an unlisted `Discount`; with PSEL004 raised to a warning
it fails on both. PropertySelectors 3342 tests pass; package validation passes against 1.0.0.

### 163: `Take(n)`, `Skip(n)` and `Distinct()` on collections (2026-12-22)
**Status:** built 2026-12-22, for the owner's review. Wish list item 2.
**Context:** a collection could be ordered and filtered (PS-160) but not cut, so "the average of the last three reviews"
couldn't be written. `ElementAt` already builds `Skip`, and `CountDistinct` builds `Distinct`.
**Decision:**
1. Three piped functions that build LINQ's `Take`, `Skip` and `Distinct`. Each keeps the element type and gives an
   `IEnumerable<T>`, as `Where` does, so anything that takes a collection can follow, and `ThenBy` can't.
2. The count is any `int`, as in C# (owner, 2026-12-22, under 164): a number, a member of the row (`Take(Size)`), a computed
   value or a name. It's read on the row, like any argument that isn't read per element. An `int?` is rejected with a
   hint to use `Coalesce`. A written number is built as a constant.
3. A negative number written in the selector is a parse error in both forms (owner): it's almost certainly a mistake.
   0 is allowed. A value that is negative when it runs is left to what runs it.
4. `Distinct()` is C#'s: `null` is a value. `CountDistinct()` keeps its own meaning (020, 139). `DistinctBy(key)` is 164.
5. `Take` and `Skip` don't require an ordering, as in LINQ. The docs say to order first.
6. Category: `FunctionCategory.Filtering`, unreleased until now, so its description widens to "keeping some elements".
**Considered:**
- **Only an integer literal as the count,** as `ElementAt`'s index: the first build, dropped with 164.
- **Requiring an ordered collection:** catches a real mistake, but refuses `OrderBy(…)|Where(…)|Take(n)`, whose type is no
  longer ordered, and in-memory lists, which have an order.
**Consequence:** additive under 032.3, for `1.1.0`. A client that varies a written `n` makes a query per
value, as with `ElementAt`. `ElementAt` still takes only a literal, and `ElementAt(-1)` still parses; both are open.
`Take(Size)` fails on SQLite when it runs (`LIMIT` can't read a column); EF Core 10 writes SQL for it on SQL Server and
PostgreSQL, not run yet. QueryShaper's SQLite preset has to refuse it.

### 164: What EF Core translates is considered, but doesn't block a feature; `DistinctBy(key)` (2026-12-22)
**Status:** rule set by the owner, 2026-12-22; `DistinctBy` built 2026-12-22, for the owner's review. Extends 138's frame
from what a built-in means to which ones exist.
**Context:** features were held back when EF Core couldn't translate them, and the docs promised a grammar "translatable to
SQL". PropertySelectors is a C# library that builds C# expressions and knows no provider. `DistinctBy` was the case at
hand: plain LINQ, and refused by EF Core 10 on SQLite, SQL Server and PostgreSQL.
**Decision:**
1. PropertySelectors supports C# expressions. That a provider can't translate one is worth knowing and documenting, and
   may shape a design, but isn't a reason by itself to leave it out or to change what it means.
2. Whoever connects it to a provider (QueryShaper's presets, an app) hides, reimplements or leaves out what that provider
   can't run. The tools exist: `SelectorPolicy.ExceptFunctions`, `RewriteBuiltIn` and `OverrideFunction`.
3. The function notes say when a built-in is known not to translate.
4. `DistinctBy(key)` builds LINQ's `DistinctBy`: the key is read on the element, the first element of each key is kept, in
   the order the collection has, and `null` is a key. An `IEnumerable<T>`, like `Distinct`.
**Considered:** building `GroupBy(key).Select(g => g.First())` instead: an emulation for one provider, and not a safe one. In
a scratch app on EF Core 10, that rewrite produced SQL for all three databases, but it dropped the `OrderBy` before it
without an error, and the SQL Server text for a `Sum` after it named a column outside the subquery that has it. Only
`Count()` came out right. A provider's rewrite has to move the ordering inside the group and be run, not just translated.
**Consequence:** a selector can parse and then fail in a query under a policy that neither hides nor rewrites the function.
QueryShaper has to do one of them for `DistinctBy` before it takes `1.1.0`; hiding it is the safe start.

### 165: `$root` is the object the whole selector starts from (2026-12-22)
**Status:** accepted (owner, 2026-12-22): `$root` alone, allowed at the top level. Built 2026-12-22. Wish list item 30.
Supersedes PS-160's rejection of `$root` and its note that the outer row waits for aliases.
**Context:** an argument read on each element can only reach the element (PS-160.3), so `o.Lines.Any(x => x.Quantity > o.Total)`
couldn't be written. The options are compared in [proposals/outer-row.md](proposals/outer-row.md).
**Decision:**
1. `$root` is the outermost object, at any depth, and `$root.Name` one of its members. `ArgumentScope.Root` is another thing:
   the nearest scope.
2. It's allowed wherever a chain can start, also where a bare name means the same, so text means the same wherever it's
   pasted. Like `$`, it can't follow `|`.
3. It changes where a value starts, not the scope: functions piped after it still read their arguments on the element.
4. Policies, null propagation and the depth limit apply as to a bare path. `ToString()` keeps it as written.
5. `SelectorContinuations.RootReferenceType` tells a UI where it can be written.
**Considered:** aliases (031.3), which can't name the row, since it isn't a step of the chain; `$parent`, for a level in between,
which can be added later; looking a missing name up on the row, which would change a saved selector's meaning the day the
element gets that member.
**Consequence:** additive under 032.3, for `1.1.0`: `$root` was reserved. A level in between still can't be reached. An error for
a name the row has and the element doesn't could suggest `$root`, without disclosing a hidden member (147); not built.

### 166: A string literal next to a `Guid` is read as a `Guid` (2026-12-22)
**Status:** accepted (owner, 2026-12-22): quoted text, in every format `Guid.Parse` takes. Built 2026-12-22. Wish list item 25.
Extends 079.3 and 080.6.
**Context:** a `Guid` could be compared with another `Guid` but not with a value a client writes: `Id == "3f25…"` was rejected as a
`Guid` with a string. The library had two ways to write a value that isn't a number, text or `bool`: an enum's name in quotes,
read by the type of the other side (079.3), and a constructor function for a date, `DateTime("…")` (017.5).
**Decision:**
1. A string literal compared with a `Guid` or `Guid?`, on either side, is read as a `Guid`, as an enum name is. It's built as a
   query parameter (079.7).
2. Any format `Guid.Parse` takes, in either case. Other text is an error: "'abc' is not a valid Guid."
3. Only a literal is read. `Id == Name`, with a string property, stays an error.
4. `<`, `>`, `<=` and `>=` stay rejected (079.3), with the same message whether the other side is a `Guid` or text.
5. `Switch` follows, since its matches use `==`'s rules (080.6).
**Considered:**
- **A function, `Guid("…")`:** also usable outside a comparison (`Coalesce(ParentId, Guid("…"))`), but a function's result is a
  constant, as the dates' is, so every id would compile a new query. It can be added later.
- **Only the dashed format:** stricter, but refuses ids that C# reads.
**Consequence:** additive under 032.3, for `1.1.0`: the text was rejected before. `SelectorLiteral.Format` still refuses a `Guid`: it
promises text that reads back as the same type, and quoted text alone reads back as a string.

### 167: `In(…)`, a value equal to one of a list (2026-12-22)
**Status:** accepted (owner, 2026-12-22): any value `==` accepts, no collections for now. Built 2026-12-22. Wish list item 3.
**Context:** "status is open or pending" took a chain of `||` that repeats the property.
**Decision:**
1. `Value|In(value1, value2, …)`, or `In(Value, …)`, is `==` against each value joined with `||`, by 079.3's rules, enum names
   and `Guid` text (166) included. At least one value.
2. The result is `bool`, also for a null subject: it handles null itself, as `==` does.
3. Literals are built as one array parameter and `Enumerable.Contains`, so the number of values doesn't change the expression.
   A literal is stored in the type `==` would compare it in; literals that need different types (`Quantity|In(1, 2.5)`) make a
   list each, so a large `long` isn't compared as a `double` because of its neighbour. Under `InlineValuesOf` (132) the list is
   written out as constants.
4. Any other value is built as its own `==`.
5. `null` can't be a value (079.4, as in `Switch`), a collection can't either, and there's no `NotIn`: `!X|In(…)` is it.
6. The owner's rule behind 1: a function's argument takes any selector, literal or computed. `ElementAt` and the date
   literals are the exceptions left, to be discussed.
**Considered:**
- **Only literals:** simpler, but a limit C# doesn't have.
- **A chain of `||` for literals too:** each count of values would compile a new query.
- **One array for all values:** `Contains` uses `Equals`, which differs from `==` on `NaN`, and every value would share one type.
**Consequence:** additive under 032.3, for `1.1.0`. Collections as literals and variables (`Status|In(:allowed)`) are wanted later:
wish list item 31.

### 168: A signed and an unsigned integer are compared in a type that holds both (2026-12-22)
**Status:** accepted (owner, 2026-12-22). Built 2026-12-22. Corrects how 079.3 was built.
**Context:** a comparison converted both sides to the "wider" of two types ranked by size, so the negative side of an `int` with a
`uint` wrapped around: `uint.MaxValue == -1` was true and `<` could be wrong. Every pair where the type picked was unsigned, or
where both had one size, was affected, also in `Switch`. In `1.0.0`.
**Decision:**
1. Such a pair is compared in C#'s promoted type: `int` up to 16 bits, `long` for a `uint` with a signed type.
2. A `ulong` with a signed type is compared as `decimal`. C# is the base, and where it has no answer (the comparison doesn't
   compile) the library gives a useful one if it's exact, as `decimal` is for both types.
3. Arithmetic on that pair stays refused: a sum needs a result type, a comparison doesn't. So does a negative literal
   against a `ulong`, most likely a mistake.
**Considered:**
- **Refusing the comparison, with the `ToLong()` hint:** breaks saved selectors, and the cast fails on the values a `ulong` is for.
- **Testing the sign first** (`i >= 0 && u == (ulong)i`): exact on SQL Server too, but `>` doesn't translate on SQLite.
**Consequence:** a fix, for `1.1.0`. The SQL gains casts (`bigint` for `uint`), which can keep an index from being used. As
`decimal`, EF Core 10 writes `decimal(18,2)` on SQL Server, too small for values over 16 digits, and SQLite stores a `ulong` over
`long.MaxValue` as a negative number; by 164 both are noted, not worked around.

### 169: `Select(value)`, a value computed for each element (2026-12-22)
**Status:** accepted (owner, 2026-12-22): `Select` alone, without `SelectMany` for now. Built 2026-12-22. Wish list item 24.
**Context:** only the aggregates took a value computed per element (063), so the distinct, first or largest computed values
couldn't be written.
**Decision:**
1. `Lines|Select(value)` builds LINQ's `Select` and gives an `IEnumerable<T>` of the value's type. The value is read on the
   element (PS-160.3), with `$` and `$root`, and is any selector: a member, a computed value, a condition or a literal.
2. After it the element is the value: `Lines|Select(Quantity * Price)|Where($ > 20)`.
3. Nulls are kept, as in C#. A value that can be null gives a nullable element type.
4. A collection as the value nests, as in C#, while a path flattens (`Orders.Lines`).
5. Category: a new `FunctionCategory.Projection`, since `Filtering` keeps or tests elements.
**Considered:**
- **Flattening a collection, as paths do:** C#'s name with another meaning.
- **Rejecting a collection:** `Orders|Select(Lines|Where(Returned))` would have no form at all.
- **`SelectMany`:** flattens a computed collection, which a path can't; left for later (owner), additive.
- **Several values per element, and the index overload:** the first needs a type to hold them, the second a syntax.
**Consequence:** additive under 032.3, for `1.1.0`. `First`, `Last` and `ElementAt` on a nested collection give null when there's no
such element, but a collection is taken as never null (076), so `Lines|Select(Tags)|First()|Count()` throws in memory when
there are no lines. The same already held for a `List<List<T>>` member.

### 170: `TryParse` gives the error as a value, and errors have codes (2026-12-22)
**Status:** accepted (owner, 2026-12-22): a `SelectorError` rather than the exception, and the codes now. Built 2026-12-22. Wish
list items 5 and 7. Extends 021.
**Context:** a client's invalid selector is a normal case, but the only way to learn of it was to catch an exception, and
the only way to tell errors apart was to read their messages.
**Decision:**
1. `SelectorPolicy.TryParse<T>`, with an overload for each of `Parse`'s. It's `false` when `Parse` throws a
   `SelectorParseException`; what the app got wrong still throws.
2. `null` and the empty text are errors, as in `IParsable` (161), since `true` promises a selector and `Parse("")` is `null`.
3. `SelectorError` holds what a client may see. The reason behind a hidden member stays in the exception's `InnerException`,
   and a hidden member has a missing one's code (047).
4. `SelectorErrorCode` has a few broad values, since the code of each error is contract and can't be split later. The
   exception has it too. `PropertyNotAvailable` was added while building, for members added as unavailable with a reason.
5. It's written to JSON by name.
**Considered:**
- **The `SelectorParseException` as the out value:** no new type, but it carries a stack trace and the hidden reason.
- **A parser that doesn't throw inside:** faster for invalid text only (about 0.1 ms today), and a rewrite of over 150 places.
  `TryParse` keeps its shape if that happens (wish list item 22).
- **Several errors at once:** the parser stops at the first.
- **Expected and actual types as values,** to translate a type mismatch: can be added to `SelectorError`.
- **The non-generic form:** it finds unknown properties and wrong types only when built, so `true` would promise too little.
**Consequence:** additive, for `1.1.0`. A fuzz property checks that `TryParse` agrees with `Parse` and that no error of the
library's own is `Other`. Found while testing: `Big == -1` on a `ulong`, and `Price > 1e30` on a `decimal`, were refused in
the generic form only. Fixed the same day (owner), as 103.4 and 168.3 already asked; a fuzz property now checks that what the
generic form refuses, the non-generic form refuses too. A match of `Switch` follows the same rule since the same day (owner):
both forms took `Big|Switch(-1, 1, 2)`, which `In` refused.

### 171: An enum isn't a number in arithmetic; `ToInt()` and `ToLong()` give its number (2026-12-22)
**Status:** accepted (owner, 2026-12-22). Built 2026-12-22. Amends 143 for the two casts.
**Context:** arithmetic took enums by accident: the check for a number read an enum's type code. `Status + 1` gave an `int`,
`Status * Price` on a `decimal` parsed and then failed with an `InvalidOperationException`, and an enum based on `long` was cut to
an `int`. Functions, comparisons and `OperatorCatalog` already said an enum isn't a number. In `1.0.0`, undocumented.
**Decision:**
1. Every arithmetic operator refuses an enum, in both forms, with the cast as a hint (`ToLong()` when the enum's type doesn't
   fit in an `int`).
2. `ToInt()` and `ToLong()` take an enum, as C#'s `(int)status`. A value that doesn't fit is an error, as for numbers.
3. The other casts don't: `ToInt()` first says what is meant, and `ToText()` would give the name in memory and the number in SQL.
4. It ships as a fix in `1.1.0`, though a saved `Status + 1` stops working; the changelog says so.
**Considered:**
- **Converting through the number:** breaks nothing, but supports `Status * Price` while `Status == 1` is refused.
- **C#'s rules** (`Status + 1` is a `Status`): changes saved selectors too, for a value few want.
**Consequence:** EF Core 10 translates the casts on SQLite, SQL Server and PostgreSQL. With the enum stored as text they're wrong
or fail in SQL; by 164 that's noted, not worked around.

### 172: `Abs`, with the value's type (2026-12-22)
**Status:** accepted (owner, 2026-12-22). Built 2026-12-22. Wish list item 27.
**Context:** an absolute value took `If(x < 0, -x, x)`, which writes `x` three times.
**Decision:**
1. `Abs`, piped or static, calls `Math.Abs` with the overload C# picks, so an `int` stays an `int`. `byte`, `ushort` and `uint`
   give `short`, `int` and `long`.
2. A `ulong`, which C# doesn't compile, is returned as it is: exact, as in 168.2.
3. The lowest value of a type is an `OverflowException`, as in C#.
**Considered:**
- **A `double` for every type but `decimal`,** as `Floor`: loses the type for nothing, since C# has the overloads.
- **Refusing a `ulong`:** no gain, the answer is known.
**Consequence:** additive, for `1.1.0`. EF Core 10 translates it, except on a `decimal` in SQLite and an `sbyte` in PostgreSQL; by 164
that's noted, not worked around.

### 173: `%`, C#'s remainder, with `null` for a zero divisor (2026-12-22)
**Status:** accepted (owner, 2026-12-22). Built 2026-12-22. Wish list item 26.
**Context:** `Number % 2 == 0` had only a formula as a substitute, and only for integers. `%` was an error everywhere.
**Decision:**
1. `%` binds as `*` and `/`, left to right, and follows the arithmetic rules for types, literals, enums and refused pairs.
2. The result has the sign of the left side, as in C#.
3. A zero divisor gives `null` for every type, as for `/` (120, 142), so the result is nullable unless the divisor is a literal
   other than zero.
4. A policy names it `"%"`.
**Considered:**
- **C#'s `DivideByZeroException` and `NaN`:** one zero row would fail a whole query, and it would differ from `/`.
- **A function `Mod(a, b)`:** a second way to write the same.
**Consequence:** additive, for `1.1.0`. EF Core 10 writes `%` for every number on SQLite, SQL Server and PostgreSQL, but the last two don't
have it for `double` and `float`; by 164 that's noted, not worked around.

### 174: A collection as an argument of `In` stands for its elements (2026-12-23)
**Status:** accepted (owner, 2026-12-23). Built 2026-12-23. Wish list item 31.
**Context:** a name could already carry a list (`AddValue("allowed", list)`), but `In` refused every collection (167.5), so "in the list
the app has" was `:allowed|Any($ == $root.Status)`.
**Decision:**
1. A collection argument of `In` means any of its elements: a name, a property or a computed one, alone or next to single
   values (`Status|In("Open", :others)`). This replaces 167.5 for collections; the subject still can't be one.
2. The elements follow `==`'s rules for values that aren't literals: numbers widen, and an enum isn't compared with a list of text.
3. It's built as `Enumerable.Contains`, in the type `==` would compare in. When that isn't the element's type, a list from
   `AddValue` is converted when the expression is built, so it stays a parameter; any other collection, a query included, gets a
   `Select` with the conversion.
4. A value of a named list that the comparison type can't hold (`NaN` next to a `decimal`) equals nothing, so it's left out.
5. An empty collection gives `false`. A null in it matches a null value. A null collection throws in memory, as for `Any`.
6. Under `InlineValuesOf` (132) a named list's values are written out as constants, as literals are.
7. No list literal in the text.
**Considered:**
- **A list of text for an enum:** convenient for a request's `["Open"]`, but `==` refuses it, and the error comes at parse time.
- **A null list as an empty one:** `!Status|In(:blocked)` would let everything through with no error.
- **`Any(x => x == value)`:** it's exactly `==`, but `Contains` is what C# code uses and what providers turn into `IN`. The two differ
  in memory on `NaN`, and on a `HashSet` with its own comparer.
- **A list literal:** `In("Open", "Pending")` covers it. It can be added later without a break.
**Consequence:** additive under 032.3. In a scratch app on EF Core 10, 30 shapes translate on SQLite, SQL Server and PostgreSQL, and
SQLite's rows match memory's; the queries weren't run on the other two. PostgreSQL gets a named list as one array parameter; the other
two get a parameter for each value.

### 175: `Parse<T, TResult>` checks the type a selector gives (2026-12-23)
**Status:** accepted (owner, 2026-12-23). Built 2026-12-23. Wish list item 6. Extends 160 and 170.
**Context:** a client's filter that isn't a condition parsed without an error. It failed in `CreateLambda<T, bool>`, as an
`ArgumentException` that reads as the app's bug, unless the app remembered to check `Type`.
**Decision:**
1. `SelectorPolicy.Parse<T, TResult>` and `TryParse<T, TResult>`, with an overload for each of `Parse<T>`'s and `TryParse<T>`'s, and
   `SelectorNames.Parse<T, TResult>`. They give a `PropertySelector<T>`.
2. They take exactly what `CreateLambda<T, TResult>` takes (160.2), by one shared rule: if it parses, the lambda builds.
3. A mismatch is a `SelectorParseException` with a new code, `ResultType`, and no position, since it's about the whole selector. A
   `bool?` where a `bool` is needed gets the hint conditions give.
4. The empty text is an error in both, since as the row itself it would be `null` and skip the check.
**Considered:**
- **The code `TypeMismatch`:** no new value, but an app couldn't tell "this isn't a condition" from an error inside the selector, and a
  code can't be split later (170.4).
- **A `PropertySelector<T, TResult>` type:** the type would travel with the selector, for much more public API.
- **Widening numbers:** it would differ from `CreateLambda`. Allowing it later breaks nothing.
- **A `Type` parameter, or "any number":** `selector.Type` answers both. They can be added.
- **The non-generic form:** it knows its type only when built.
**Consequence:** additive under 032.3.

### 176: `GetMemberReads` lists the members a selector's text reads (2026-12-23)
**Status:** accepted (owner, 2026-12-23). Built 2026-12-23. Wish list item 9.
**Context:** an app that audits columns, or loads what an in-memory selector needs, had to read the text or the built expression. Conditions
and `$root` make the first hard; the second also has what null handling and functions add.
**Decision:**
1. `SelectorExpressions.GetMemberReads<T>(selector)` gives a list of `SelectorMemberRead`: `Property`, and `Path` from the root.
2. Every step of a written path is listed once, in the order it's first read, including conditions, arguments and both branches of an
   `If`. A path inside a condition continues its collection's.
3. `Path` is `null` when the value doesn't come from one place in the root: an `If` between two objects, a name, a function's result.
4. What the caller supplied isn't opened: names, members (listed as themselves) and function lambdas. It's the line the
   policy rules draw: they check what the text says.
5. A hidden member can't appear, since the selector wouldn't parse.
**How:** the one place that turns a written path into properties records them while the expression is built. A lambda's parameter is traced
to its collection in the built expression afterwards.
**Considered:**
- **Walking the finished expression only:** it lists `.Value` and date parts nobody wrote, and loses the caller's members, which are
  replaced by their expression.
- **Properties without paths:** enough for an audit, not for `Include`.
- **Only navigations:** what is one is the EF Core model's to say, and the library doesn't depend on it.
- **The non-generic form:** it has no root type until it's converted.
**Consequence:** additive under 032.3. A custom function that builds an argument from its own selector text has that text's members
listed too.

### 177: Functions on text follow the current culture in memory, as C# does (2026-12-24)
**Status:** accepted (owner, 2026-12-24). Wish list item 18. Corrects 093.7, which says casts have no culture.
**Context:** running the tests under `tr-TR` and `de-DE` failed one: `Price|ToText()` gave `10,50`. A probe found the same dependence in
`ToLower`, `ToUpper`, `Compare`, `StartsWith`, `EndsWith`, `IndexOf`, and in ordering text. Reading a selector had none.
**Decision:**
1. The functions stay C#'s own methods, with C#'s dependence on `CultureInfo.CurrentCulture`. The function notes list them.
2. Reading a selector never depends on the culture (017), and neither do `==`, `In` and `Contains`.
3. CI runs both test projects under `tr-TR` and `de-DE`, and on Windows as well as Ubuntu. `TEST_CULTURE` sets the culture of a run.
**Considered:**
- **The culture-free methods** (`ToLowerInvariant`, `ToString(culture)`, an ordinal `Compare`): in a scratch app on EF Core 10, SQLite,
  SQL Server and PostgreSQL translate none of them, and all of the plain ones.
- **Setting the culture while a selector runs:** the library only builds the expression; the app runs it.
**Consequence:** no change in behaviour. The function notes said `StartsWith` and `EndsWith` were ordinal in memory; they aren't.

### 178: `Join` is piped on a collection of strings (2026-12-24)
**Status:** accepted (owner, 2026-12-24). Built 2026-12-24. Wish list item 28. Amends 016.3, which rejected any value piped into `Join`.
**Context:** nothing put a collection's strings together. In functions with both forms the piped value is the first argument, and `Join`'s
first argument is the separator. The options are compared in [proposals/join-collection.md](proposals/join-collection.md).
**Decision:**
1. `Tags|Join(", ")` builds `string.Join(string, IEnumerable<string>)`. It's piped only, like the aggregates, so the first-argument rule
   doesn't apply to it.
2. `Join(", ", Name, City)` stays static only. `Join(", ", Tags)` stays an error, which now shows the piped form.
3. The elements must be strings, as the static form's values must. The error for a type `ToText()` takes shows `Select($|ToText())`.
4. Whether a value can be piped is set per overload where it differs from the function: `FunctionSignature.Piped`, which only
   the library sets for now.
**Considered:**
- **C#'s order**, `Join(", ", Tags)`, alone or as well: it puts a long chain inside the parentheses. It can be added later.
- **A new name:** 077.6 invents names only where .NET has none.
- **Any element, as C#:** a collection of objects joined by mistake would give class names, and EF Core 10 doesn't translate it over a group.
**Consequence:** additive under 032.3. In `FunctionCatalog`, `Join` changes from `Rejected` to `Target`. Unpiped, `Join(", ")` stays an
argument-count error, even where the root is a collection.

### 179: A `decimal` is compared with a `double` as `double` (2026-12-25)
**Status:** accepted (owner, 2026-12-25). Built 2026-12-25. Wish list item 32. Corrects how 079.3 was built.
**Context:** `Price < Score` converted `Score` to `decimal`. In memory, `NaN`, an infinity or `1e30` threw an `OverflowException`, and
SQLite failed the query on a value too large. For SQL Server, EF Core 10 writes `CAST(Score AS decimal(18,2))`, so 10.504 would be
compared as 10.50.
**Decision:**
1. A `decimal` with a `double` or `float` is compared as `double`, also in `In` and `Switch`. C# has no answer (the comparison doesn't
   compile), and every `decimal` is within a `double`'s range.
2. A `double` known when the expression is built (a literal, a named value or a named list) is still compared as `decimal` if it fits:
   `Price < 10.504` stays exact and the database doesn't convert `Price`. A single named value that doesn't fit is compared as
   `double`; in a named list it's left out (174.4).
3. Arithmetic on the pair stays refused, with its cast hint.
**Considered:**
- **Keeping `decimal` and testing the range first:** more SQL for each comparison, and SQL Server would still round.
**Consequence:** a fix that changes some results. `decimal` rounded the `double` to about 15 digits, so a `decimal` property holding 0.3
equalled a computed 0.1 + 0.2 and now doesn't, nor does one holding 0.1 equal a `float` 0.1. `|Round(2)` on the computed side ignores the
difference; `ToDecimal()` doesn't take a `double`. Decimals that differ only past about 15 digits can compare as equal.
**Note (2026-12-26):** PostgreSQL rounded too: next to a `numeric(18,2)` column, EF Core 10 wrote `CAST(… AS numeric(18,2))`. An app's
`Price < (Price|Sqrt()) * 5` missed 17 of 787 rows there.

### 180: `Format` writes a number or a date as text (2026-12-26)
**Status:** accepted (owner, 2026-12-26). Built 2026-12-26. Wish list item 29.
**Context:** `ToText()` takes no date and no `double`, because their text depends on a format, so nothing could show a month as `2026-12`
or join a list of dates.
**Decision:**
1. `Created|Format("yyyy-MM")` builds C#'s `ToString(format, CultureInfo.InvariantCulture)` on a number, `DateTime`, `DateTimeOffset`,
   `DateOnly` or `TimeOnly`. It's piped only, as the casts.
2. The culture is always the invariant one, unlike `ToText()` (177). A culture argument can be added later.
3. The format is any text, literal or computed. A literal or a named value is checked against the type before the selector runs.
4. A standard format can ask for at most 99 digits: `"D999999999"` would build a text of two gigabytes, and selectors come from requests.
5. `ToText()` stays as it is. Its error on a date or a `double` shows `Format`, and so does `Join`'s on a collection of them.
6. No provider translates it in a filter, which doesn't stop it: C#'s semantics come first. A library built on this one hides it, rewrites
   it, or shadows it with its own (125), as QueryShaper does with its `Format(format, culture?)`.
**Considered:**
- **A format argument on `ToText()`:** `ToText()` follows the current culture and is translated; the two would differ in both.
**Consequence:** additive under 032.3; a new function name.

### 181: Selectors are compared by their text; record equality stays as it is (2026-12-26)
**Status:** accepted (owner, 2026-12-26). Documentation only. Wish list item 11.
**Context:** selectors are records, so `==` looks like it compares what they say. Two parses of the same text aren't equal: each part holds
the delegate that builds its expression, and a function holds its list of arguments.
**Decision:** no code change. The grammar says to compare `ToString()`, and to cache by the root type and the text, with the policy and the
names if they vary.
**Considered:**
- **Equality by text:** the same text can build something else under another policy or with other names, so equal selectors could give
  different results.
**Consequence:** none for existing code.

### 182: Mutation testing is a local tool with a written baseline (2026-12-26)
**Status:** accepted (owner, 2026-12-26). Done 2026-12-26. Wish list item 20.
**Decision:**
1. Stryker.NET is a local tool in `dotnet-tools.json`, run by hand. The baseline and how to run it are in
   [MUTATION-TESTING.md](MUTATION-TESTING.md).
2. It covers arithmetic, conditions, `If`, `Switch`, `In` and overload resolution first. Changes to strings are left out.
3. A real gap gets a test. The score isn't a target.
**Considered:**
- **A CI check with a minimum score:** a run takes 15 minutes, and single results vary between runs.
**Consequence:** none for the package.

### 183: A short roadmap, its history kept apart, and the wish list in the repository (2026-12-26)
**Status:** accepted (owner, 2026-12-26). Done 2026-12-26. Wish list item 21. Amends 131.3 for `ROADMAP.md`.
**Context:** the roadmap was 300 KB, mostly finished work and QueryShaper's, and hid what was still open. The wish list was a document outside
the repository.
**Decision:**
1. `ROADMAP.md` holds only where the project is, what is open, what is parked and what may come later. A finished item leaves it: its record
   is the decision and the changelog.
2. The old roadmap moves, unchanged, to [history/ROADMAP.md](history/ROADMAP.md). Older decisions that cite the roadmap mean that file.
3. The wish list is [WISHLIST.md](WISHLIST.md), now the main copy. Its numbers don't change, and finished items stay, marked with their decision.
**Considered:**
- **Deleting the old roadmap:** decisions cite its notes.
**Consequence:** none for the package.

### 184: A known `double` becomes the `decimal` its digits say; the tests run on .NET 10 and 11 (2026-12-26)
**Status:** accepted (owner, 2026-12-26). Built 2026-12-26. Amends 037.2. Adds to 179.2.
**Context:** .NET 11 changed the conversion of a `double` to `decimal`. .NET 10 rounds to about 15 digits; .NET 11 keeps the binary value, so
`1.1` becomes `1.1000000000000000888`. A literal without `m` is read as a `double` and converted next to a `decimal`, so `Price == 1.1` was
false on .NET 11 for a price of 1.1. The released `net10.0` package has this too, because the conversion is the runtime's.
**Decision:**
1. A literal, a named value or a named list is converted from the shortest text that reads back as the same `double`, which is what was
   written. The result doesn't depend on the version.
2. The conversion is done when the expression is built, not by a cast inside it.
3. The test projects target `net10.0` and `net11.0`, locally and in CI.
4. The package stays on `net10.0` only, which .NET 11 apps can use. It gets a build for a newer version when the library needs
   something only that version has.
**Considered:**
- **Rounding to 15 digits, as .NET 10 does:** changes nothing on .NET 10, but `0.30000000000000004` would still become `0.3`.
- **A `net11.0` build now** (037.2): a bigger package with the same code.
**Consequence:** a fix on .NET 11. On .NET 10, only values with more than about 15 digits (7 for a `float`) change.

### 185: Dates of a `DateTimeOffset`, `ToTimeOnly`, `TimeSpan` literals and the text of enums and `Guid`s (2026-12-27)
**Status:** accepted (owner, 2026-12-27). Built 2026-12-27. Wish list item 33, except dates. Extends 017.5 and 180.
**Context:** the time of a `DateTime` and the date of a `DateTimeOffset` had no function, held back when every provider had to run it (096 ended
that). A duration couldn't be written, so on SQL Server, which has no `TotalHours`, no filter could test one. Enums and `Guid`s couldn't be joined
as text.
**Decision:**
1. `ToDateOnly()` and `ToTimeOnly()` take a `DateTime` or a `DateTimeOffset`. The second is read at its own offset, as C#'s `.Date`. They're built on
   `.Date` and `.TimeOfDay`, which EF Core translates on SQL Server; it doesn't translate `.DateTime`.
2. `TimeSpan("…")` is read in the constant format only (`[-][d.]hh:mm[:ss[.fffffff]]`), and needs a `:`. `TimeSpan.Parse` reads `24:00:00` as 24 days and
   `90` as 90 days, with no error.
3. `Format` takes a `TimeSpan`.
4. `ToText()` takes an enum and a `Guid`, through `object.ToString`, the method C# calls. EF Core doesn't translate an enum's text from `Enum.ToString`.
5. What a database writes differently is documented, not corrected: an uppercase `Guid` on SQL Server and SQLite, and the number of combined flags.
**Considered:**
- **The UTC date of a `DateTimeOffset`:** the same on every database, but not C#'s, and `.UtcDateTime|ToDateOnly()` says it.
- **Differences between two `TimeOnly`:** from 22:00 to 06:00, C# says 8 hours, and PostgreSQL's subtraction is negative: a wrong result with no error.
  The parts can be compared instead.
- **`Sum` and `Average` of durations:** C# has neither; `Sum(Duration.TotalMinutes)` works.
- **Adding a `TimeSpan` to a date:** `AddHours(Duration.TotalHours)` works.
- **Dates with `ToText()`:** each database writes them its own way. `Format` is for showing them.
**Consequence:** additive under 032.3; two new function names. Checked on SQLite, SQL Server 2022 and PostgreSQL 17 with EF Core 10. SQLite runs neither
`ToTimeOnly()` nor either function on a `DateTimeOffset` in a filter, and doesn't order durations.
**Note (2026-12-27):** point 4 holds for an enum in a column. `DayOfWeek`, computed from a date, isn't translated in a filter on SQLite or SQL Server, and
on PostgreSQL its text is the number. `date.DayOfWeek.ToString()` in C# does the same there. Found by QueryShaper's tests.

### 186: No cache of parsed selectors (2026-12-27)
**Status:** accepted (owner, 2026-12-27). Wish list item 12, dropped.
**Context:** the same client text is parsed again on each request. The item asked for a benchmark first. It ran on an i7-13700H with .NET 10, EF Core 10 and
SQLite in memory, for a request with a filter, an ordering and four columns (six selectors):

| | No cache | Selectors cached | Lambdas cached |
|---|---|---|---|
| 20 rows, median of 7,000 alternated runs | 0.67 ms | 0.60 ms | 0.53 ms |

One selector parses in 0.5 to 13 µs, and its lookup takes 0.02 to 0.06 µs. The same request over 5,000 rows takes 6.8 ms, so there the saving is about 1%.
**Decision:** the library doesn't cache what it parses. An app that needs it caches the finished lambda, which saves twice as much, or the compiled function
for a filter run in memory: compiling one takes about 0.6 ms. The [grammar](property-selectors/reference/grammar.md) says which key to use.
**Considered:**
- **A bounded cache keyed by policy, type, text and names:** saves about 0.07 ms a request. A key that misses a part could give a selector parsed under
  another policy, client text needs a size limit, and names whose values change on each request would rarely hit.
**Consequence:** none for the package.

### 187: Lambda to text, `SelectorText.Of` (2026-12-27)
**Status:** accepted (owner, 2026-12-27). Built 2026-12-27. Wish list item 10.
**Context:** selector text in code, such as a mapping or a saved report, breaks without a compile error when a property is renamed. The analyzer (162)
reports it, but doesn't follow the rename.
**Decision:**
1. `SelectorText.Of<T>(Expression<Func<T, object?>>)` returns the text as a `string`.
2. It takes the members, operators and methods whose selector form means the same. Anything else throws a `NotSupportedException` that names the
   part. Nothing is approximated: `ToString("yyyy")` is refused, because it writes in the current culture and `Format` in the invariant one.
3. The text is parsed before it's returned, and its type must be the lambda's, apart from nullability.
4. **A variable is written as its value.** The clock (`DateTime.Now` and the like) stays a function.
5. A conversion the compiler adds is left out only when the selector's own promotion gives the same type. A test compares every pair of number types
   with C#.
6. A test fails when a built-in function is neither written from C# nor listed as having no C# form.
**Considered:**
- **Variables as names (`:min`):** keeps them changeable, but the text doesn't work without its values. It can be added later.
- **Marker methods for `DiffDays`, `Switch` and registered functions:** an API to keep for functions that can be written as text.
- **Returning a `PropertySelector<T>`:** the callers save or send text, and a string converts to one.
**Consequence:** additive. C# binds some calls on arrays to methods for spans, and to more of them on .NET 11, so the tests on both versions matter here.
**Note (2026-12-27):** 65 lambdas and their texts gave the same rows on SQLite, SQL Server 2022 and PostgreSQL 17 with EF Core 10. SQLite can't order
a duration in either form.

### 188: A `TimeSpan` literal is a query parameter (2026-12-27)
**Status:** accepted (owner, 2026-12-27). Built 2026-12-27, before `TimeSpan` literals (185) were released.
**Context:** date literals are constants in the query, one rule kept by the owner on 2026-12-10. A SQL Server `time` column holds less than 24 hours, and
EF Core 10 writes a longer or negative constant without its days or its sign: `Duration > TimeSpan("1.02:00:00")` compared with 2 hours and
returned wrong rows, with no error. Found by QueryShaper's tests.
**Decision:** `TimeSpan("…")` is built as a parameter, in a condition and anywhere else. SQL Server then refuses the value ("SqlDbType.Time overflow").
The four date literals stay constants.
**Considered:**
- **Only documenting it:** plain C# has the same fault with `TimeSpan.FromHours(26)` written in the query, but a wrong result without an error is
  what this library avoids.
- **Refusing long durations when parsing:** PostgreSQL's `interval` and memory hold them.
**Consequence:** two requests that differ only by a duration share one compiled query.
