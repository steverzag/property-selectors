using System.Reflection;

namespace Steverzag.PropertySelectors
{
	/// <summary>
	/// A member that a selector's text reads, from <see cref="SelectorExpressions.GetMemberReads{T}(PropertySelector{T})"/>.
	/// </summary>
	public sealed record SelectorMemberRead
	{
		internal SelectorMemberRead(string? path, PropertyInfo property)
		{
			Path = path;
			Property = property;
		}

		/// <summary>
		/// The member's path from the object the selector starts from, such as <c>Lines.Product.Price</c>. A collection's
		/// elements add nothing to it. It's <see langword="null"/> when the member is read from a value that isn't one place
		/// in that object, such as a caller-supplied name or an <c>If</c> that picks between two objects.
		/// </summary>
		public string? Path { get; }

		/// <summary>
		/// The member. One from <see cref="SelectorMembers"/> is a read-only property declared on its row type, as the rules of
		/// a <see cref="SelectorPolicy"/> see it.
		/// </summary>
		public PropertyInfo Property { get; }

		/// <summary>Returns <see cref="Path"/>, or the declaring type and the member's name when there is no path.</summary>
		public override string ToString() => Path ?? $"{Metadata.TypeDisplay.Name(Property.DeclaringType!)}.{Property.Name}";
	}
}
