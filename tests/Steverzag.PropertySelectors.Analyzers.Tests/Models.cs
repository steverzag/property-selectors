namespace Steverzag.PropertySelectors.Analyzers.Tests.Models;

// The types selectors are checked against. The tests compile source that refers to them, and parse the same text against
// them at run time, so the analyzer and the library see the same types.

public abstract class Entity
{
    public Guid Key { get; set; }
}

public class Order : Entity
{
    public int Id { get; set; }
    public string Number { get; set; } = "";
    public decimal Total { get; set; }
    public DateTime CreatedAt { get; set; }
    public int? Priority { get; set; }
    public bool Paid { get; set; }
    public Customer? Customer { get; set; }
    public List<Line> Lines { get; set; } = [];
    public Line[] Archived { get; set; } = [];
    public IReadOnlyList<string> Tags { get; set; } = [];
    public Address? Delivery { get; set; }
    public bool True { get; set; }
    public string this[int index] => Number;
    public static int Shared { get; set; }
    internal int Hidden { get; set; }
    public int Field;
}

public class Customer
{
    public string Name { get; set; } = "";
    public Address Address { get; set; } = new();
    public List<Order> Orders { get; set; } = [];
}

public struct Address
{
    public string City { get; set; }
    public string Country { get; set; }
}

public class Line
{
    public int Quantity { get; set; }
    public decimal UnitPrice { get; set; }
    public bool Returned { get; set; }
    public Product Product { get; set; } = new();
}

public class Product
{
    public string Name { get; set; } = "";
    public string Sku { get; set; } = "";
}

public interface INamed
{
    string Name { get; }
}

public interface IShape : INamed
{
    double Area { get; }
}
