namespace Steverzag.PropertySelectors.Analyzers
{
	/// <summary>
	/// The names of the library's built-in functions. The analyzer can't reference the library, so the list is copied;
	/// <c>BuiltInFunctionsTests</c> fails when it differs from <c>FunctionCatalog</c>.
	/// </summary>
	internal static class BuiltInFunctions
	{
		internal static readonly IReadOnlyList<string> Names = new[]
		{
			"Count", "LongCount", "CountDistinct", "Sum", "Average", "Min", "Max",
			"First", "Last", "ElementAt",
			"OrderBy", "OrderByDescending", "ThenBy", "ThenByDescending",
			"Where", "Any", "All", "Take", "Skip", "Distinct", "DistinctBy", "Select",
			"Abs", "Ceiling", "Floor", "Round", "Truncate", "Sign", "Pow", "Sqrt", "Exp", "Log", "Log10",
			"Sin", "Cos", "Tan", "Asin", "Acos", "Atan", "Atan2", "Greatest", "Least",
			"ToUpper", "ToLower", "Trim", "TrimStart", "TrimEnd", "Substring", "IndexOf", "Replace", "Contains",
			"StartsWith", "EndsWith", "Concat", "Join", "Compare", "IsNullOrEmpty", "IsNullOrWhiteSpace",
			"AddYears", "AddMonths", "AddDays", "AddHours", "AddMinutes", "AddSeconds", "AddMilliseconds",
			"Now", "UtcNow", "NowOffset", "UtcNowOffset", "Today",
			"DiffDays", "DiffHours", "DiffMinutes", "DiffSeconds", "DiffWeeks", "DiffMonths", "DiffYears",
			"DateTime", "DateTimeOffset", "DateOnly", "TimeOnly", "TimeSpan",
			"ToInt", "ToLong", "ToDouble", "ToDecimal", "ToText", "ToDateOnly", "ToTimeOnly", "Format",
			"Coalesce", "If", "Switch", "In",
		};

		private static readonly HashSet<string> Set = new(Names, StringComparer.Ordinal);

		/// <summary>Whether <paramref name="name"/> is a built-in function. Names are case-sensitive, as in the library.</summary>
		internal static bool Contains(string name) => Set.Contains(name);

		/// <summary>
		/// The function <paramref name="name"/> most likely meant, among the built-in ones and <paramref name="known"/>: one
		/// that differs only by case, otherwise the closest within two edits, if only one is that close.
		/// </summary>
		internal static string? Closest(string name, IEnumerable<string>? known = null)
		{
			var candidates = known is null ? Names : Names.Concat(known).Distinct(StringComparer.Ordinal).ToList();

			var differentlyCased = candidates.FirstOrDefault(candidate => string.Equals(candidate, name, StringComparison.OrdinalIgnoreCase));
			if (differentlyCased is not null)
				return differentlyCased;

			string? best = null;
			var bestDistance = int.MaxValue;
			var tied = false;
			foreach (var candidate in candidates)
			{
				var distance = Distance(name, candidate);
				if (distance < bestDistance)
				{
					best = candidate;
					bestDistance = distance;
					tied = false;
				}
				else if (distance == bestDistance)
				{
					tied = true;
				}
			}

			return bestDistance <= 2 && !tied && bestDistance < name.Length ? best : null;
		}

		/// <summary>Levenshtein distance, ignoring case.</summary>
		private static int Distance(string a, string b)
		{
			var previous = new int[b.Length + 1];
			var current = new int[b.Length + 1];
			for (var j = 0; j <= b.Length; j++)
				previous[j] = j;

			for (var i = 1; i <= a.Length; i++)
			{
				current[0] = i;
				for (var j = 1; j <= b.Length; j++)
				{
					var cost = char.ToUpperInvariant(a[i - 1]) == char.ToUpperInvariant(b[j - 1]) ? 0 : 1;
					current[j] = Math.Min(Math.Min(current[j - 1] + 1, previous[j] + 1), previous[j - 1] + cost);
				}

				(previous, current) = (current, previous);
			}

			return previous[b.Length];
		}
	}
}
