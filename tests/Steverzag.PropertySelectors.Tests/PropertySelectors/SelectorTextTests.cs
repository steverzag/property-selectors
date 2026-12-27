using System.Collections;
using System.Globalization;
using System.Linq.Expressions;
using Steverzag.PropertySelectors.Metadata;

namespace Steverzag.PropertySelectors.Tests;

/// <summary><c>SelectorText.Of</c>: a C# lambda written as selector text (decision 187).</summary>
public class SelectorTextTests
{
    public enum Status { Pending, Paid, Shipped }

    [Flags]
    public enum Access : byte { None = 0, Read = 1, Write = 2 }

    public class Customer
    {
        public string Name { get; set; } = "Ann";
        public string? Email { get; set; }
        public bool IsVip { get; set; } = true;
    }

    public class Part
    {
        public int Weight { get; set; }
    }

    public class Line
    {
        public string Sku { get; set; } = "";
        public int Quantity { get; set; }
        public decimal UnitPrice { get; set; }
        public Status State { get; set; }
        public List<Part> Parts { get; set; } = [];
    }

    public class Order
    {
        public Guid Id { get; set; } = Guid.Parse("3f2504e0-4f89-11d3-9a0c-0305e82c3301");
        public string Number { get; set; } = "Ab-12";
        public string? Notes { get; set; }
        public decimal Total { get; set; } = 150.255m;
        public decimal? Discount { get; set; }
        public decimal? Paid { get; set; } = 40m;
        public double Score { get; set; } = 7.5;
        public float Ratio { get; set; } = 0.1f;
        public int Year { get; set; } = 7;
        public int Zero { get; set; }
        public int? MaybeYear { get; set; } = 3;
        public long Views { get; set; } = 3_000_000_000;
        public byte Tiny { get; set; } = 200;
        public short Small { get; set; } = 30_000;
        public char Letter { get; set; } = 'a';
        public bool IsGift { get; set; }
        public bool True { get; set; }
        public Status Status { get; set; } = Status.Paid;
        public Status? MaybeStatus { get; set; }
        public Access Access { get; set; } = Access.Read | Access.Write;
        public DateTime Created { get; set; } = new(2026, 12, 26, 10, 30, 0);
        public DateTimeOffset CreatedAt { get; set; } = new(2026, 12, 26, 23, 45, 0, TimeSpan.FromHours(-6));
        public DateOnly Day { get; set; } = new(2026, 12, 26);
        public TimeSpan Length { get; set; } = TimeSpan.FromHours(2);
        public Customer Customer { get; set; } = new();
        public List<string> Tags { get; set; } = ["a", "Ab-12"];
        public int[] Numbers { get; set; } = [5, 1, 7];
        public List<Line> Lines { get; set; } =
        [
            new() { Sku = "s", Quantity = 2, UnitPrice = 5, State = Status.Paid, Parts = [new() { Weight = 2 }] },
            new() { Sku = "t", Quantity = 9, UnitPrice = 4.5m, Parts = [new() { Weight = 1 }, new() { Weight = 30 }] },
        ];

        public int Own() => 1;
    }

    private static readonly Order Row = new();

    private static string Show(object? value) => value switch
    {
        null => "null",
        IEnumerable items and not string => "[" + string.Join(", ", items.Cast<object?>().Select(Show)) + "]",
        IFormattable number => number.ToString(null, CultureInfo.InvariantCulture),
        _ => value.ToString()!,
    };

    /// <summary>The text is the expected one, and gives what the C# lambda gives.</summary>
    private static void Same(string expected, Expression<Func<Order, object?>> lambda)
    {
        var text = SelectorText.Of(lambda);

        Assert.Equal(expected, text);
        Assert.Equal(Show(lambda.Compile()(Row)), Run(text));
        Assert.Equal(text, ((PropertySelector<Order>)text).ToString());
    }

    private static string Run(string text) => Show(SelectorExpressions.CreateLambda((PropertySelector<Order>)text).Compile(preferInterpretation: true).DynamicInvoke(Row));

    private static string Refused(Expression<Func<Order, object?>> lambda) => Assert.Throws<NotSupportedException>(() => SelectorText.Of(lambda)).Message;

    [Fact]
    public void Members()
    {
        Same("Total", o => o.Total);
        Same("Customer.Name", o => o.Customer.Name);
        Same("Number.Length", o => o.Number.Length);
        Same("Created.Year", o => o.Created.Year);
        Same("@True", o => o.True);
        Same("Lines|Count()", o => o.Lines.Count);
        Same("Numbers|Count()", o => o.Numbers.Length);
        Same("Paid", o => o.Paid!.Value);
        Same("Discount != null", o => o.Discount.HasValue);
        Same("!(Discount != null)", o => !o.Discount.HasValue);
        Same("Number|Trim()|Length", o => o.Number.Trim().Length);
        Same("Lines|First()|Sku.Length", o => o.Lines.First().Sku.Length);
    }

    [Fact]
    public void Collections()
    {
        Same("Lines|Sum(Quantity)", o => o.Lines.Sum(l => l.Quantity));
        Same("Numbers|Sum()", o => o.Numbers.Sum());
        Same("Lines|Average(UnitPrice)", o => o.Lines.Average(l => l.UnitPrice));
        Same("Lines|Max(UnitPrice)", o => o.Lines.Max(l => l.UnitPrice));
        Same("Numbers|Min()", o => o.Numbers.Min());
        Same("Numbers|Max()", o => o.Numbers.Max());
        Same("Numbers|Where($ > 1)|Any()", o => o.Numbers.Where(n => n > 1).Any());
        Same("Numbers|Count($ == 7)", o => o.Numbers.Count(n => n == 7));
        Same("Numbers|Distinct()|LongCount()", o => o.Numbers.Distinct().LongCount());
        Same("Numbers|Average()", o => o.Numbers.Average());
        Same("Numbers|First()", o => o.Numbers.First());
        Same("Lines|Count(Quantity > 2)", o => o.Lines.Count(l => l.Quantity > 2));
        Same("Lines|LongCount()", o => o.Lines.LongCount());
        Same("Lines|All(Quantity > 2)", o => o.Lines.All(l => l.Quantity > 2));
        Same("Tags|Any($ == \"a\")", o => o.Tags.Any(t => t == "a"));
        Same("Lines|Where(Quantity > 2)|Select(Sku)", o => o.Lines.Where(l => l.Quantity > 2).Select(l => l.Sku));
        Same("Lines|Select(Sku)", o => o.Lines.Select(l => l.Sku).ToList());
        Same("Numbers|OrderBy($)|Skip(1)|Take(1)", o => o.Numbers.OrderBy(n => n).Skip(1).Take(1));
        Same("Lines|OrderBy(State|ToInt())|ThenByDescending(Sku)|First()|Sku", o => o.Lines.OrderBy(l => (int)l.State).ThenByDescending(l => l.Sku).First().Sku);
        Same("Lines|OrderByDescending(State)|ThenBy(Sku)|Last()|Sku", o => o.Lines.OrderByDescending(l => l.State).ThenBy(l => l.Sku).Last().Sku);
        Same("Numbers|OrderByDescending($)|ElementAt(1)", o => o.Numbers.OrderByDescending(n => n).ElementAt(1));
        Same("Lines|ElementAt(1)|Sku", o => o.Lines[1].Sku);
        Same("Numbers|ElementAt(2)", o => o.Numbers[2]);
        Same("Lines|Where(Sku == \"t\")|First()|Quantity", o => o.Lines.First(l => l.Sku == "t").Quantity);
        Same("Lines|Last()|Sku", o => o.Lines.LastOrDefault()!.Sku);
        Same("Lines|Select(Sku)|Distinct()|Count()", o => o.Lines.Select(l => l.Sku).Distinct().Count());
        Same("Lines|DistinctBy(State)|Count()", o => o.Lines.DistinctBy(l => l.State).Count());
        Same("Numbers|Select($|Abs())", o => o.Numbers.Select(n => Math.Abs(n)));
    }

    [Fact]
    public void ALambdaInside_ReadsTheRowThroughRoot()
    {
        Same("Lines|Any(Quantity > $root.Year)", o => o.Lines.Any(l => l.Quantity > o.Year));
        Same("Lines|Any(Parts|Any(Weight > $root.Year))", o => o.Lines.Any(l => l.Parts.Any(p => p.Weight > o.Year)));
        Same("Lines|Where(Quantity > $root.Lines|Count())|Count()", o => o.Lines.Where(l => l.Quantity > o.Lines.Count).Count());

        Assert.Contains("only the innermost element and the row", Refused(o => o.Lines.Any(l => l.Parts.Any(p => p.Weight > l.Quantity))));
    }

    [Fact]
    public void Contains_IsInForAList_AndAnyForACollectionOfTheRow()
    {
        int[] years = [1, 7];
        var names = new List<string> { "Ann", "Bo" };
        var statuses = new HashSet<Status> { Status.Paid };
        Guid[] ids = [Row.Id];

        Same("Year|In(1, 7)", o => years.Contains(o.Year));
        Same("Year|In(1, 7)", o => Enumerable.Contains(years, o.Year));
        Same("!Customer.Name|In(\"Ann\", \"Bo\")", o => !names.Contains(o.Customer.Name));
        Same("Status|In(\"Paid\")", o => statuses.Contains(o.Status));
        Same("Id|In(\"3f2504e0-4f89-11d3-9a0c-0305e82c3301\")", o => ids.Contains(o.Id));
        Same("Year|In(1, Tiny|ToInt())", o => new[] { 1, (int)o.Tiny }.Contains(o.Year));
        Same("IsGift == true", o => o.IsGift == years.Contains(7));
        Same("Year > 1", o => o.Year > years.Min());
        Same("Tags|Any($ == \"a\")", o => o.Tags.Contains("a"));
        Same("Numbers|Any($ == 7)", o => o.Numbers.Contains(7));
        // The value is read inside Any's argument, where a bare name would be the element's.
        Same("Tags|Any($ == $root.Number)", o => o.Tags.Contains(o.Number));

        var ignoringCase = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "ANN" };
        Assert.Contains("compares its texts in its own way", Refused(o => ignoringCase.Contains(o.Customer.Name)));
        Assert.Contains("the list is empty", Refused(o => Array.Empty<int>().Contains(o.Year)));
    }

    [Fact]
    public void Operators_KeepTheirOrder()
    {
        Same("(Total - Discount|Coalesce(0m)) * 1.21m", o => (o.Total - (o.Discount ?? 0)) * 1.21m);
        Same("Year - (Zero - 1)", o => o.Year - (o.Zero - 1));
        Same("Year - Zero - 1", o => o.Year - o.Zero - 1);
        Same("Year / (Year * 2)", o => o.Year / (o.Year * 2));
        Same("Year % 4", o => o.Year % 4);
        Same("-(Year + 1)", o => -(o.Year + 1));
        Same("(-Year)|Abs()", o => Math.Abs(-o.Year));
        Same("Year * -3", o => o.Year * -3);
        Same("Year - -3", o => o.Year - -3);
        Same("Year > -3", o => o.Year > -3);
        Same("(Year > 1 || IsGift) && Zero == 0", o => (o.Year > 1 || o.IsGift) && o.Zero == 0);
        Same("Year > 1 || IsGift && Zero == 0", o => o.Year > 1 || o.IsGift && o.Zero == 0);
        Same("(Year > 1) == (Zero > 1)", o => o.Year > 1 == o.Zero > 1);
        Same("!!IsGift", o => !!o.IsGift);
        Same("!IsGift", o => !o.IsGift);
        Same("If(Year > 1, \"big\", \"small\")", o => o.Year > 1 ? "big" : "small");
        Same("If(Year > 10, 1, Year > 5, 2, 3)", o => o.Year > 10 ? 1 : o.Year > 5 ? 2 : 3);
        Same("Notes|Coalesce(Customer.Email, \"none\")", o => o.Notes ?? o.Customer.Email ?? "none");
        Same("Discount|Coalesce(0m)", o => o.Discount.GetValueOrDefault());
        Same("Discount|Coalesce(5m)", o => o.Discount.GetValueOrDefault(5));
    }

    [Fact]
    public void AConversionTheGrammarMakesByItself_IsLeftOut()
    {
        Same("Lines|Sum(Quantity * UnitPrice)", o => o.Lines.Sum(l => l.Quantity * l.UnitPrice));
        Same("Year / 2.0", o => o.Year / 2.0);
        Same("Year * 1.5m", o => o.Year * 1.5m);
        Same("Year / 2m", o => (decimal)o.Year / 2);
        Same("Year > 2.5", o => o.Year > 2.5);
        Same("Tiny + Tiny", o => o.Tiny + o.Tiny);
        Same("Small * Tiny", o => o.Small * o.Tiny);
        Same("Tiny + 100", o => o.Tiny + 100);
        Same("Tiny == 200", o => o.Tiny == 200);
        Same("Year + Views", o => o.Year + o.Views);
        Same("Total - Paid", o => o.Total - o.Paid);
        Same("Year|Pow(2)", o => Math.Pow(o.Year, 2));
        Same("Year|Sqrt()", o => Math.Sqrt(o.Year));
    }

    [Fact]
    public void AConversionThatChangesTheResult_Stays()
    {
        // Without one, each of these would divide or add as int.
        Same("Year|ToDouble() / Tiny", o => (double)o.Year / o.Tiny);
        Same("Year|ToLong() * 3000000000L", o => o.Year * 3_000_000_000L);
        Same("Year|ToLong() * 1000000000L", o => o.Year * 1_000_000_000L);
        Same("(Year / 2)|ToDouble()", o => (double)(o.Year / 2));
        Same("Total|ToInt()", o => (int)o.Total);
        Same("Total|ToDouble() * Score", o => (double)o.Total * o.Score);
        Same("Status|ToInt()", o => (int)o.Status);
        Same("Status|ToInt() + 1", o => (int)o.Status + 1);
        Same("Total|Greatest(Year|ToDecimal())", o => Math.Max(o.Total, o.Year));
        Same("Ratio|ToDouble() == 0.1", o => o.Ratio == 0.1);
    }

    /// <summary>Every pair of numbers, plain, cast or literal, with every operator: the conversions left out never change the result.</summary>
    [Fact]
    public void ANumberPair_GivesWhatCSharpGives()
    {
        var row = Expression.Parameter(typeof(Order), "o");
        Type[] types = [typeof(int), typeof(long), typeof(double), typeof(decimal)];
        List<Expression> operands = [Expression.Constant(3), Expression.Constant(3L), Expression.Constant(2.5), Expression.Constant(2.5m), Expression.Constant(2.0)];
        foreach (var name in new[] { "Tiny", "Small", "Year", "MaybeYear", "Views", "Score", "Total" })
        {
            var property = Expression.Property(row, name);
            operands.Add(property);
            operands.AddRange(types.Where(t => t != property.Type && (name is not ("Score" or "Total" or "Views") || t == typeof(double))).Select(t => Expression.Convert(property, t)));
        }
        ExpressionType[] operators =
        [
            ExpressionType.Add, ExpressionType.Subtract, ExpressionType.Multiply, ExpressionType.Divide, ExpressionType.Modulo,
            ExpressionType.Equal, ExpressionType.LessThan, ExpressionType.GreaterThanOrEqual,
        ];

        var wrong = new List<string>();
        var count = 0;
        foreach (var left in operands)
            foreach (var right in operands)
            {
                if ((left is ConstantExpression && right is ConstantExpression) || Common(left.Type, right.Type) is not { } common)
                    continue;
                foreach (var op in operators)
                {
                    var body = Expression.MakeBinary(op, To(left, common), To(right, common));
                    var lambda = Expression.Lambda<Func<Order, object?>>(Expression.Convert(body, typeof(object)), row);
                    var expected = Show(lambda.Compile(preferInterpretation: true)(Row));
                    count++;
                    string text;
                    try { text = SelectorText.Of(lambda); }
                    catch (NotSupportedException e) { wrong.Add($"{body}: {e.Message}"); continue; }
                    if (Run(text) is var actual && actual != expected)
                        wrong.Add($"{body} is {expected}, and {text} is {actual}");
                }
            }

        Assert.True(count > 3000, $"{count} pairs");
        Assert.True(wrong.Count == 0, $"{wrong.Count} of {count}:\n" + string.Join("\n", wrong.Take(25)));

        static Expression To(Expression operand, Type type) => operand.Type == type ? operand
            : operand is ConstantExpression { Value: var value } && !type.IsGenericType ? Expression.Constant(Convert.ChangeType(value, type, CultureInfo.InvariantCulture), type)
            : Expression.Convert(operand, type);

        // C#'s own promotion. A decimal with a double doesn't compile.
        static Type? Common(Type left, Type right)
        {
            Type[] order = [typeof(int), typeof(long), typeof(double), typeof(decimal)];
            int Rank(Type type) => Math.Max(0, Array.IndexOf(order, Nullable.GetUnderlyingType(type) ?? type));
            var (a, b) = (Rank(left), Rank(right));
            if (Math.Max(a, b) == 3 && Math.Min(a, b) == 2)
                return null;
            var type = order[Math.Max(a, b)];
            return (Nullable.GetUnderlyingType(left) ?? Nullable.GetUnderlyingType(right)) is null ? type : typeof(Nullable<>).MakeGenericType(type);
        }
    }

    [Fact]
    public void Enums_AreWrittenByName()
    {
        var wanted = Status.Paid;
        Status? none = null;

        Same("Status == \"Paid\"", o => o.Status == Status.Paid);
        Same("\"Paid\" == Status", o => wanted == o.Status);
        Same("Status != \"Shipped\"", o => o.Status != Status.Shipped);
        Same("Status > \"Pending\"", o => o.Status > Status.Pending);
        Same("MaybeStatus == \"Paid\"", o => o.MaybeStatus == wanted);
        Same("MaybeStatus == null", o => o.MaybeStatus == none);
        Same("Status == MaybeStatus", o => o.Status == o.MaybeStatus);
        Same("Access == \"Read, Write\"", o => o.Access == (Access.Read | Access.Write));
        Same("Lines|Count(State == \"Paid\")", o => o.Lines.Count(l => l.State == Status.Paid));
        Same("Status|ToInt() == 99", o => (int)o.Status == 99);
        Same("Status|ToText()", o => o.Status.ToString());

        Assert.Contains("can only be compared", Refused(o => o.IsGift ? Status.Paid : o.Status));
    }

    [Fact]
    public void AVariable_IsWrittenAsItsValue()
    {
        var min = 100m;
        var from = new DateTime(2026, 1, 1);
        var customer = new Customer { Name = "a\"b" };
        string? nothing = null;
        var id = Row.Id;
        var text = SelectorText.Of<Order>(o => o.Total > min);
        min = 500m;

        Assert.Equal("Total > 100m", text);
        Same("Total > 500m", o => o.Total > min);
        Same("Created > DateTime(\"2026-01-01T00:00:00.0000000\")", o => o.Created > from);
        Same("Created > DateTime(\"2026-01-02T00:00:00.0000000\")", o => o.Created > from.AddDays(1));
        Same("Day == DateOnly(\"2026-12-26\")", o => o.Day == new DateOnly(2026, 12, 26));
        Same("Length > TimeSpan(\"01:30:00\")", o => o.Length > TimeSpan.FromMinutes(90));
        Same("Customer.Name != \"a\"\"b\"", o => o.Customer.Name != customer.Name);
        Same("Customer.Email == null", o => o.Customer.Email == nothing);
        Same("Id == \"3f2504e0-4f89-11d3-9a0c-0305e82c3301\"", o => o.Id == id);
        Same("Lines|Any(UnitPrice > 500m)", o => o.Lines.Any(l => l.UnitPrice > min));

        Assert.Contains("null can only be compared", Refused(o => o.Number + nothing));
    }

    [Fact]
    public void TheClock_IsReadWhenTheSelectorRuns()
    {
        Assert.Equal("Created > Now()|AddDays(-7)", SelectorText.Of<Order>(o => o.Created > DateTime.Now.AddDays(-7)));
        Assert.Equal("Created >= Today()", SelectorText.Of<Order>(o => o.Created >= DateTime.Today));
        Assert.Equal("Created < UtcNow()", SelectorText.Of<Order>(o => o.Created < DateTime.UtcNow));
        Assert.Equal("CreatedAt < NowOffset()", SelectorText.Of<Order>(o => o.CreatedAt < DateTimeOffset.Now));
        Assert.Equal("CreatedAt < UtcNowOffset()", SelectorText.Of<Order>(o => o.CreatedAt < DateTimeOffset.UtcNow));
        Assert.Equal("Today()|Year", SelectorText.Of<Order>(o => DateTime.Today.Year));
    }

    [Fact]
    public void MathMethods()
    {
        Same("Total|Round(2)", o => Math.Round(o.Total, 2));
        Same("Total|Round()", o => Math.Round(o.Total));
        Same("Score|Ceiling()", o => Math.Ceiling(o.Score));
        Same("Score|Floor()", o => Math.Floor(o.Score));
        Same("Total|Truncate()", o => Math.Truncate(o.Total));
        Same("Total|Sign()", o => Math.Sign(o.Total));
        Same("Year|Greatest(3)", o => Math.Max(o.Year, 3));
        Same("(-3)|Least(Year)", o => Math.Min(-3, o.Year));
        Same("Score|Exp()", o => Math.Exp(o.Score));
        Same("Score|Log()", o => Math.Log(o.Score));
        Same("Score|Log10()", o => Math.Log10(o.Score));
        Same("Score|Sin() + Score|Cos() + Score|Tan()", o => Math.Sin(o.Score) + Math.Cos(o.Score) + Math.Tan(o.Score));
        Same("(Score / 10.0)|Asin() + (Score / 10.0)|Acos()", o => Math.Asin(o.Score / 10) + Math.Acos(o.Score / 10));
        Same("Score|Atan() + Score|Atan2(0.5)", o => Math.Atan(o.Score) + Math.Atan2(o.Score, 0.5));

        Assert.Contains("Math.Round", Refused(o => Math.Round(o.Total, MidpointRounding.AwayFromZero)));
        Assert.Contains("Log can't be called with", Refused(o => Math.Log(o.Score, 2)));
    }

    [Fact]
    public void StringMethods()
    {
        Same("Number|ToUpper()|Substring(1)", o => o.Number.ToUpper().Substring(1));
        Same("Number|ToLower()|Substring(1, 2)", o => o.Number.ToLower().Substring(1, 2));
        Same("Number|TrimStart()|TrimEnd()", o => o.Number.TrimStart().TrimEnd());
        Same("Number|Contains(\"b\")", o => o.Number.Contains("b"));
        Same("Number|Contains(\"b\")", o => o.Number.Contains('b'));
        Same("Number|StartsWith(\"A\") && Number|EndsWith(\"2\")", o => o.Number.StartsWith("A") && o.Number.EndsWith("2"));
        Same("Number|IndexOf(\"-\")", o => o.Number.IndexOf("-"));
        Same("Number|Replace(\"-\", \"\")", o => o.Number.Replace("-", ""));
        Same("Notes|IsNullOrEmpty()", o => string.IsNullOrEmpty(o.Notes));
        Same("Notes|IsNullOrWhiteSpace()", o => string.IsNullOrWhiteSpace(o.Notes));
        Same("Number|Compare(\"B\") < 0", o => string.Compare(o.Number, "B") < 0);
        Same("Number|Concat(\"-\", Customer.Name)", o => o.Number + "-" + o.Customer.Name);
        Same("Number|Concat(\"-\", Customer.Name, \"-\")|Concat(Year|ToText())", o => o.Number + "-" + o.Customer.Name + "-" + o.Year.ToString());
        Same("Number|Concat(Customer.Name)", o => string.Concat(o.Number, o.Customer.Name));
        Same("Tags|Join(\", \")", o => string.Join(", ", o.Tags));
        Same("Join(\", \", Number, Customer.Name)", o => string.Join(", ", new[] { o.Number, o.Customer.Name }));

        Assert.Contains("Turn 'o.Year' into text first, with ToString()", Refused(o => o.Number + o.Year));
        Assert.Contains("no function stands for this", Refused(o => o.Number.Contains("B", StringComparison.OrdinalIgnoreCase)));
        Assert.Contains("no function stands for this", Refused(o => o.Number.Trim('A')));
        Assert.Contains("no function stands for this", Refused(o => $"{o.Number}/{o.Year}"));
    }

    [Fact]
    public void DateMethods()
    {
        Same("Created|AddDays(3)", o => o.Created.AddDays(3));
        Same("Created|AddDays(1.5)", o => o.Created.AddDays(1.5));
        Same("Created|AddHours(Year)", o => o.Created.AddHours(o.Year));
        Same("Created|AddYears(1)|AddMonths(-1)", o => o.Created.AddYears(1).AddMonths(-1));
        Same("Created|AddMinutes(5)|AddSeconds(5)|AddMilliseconds(5)", o => o.Created.AddMinutes(5).AddSeconds(5).AddMilliseconds(5));
        Same("Day|AddDays(3)", o => o.Day.AddDays(3));
        Same("Created|ToDateOnly()", o => DateOnly.FromDateTime(o.Created));
        Same("Created|ToTimeOnly()", o => TimeOnly.FromDateTime(o.Created));
        Same("CreatedAt.Date|ToDateOnly()", o => DateOnly.FromDateTime(o.CreatedAt.Date));
        Same("Created|Format(\"yyyy-MM\")", o => o.Created.ToString("yyyy-MM", CultureInfo.InvariantCulture));

        Assert.Contains("CultureInfo.InvariantCulture", Refused(o => o.Created.ToString("yyyy-MM")));
        Assert.Contains("DiffDays", Refused(o => (o.Created - o.Created).Days));
    }

    [Fact]
    public void WhatHasNoSelectorForm_IsRefused_AndNamed()
    {
        Assert.Contains("'o.Own()'", Refused(o => o.Own()));
        Assert.Contains("'new ", Refused(o => new { o.Year }));
        Assert.Contains("an element's index", Refused(o => o.Lines.Select((l, i) => i)));
        Assert.Contains("no conversion to float", Refused(o => (float)o.Year));
        Assert.Contains("SelectMany", Refused(o => o.Lines.SelectMany(l => l.Parts)));
        Assert.Contains("Single", Refused(o => o.Lines.Single()));
        Assert.NotEmpty(Refused(o => o.Letter == 'a'));
        Assert.Contains("AddChecked", Refused(o => checked(o.Year + 1)));
        Assert.Throws<ArgumentNullException>(() => SelectorText.Of<Order>(null!));
    }

    [Fact]
    public void ACapturedVariable_IsNamedAsInTheCode()
    {
        Func<Line, bool> predicate = l => l.Quantity > 1;

        var message = Refused(o => o.Lines.Where(predicate));

        Assert.Contains("'o.Lines.Where(predicate)'", message);
    }

    [Fact]
    public void ANull_GivesNull_WhereCSharpThrows()
    {
        Assert.Equal("null", Run(SelectorText.Of<Order>(o => o.Notes!.Length)));
        Assert.Equal("null", Run(SelectorText.Of<Order>(o => o.Discount!.Value)));
        Assert.Equal("null", Run(SelectorText.Of<Order>(o => o.Year / o.Zero)));
        Assert.Equal("null", Run(SelectorText.Of<Order>(o => o.Lines.Where(l => l.Quantity > 99).Max(l => l.UnitPrice))));
    }

    [Fact]
    public void AGroup_IsReadFromTheStartOfTheChain()
    {
        var group = Row.Lines.GroupBy(l => 1).Single();
        Expression<Func<IGrouping<int, Line>, object?>> sum = g => g.Sum(l => l.Quantity) + g.Key;

        var text = SelectorText.Of(sum);

        Assert.Equal("Sum(Quantity) + Key", text);
        Assert.Equal(12, SelectorExpressions.CreateLambda((PropertySelector<IGrouping<int, Line>>)text).Compile().DynamicInvoke(group));
    }

    /// <summary>A new function is either written from C# here, or listed as one with no C# form.</summary>
    [Fact]
    public void EveryFunction_IsWrittenFromCSharp_OrKnownNotToBe()
    {
        string[] noCSharpForm = ["CountDistinct", "DiffDays", "DiffHours", "DiffMinutes", "DiffMonths", "DiffSeconds", "DiffWeeks", "DiffYears", "Switch"];
        string[] literals = ["DateOnly", "DateTime", "DateTimeOffset", "TimeOnly", "TimeSpan"];
        var source = File.ReadAllText(Path.Combine(Repository(), "tests", "Steverzag.PropertySelectors.Tests", "PropertySelectors", "SelectorTextTests.cs"));

        var missing = BuiltIns()
            .Except(noCSharpForm).Except(literals)
            .Where(name => !System.Text.RegularExpressions.Regex.IsMatch(source, $@"(Same|Equal)\("".*\b{name}\("));

        Assert.Empty(missing);
        Assert.Empty(noCSharpForm.Except(BuiltIns()));
    }

    private static IEnumerable<string> BuiltIns() => Steverzag.PropertySelectors.Registration.BuiltInFunctions.All.Select(f => f.Name);

    private static string Repository([System.Runtime.CompilerServices.CallerFilePath] string file = "")
        => Path.GetFullPath(Path.Combine(Path.GetDirectoryName(file)!, "..", "..", ".."));
}
