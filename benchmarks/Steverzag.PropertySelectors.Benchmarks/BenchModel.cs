namespace Steverzag.PropertySelectors.Benchmarks
{
	public enum OrderStatus { Pending, Paid, Shipped, Cancelled }

	public sealed class Customer
	{
		public int Id { get; set; }
		public string Name { get; set; } = "";
		public string? Email { get; set; }
		public string Country { get; set; } = "";
	}

	public sealed class OrderLine
	{
		public int Id { get; set; }
		public string Sku { get; set; } = "";
		public int Quantity { get; set; }
		public decimal UnitPrice { get; set; }
	}

	public sealed class Order
	{
		public int Id { get; set; }
		public string Number { get; set; } = "";
		public string? Notes { get; set; }
		public OrderStatus Status { get; set; }
		public decimal Total { get; set; }
		public decimal? Discount { get; set; }
		public int Year { get; set; }
		public int Quarter { get; set; }
		public DateTime CreatedAt { get; set; }
		public DateOnly? ShippedOn { get; set; }
		public List<string> Tags { get; set; } = [];
		public int CustomerId { get; set; }
		public Customer Customer { get; set; } = null!;
		public List<OrderLine> Lines { get; set; } = [];
	}
}
