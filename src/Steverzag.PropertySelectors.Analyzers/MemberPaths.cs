using Microsoft.CodeAnalysis;

namespace Steverzag.PropertySelectors.Analyzers
{
	/// <summary>
	/// Resolves the member paths at the start of a pipe chain against Roslyn symbols, following the library's lookup
	/// (<c>GetPropertyType</c> in <c>TypesExtensions.cs</c>): public instance properties without parameters, matched by
	/// exact name, on the type and its base types (an interface and the interfaces it inherits); a name not found on a
	/// collection is looked up on its element; a <see cref="Nullable{T}"/> is looked through.
	/// </summary>
	/// <remarks>
	/// It stops, reporting nothing more, at the first part it can't follow: a function, a literal, a name or element
	/// reference, a type parameter, or a collection whose element type isn't clear.
	/// </remarks>
	internal sealed class MemberPaths
	{
		private static readonly SymbolDisplayFormat TypeFormat = SymbolDisplayFormat.MinimallyQualifiedFormat
			.RemoveMiscellaneousOptions(SymbolDisplayMiscellaneousOptions.IncludeNullableReferenceTypeModifier);

		private readonly INamedTypeSymbol _enumerableOfT;

		internal MemberPaths(Compilation compilation)
		{
			_enumerableOfT = compilation.GetSpecialType(SpecialType.System_Collections_Generic_IEnumerable_T);
		}

		/// <summary>The first unknown property in the leading member paths of <paramref name="parts"/>, or <see langword="null"/>.</summary>
		internal TextProblem? FindUnknownProperty(ITypeSymbol root, IReadOnlyList<TextPart> parts)
		{
			ITypeSymbol? current = root;
			foreach (var part in parts)
			{
				if (current is null || !IsFollowable(current) || !SelectorText.IsMemberPath(part.Text))
					return null;

				current = ResolvePath(current, part, out var problem);
				if (problem is not null)
					return problem;
			}

			return null;
		}

		private ITypeSymbol? ResolvePath(ITypeSymbol root, TextPart part, out TextProblem? problem)
		{
			problem = null;
			var current = root;
			var projected = false;
			var segmentStart = 0;

			foreach (var segment in part.Text.Split('.'))
			{
				var escaped = segment[0] == '@';
				var name = escaped ? segment.Substring(1) : segment;
				var offset = segmentStart + (escaped ? 1 : 0);
				segmentStart += segment.Length + 1;

				var property = offset == 0 ? FindProperty(current, name) : null;

				if (property is null)
				{
					switch (ElementType(current, out var element))
					{
						case Element.Ambiguous:
							return null;
						case Element.Found:
							projected = true;
							current = element!;
							break;
					}
				}

				if (!IsFollowable(current))
					return null;

				property ??= FindProperty(current, name);
				var owner = current;

				if (property is null && NullableUnderlying(current) is { } underlying)
				{
					property = FindProperty(underlying, name);
					owner = underlying;
				}

				if (property is null)
				{
					problem = new TextProblem(NotFoundMessage(name, owner), part.Offset + offset, name.Length);
					return null;
				}

				current = property.Type;
				if (!IsFollowable(current))
					return null;
			}

			if (!projected)
				return current;

			switch (ElementType(current, out var finalElement))
			{
				case Element.Ambiguous:
					return null;
				case Element.Found:
					current = finalElement!;
					break;
			}

			return _enumerableOfT.Construct(current);
		}

		private static string NotFoundMessage(string name, ITypeSymbol type)
		{
			var differentlyCased = Properties(type)
				.Select(property => property.Name)
				.FirstOrDefault(other => other != name && string.Equals(other, name, StringComparison.OrdinalIgnoreCase));

			var hint = differentlyCased is not null ? $" Property names are case-sensitive: '{differentlyCased}'."
				: BuiltInFunctions.Contains(name) ? $" To call the function, write '{name}()'."
				: string.Empty;

			return $"Property '{name}' was not found on type '{type.ToDisplayString(TypeFormat)}'.{hint}";
		}

		/// <summary>Types whose members are known here: not a type parameter, an error type or <c>dynamic</c>.</summary>
		private static bool IsFollowable(ITypeSymbol type)
			=> type.TypeKind is not (TypeKind.TypeParameter or TypeKind.Error or TypeKind.Dynamic or TypeKind.Unknown or TypeKind.Pointer or TypeKind.FunctionPointer);

		private static IPropertySymbol? FindProperty(ITypeSymbol type, string name)
		{
			foreach (var declaring in Hierarchy(type))
			{
				foreach (var member in declaring.GetMembers(name))
				{
					if (IsSelectable(member))
						return (IPropertySymbol)member;
				}
			}

			return null;
		}

		private static IEnumerable<IPropertySymbol> Properties(ITypeSymbol type)
			=> Hierarchy(type).SelectMany(declaring => declaring.GetMembers()).Where(IsSelectable).Cast<IPropertySymbol>();

		private static bool IsSelectable(ISymbol member)
			=> member is IPropertySymbol { IsStatic: false, IsIndexer: false, Parameters.Length: 0, DeclaredAccessibility: Accessibility.Public };

		private static IEnumerable<ITypeSymbol> Hierarchy(ITypeSymbol type)
		{
			if (type.TypeKind == TypeKind.Interface)
			{
				yield return type;
				foreach (var inherited in type.AllInterfaces)
					yield return inherited;
				yield break;
			}

			for (var current = type; current is not null; current = current.BaseType)
				yield return current;
		}

		private static ITypeSymbol? NullableUnderlying(ITypeSymbol type)
			=> type is INamedTypeSymbol { OriginalDefinition.SpecialType: SpecialType.System_Nullable_T } nullable
				? nullable.TypeArguments[0]
				: null;

		private enum Element
		{
			None,
			Found,
			Ambiguous,
		}

		/// <summary>
		/// The element type the library uses for a collection (<c>TryGetEnumerableElementType</c>): none for
		/// <see cref="string"/>; an array's element; the argument of <c>IEnumerable&lt;T&gt;</c> itself or of the one the
		/// type implements. A type implementing it more than once is ambiguous here, as reflection doesn't fix the order.
		/// </summary>
		private Element ElementType(ITypeSymbol type, out ITypeSymbol? element)
		{
			element = null;
			if (type.SpecialType == SpecialType.System_String)
				return Element.None;

			if (type is IArrayTypeSymbol array)
			{
				element = array.ElementType;
				return Element.Found;
			}

			if (type is INamedTypeSymbol named && SymbolEqualityComparer.Default.Equals(named.OriginalDefinition, _enumerableOfT))
			{
				element = named.TypeArguments[0];
				return Element.Found;
			}

			var implemented = type.AllInterfaces
				.Where(candidate => SymbolEqualityComparer.Default.Equals(candidate.OriginalDefinition, _enumerableOfT))
				.ToList();

			if (implemented.Count == 0)
				return type.TypeKind == TypeKind.TypeParameter ? Element.Ambiguous : Element.None;

			if (implemented.Count > 1)
				return Element.Ambiguous;

			element = implemented[0].TypeArguments[0];
			return Element.Found;
		}
	}
}
