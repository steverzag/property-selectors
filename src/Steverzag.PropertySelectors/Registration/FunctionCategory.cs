namespace Steverzag.PropertySelectors
{
	/// <summary>The group a function belongs to, so a UI can list functions by kind.</summary>
	public enum FunctionCategory
	{
		/// <summary>A function that sets no category, such as a custom one.</summary>
		Other,
		/// <summary>Counts, sums, averages and other values computed over a collection.</summary>
		Aggregation,
		/// <summary>One element of a collection: the first, the last, or one at an index.</summary>
		Element,
		/// <summary>Ordering a collection.</summary>
		Ordering,
		/// <summary>Rounding, powers, logarithms, trigonometry, and the larger or smaller of two values.</summary>
		Math,
		/// <summary>Functions on strings.</summary>
		String,
		/// <summary>Date and time literals, arithmetic and the current date.</summary>
		Date,
		/// <summary>Handling null values.</summary>
		Null,
		/// <summary>A value chosen by a condition, like SQL's <c>CASE</c> (<c>If()</c> and <c>Switch()</c>), and a test against a list, <c>In()</c>.</summary>
		Conditional,
		/// <summary>Converting a value to another type: <c>ToInt()</c>, <c>ToText()</c>, <c>Format()</c> and the like.</summary>
		Conversion,
		/// <summary>
		/// Keeping some elements of a collection, or testing them: <c>Where()</c>, <c>Any()</c>, <c>All()</c>, <c>Take()</c>,
		/// <c>Skip()</c>, <c>Distinct()</c>, <c>DistinctBy()</c>.
		/// </summary>
		Filtering,
		/// <summary>A value computed for each element of a collection: <c>Select()</c>.</summary>
		Projection,
	}
}
