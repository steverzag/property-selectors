# PropertySelectors

**[Steverzag.PropertySelectors](docs/property-selectors/README.md)** is a small language for queries whose shape is chosen at run time. It turns
text such as `Address.City` or `Lines|Sum(Quantity * UnitPrice)` into a LINQ expression that EF Core and other query providers translate to
SQL. It has no dependencies.

To filter, order, page and group from a client's request, use **[Steverzag.QueryShaper](https://github.com/steverzag/query-shaper)**, which is
built on it.

## Install

```shell
dotnet add package Steverzag.PropertySelectors
```

PropertySelectors targets .NET 10, and is tested on .NET 10 and 11.

## Documentation

- [Getting started](docs/property-selectors/getting-started.md), [all the docs](docs/property-selectors/README.md)
- [Upgrading to 1.0](https://github.com/steverzag/query-shaper/blob/main/docs/upgrading-to-1.0.md) from a preview, one guide for every package

## Working on this repo

```
src/         the package
tests/       PropertySelectors.Tests
benchmarks/  the parser's benchmarks, never packed
docs/        the docs, the decisions, the roadmap and the wish list
```

```shell
dotnet build Steverzag.PropertySelectors.sln
dotnet test Steverzag.PropertySelectors.sln
```

It needs the .NET 11 SDK and the .NET 10 runtime, since the tests run on both.

Why things are the way they are: [docs/decisions.md](docs/decisions.md). What comes next: [docs/ROADMAP.md](docs/ROADMAP.md) and [docs/WISHLIST.md](docs/WISHLIST.md).
How a version is released: [docs/RELEASING.md](docs/RELEASING.md).
How well the tests catch mistakes: [docs/MUTATION-TESTING.md](docs/MUTATION-TESTING.md).
