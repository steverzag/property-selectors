# Members a selector reads

`SelectorExpressions.GetMemberReads` lists the members a selector's text reads, each with its path from the object the
selector starts from (decision 176):

```csharp
var filter = policy.Parse<Order, bool>("Lines|Any(Product.Price > $root.Budget) && Customer.Name != null");

foreach (var read in SelectorExpressions.GetMemberReads(filter))
    Console.WriteLine($"{read.Path} ({read.Property.DeclaringType!.Name})");

// Lines (Order)
// Lines.Product (Line)
// Lines.Product.Price (Product)
// Budget (Order)
// Customer (Order)
// Customer.Name (Customer)
```

`Property` is the `PropertyInfo`, so the app can look at its type, its attributes or its column in the EF Core model.

## What is listed

- **Every step of a path,** once, in the order it's first read.
- **Conditions, arguments and both branches of an `If`.** The list is what the selector can read, not what it reads for one row.
- **What the text says.** `Created.Year` lists `Year`. `Shipped|DiffMonths(Created)` lists only the two dates, though the function
  reads their years and months.
- **Not what is inside an expression you supply:** a [name](names-and-members.md#names-name) such as `:total` isn't listed, a
  [member](names-and-members.md#members) you added is listed as that member, and a custom function's own lambda isn't opened. If those
  read something an audit needs, record it where you define them.
- **Not the members of a whole object.** A selector that gives a `Customer` lists `Customer`, although the client gets all of it.

`Path` is `null` when the value isn't in one place: `If(Gift, Payer, Customer)|Name` reads `Name` from either, and `:parent|Name` from
a name. `Property` is always there.

It's for the generic form. Convert the other one with `ToGeneric<T>()` first.

## What it's for

- **An audit:** log which columns a client's report read.
- **Loading what an in-memory selector needs.** EF Core loads by itself what a translated query reads, but a compiled selector finds only
  what was loaded. `Include` takes the paths that are navigations:

  ```csharp
  var navigations = SelectorExpressions.GetMemberReads(selector)
      .Where(read => read.Path is not null
          && db.Model.FindEntityType(read.Property.DeclaringType!)?.FindNavigation(read.Property.Name) is not null);

  IQueryable<Order> orders = db.Orders;
  foreach (var read in navigations)
      orders = orders.Include(read.Path!);
  ```

- **Dropping cached results:** the declaring types say which entities a result depends on. The list isn't a cache key: `Total > 5` and
  `Total > 9` read the same members.
