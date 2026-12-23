using System.Globalization;
using System.Text.RegularExpressions;

namespace Steverzag.PropertySelectors.Analyzers
{
	/// <summary>A problem in selector text: a message and where it is, as an offset and a length in the text.</summary>
	internal readonly struct TextProblem
	{
		internal TextProblem(string message, int offset, int length)
		{
			Message = message;
			Offset = offset;
			Length = length;
		}

		internal string Message { get; }
		internal int Offset { get; }
		internal int Length { get; }
	}

	/// <summary>One part of a pipe chain, trimmed, with its offset in the whole text.</summary>
	internal readonly struct TextPart
	{
		internal TextPart(string text, int offset)
		{
			Text = text;
			Offset = offset;
		}

		internal string Text { get; }
		internal int Offset { get; }
	}

	/// <summary>
	/// Reads selector text the way the library's first pass does (<c>AnalyzePropertySelector</c> in
	/// <c>PropertySelectorExtensionsInternal.cs</c>), without types. It reports only what the library rejects whatever the
	/// root type, policy or registered functions are, so an error here is an error at run time too.
	/// </summary>
	internal sealed class SelectorText
	{
		private static readonly Regex NumberLiteral = new(@"^-?\d+(\.\d+)?([eE][+-]?\d+)?[lLmM]?$", RegexOptions.CultureInvariant);

		private SelectorText(TextProblem? syntaxError, bool isArithmetic, List<TextPart> parts, List<TextPart> functionCalls)
		{
			SyntaxError = syntaxError;
			IsArithmetic = isArithmetic;
			Parts = parts;
			FunctionCalls = functionCalls;
		}

		/// <summary>A syntax error the library reports for this text, or <see langword="null"/>.</summary>
		internal TextProblem? SyntaxError { get; }

		/// <summary>Whether the text is an arithmetic or condition expression rather than a plain pipe chain.</summary>
		internal bool IsArithmetic { get; }

		/// <summary>The parts of a plain pipe chain; empty for arithmetic text or after a syntax error.</summary>
		internal IReadOnlyList<TextPart> Parts { get; }

		/// <summary>Every <c>Name(</c> outside a quoted string, at any depth: the function name and its offset.</summary>
		internal IReadOnlyList<TextPart> FunctionCalls { get; }

		internal static SelectorText Read(string text)
		{
			var functionCalls = FindFunctionCalls(text);

			var lexical = CheckQuotesAndParentheses(text);
			if (lexical is not null)
				return new SelectorText(lexical, false, new List<TextPart>(), functionCalls);

			var parts = new List<TextPart>();
			var problem = SplitParts(text, parts, out var isArithmetic);
			if (problem is not null || isArithmetic)
				parts.Clear();

			return new SelectorText(problem, isArithmetic, parts, functionCalls);
		}

		/// <summary>
		/// Strings and parentheses, over the whole text: no valid selector, plain or arithmetic, has an unclosed string or
		/// unbalanced parentheses outside strings. Messages are the library's.
		/// </summary>
		private static TextProblem? CheckQuotesAndParentheses(string text)
		{
			var open = new Stack<int>();
			for (var i = 0; i < text.Length; i++)
			{
				var c = text[i];
				if (c == '"')
				{
					var end = EndOfQuotedLiteral(text, i);
					if (end < 0)
						return new TextProblem("Unterminated string literal: a '\"' is never closed.", i, text.Length - i);
					i = end;
					continue;
				}

				if (c == '(')
				{
					open.Push(i);
				}
				else if (c == ')')
				{
					if (open.Count == 0)
						return new TextProblem("Unbalanced parentheses: unexpected ')'.", i, 1);
					open.Pop();
				}
			}

			return open.Count == 0
				? null
				: new TextProblem($"Unbalanced parentheses: {open.Count} unclosed '('.", open.Peek(), 1);
		}

		/// <summary>
		/// The library's split of a pipe chain into parts, in the same order of checks, so the text is classified as
		/// arithmetic exactly when the library would. Reserved characters aren't reported here.
		/// </summary>
		private static TextProblem? SplitParts(string text, List<TextPart> parts, out bool isArithmetic)
		{
			isArithmetic = false;
			if (text.Length == 0)
				return null;

			if (NumberLiteral.IsMatch(text.Trim()))
			{
				parts.Add(Trimmed(text, 0, text.Length));
				return null;
			}

			var mayBeArithmetic = text.IndexOfAny(new[] { '+', '-', '*', '/', '%', '<', '>', '=', '!', '&' }) >= 0;
			var depth = 0;
			var partStart = 0;

			for (var i = 0; i < text.Length; i++)
			{
				var c = text[i];
				if (c == '"')
				{
					i = EndOfQuotedLiteral(text, i);
					continue;
				}

				if (c == '(')
				{
					depth++;
					continue;
				}
				if (c == ')')
				{
					depth--;
					continue;
				}
				if (depth > 0)
					continue;

				if (c is '+' or '-' && IsExponentSign(text, i))
					continue;

				if (mayBeArithmetic && c is '+' or '-' or '*' or '/' or '%' or '<' or '>' or '=' or '!' or '&')
				{
					isArithmetic = true;
					return null;
				}

				if (c == '|' && i + 1 < text.Length && text[i + 1] == '|')
				{
					isArithmetic = true;
					return null;
				}

				if (c == '|')
				{
					var part = Trimmed(text, partStart, i);
					if (part.Text.Length == 0)
						return EmptyPart(partStart);
					parts.Add(part);
					partStart = i + 1;
				}
			}

			var last = Trimmed(text, partStart, text.Length);
			if (last.Text.Length == 0)
				return EmptyPart(partStart);
			parts.Add(last);

			if (parts[0].Text[0] == '(')
			{
				isArithmetic = true;
				return null;
			}

			for (var p = 1; p < parts.Count; p++)
			{
				if (parts[p].Text[0] == '(')
					return new TextProblem("A group can only start a selector, not follow '|'.", parts[p].Offset, 1);
			}

			return null;
		}

		private static TextProblem EmptyPart(int offset)
			=> new("Empty part: '|' must sit between two parts.", offset, 1);

		/// <summary>
		/// Each identifier followed directly by <c>(</c>, outside quoted strings. An identifier that continues a member path
		/// (<c>.</c>), a caller-supplied name (<c>:</c>), an escape (<c>@</c>) or <c>$</c> isn't a function call.
		/// </summary>
		private static List<TextPart> FindFunctionCalls(string text)
		{
			var calls = new List<TextPart>();
			for (var i = 0; i < text.Length; i++)
			{
				var c = text[i];
				if (c == '"')
				{
					var end = EndOfQuotedLiteral(text, i);
					if (end < 0)
						break;
					i = end;
					continue;
				}

				if (!IsNameStart(c) || (i > 0 && (IsNamePart(text[i - 1]) || text[i - 1] is '.' or ':' or '@' or '$')))
					continue;

				var j = i + 1;
				while (j < text.Length && IsNamePart(text[j]))
					j++;

				if (j < text.Length && text[j] == '(')
					calls.Add(new TextPart(text.Substring(i, j - i), i));

				i = j - 1;
			}

			return calls;
		}

		/// <summary>A part that is a plain member path: names separated by <c>.</c>, each optionally escaped with <c>@</c>.</summary>
		internal static bool IsMemberPath(string part)
		{
			if (string.Equals(part, "true", StringComparison.OrdinalIgnoreCase)
				|| string.Equals(part, "false", StringComparison.OrdinalIgnoreCase)
				|| string.Equals(part, "null", StringComparison.OrdinalIgnoreCase))
				return false;

			foreach (var segment in part.Split('.'))
			{
				var name = segment.Length > 0 && segment[0] == '@' ? segment.Substring(1) : segment;
				if (!IsIdentifier(name))
					return false;
			}

			return true;
		}

		internal static bool IsIdentifier(string text)
		{
			if (text.Length == 0 || !IsNameStart(text[0]))
				return false;

			for (var i = 1; i < text.Length; i++)
			{
				if (!IsNamePart(text[i]))
					return false;
			}

			return true;
		}

		private static bool IsNameStart(char c) => char.IsLetter(c) || c == '_';

		private static bool IsNamePart(char c) => char.IsLetterOrDigit(c) || c == '_' || CharUnicodeInfo.GetUnicodeCategory(c) is
			UnicodeCategory.NonSpacingMark or UnicodeCategory.SpacingCombiningMark
			or UnicodeCategory.ConnectorPunctuation or UnicodeCategory.Format;

		private static bool IsExponentSign(string text, int sign)
		{
			if (sign < 2 || text[sign - 1] is not ('e' or 'E') || sign + 1 >= text.Length || !char.IsDigit(text[sign + 1]))
				return false;

			var start = sign - 1;
			while (start > 0 && (char.IsDigit(text[start - 1]) || text[start - 1] == '.'))
				start--;

			return start < sign - 1 && char.IsDigit(text[start])
				&& (start == 0 || !(char.IsLetterOrDigit(text[start - 1]) || text[start - 1] is '_' or '@' or '.'));
		}

		private static TextPart Trimmed(string text, int start, int end)
		{
			while (start < end && char.IsWhiteSpace(text[start]))
				start++;
			while (end > start && char.IsWhiteSpace(text[end - 1]))
				end--;

			return new TextPart(text.Substring(start, end - start), start);
		}

		/// <summary>The index of the closing quote of the string that opens at <paramref name="openingQuote"/>, or -1.</summary>
		private static int EndOfQuotedLiteral(string text, int openingQuote)
		{
			var index = openingQuote + 1;
			while (true)
			{
				var closing = text.IndexOf('"', index);
				if (closing == -1)
					return -1;

				if (closing + 1 < text.Length && text[closing + 1] == '"')
				{
					index = closing + 2;
					continue;
				}

				return closing;
			}
		}
	}
}
