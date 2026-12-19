using System.ComponentModel;
using System.Globalization;

namespace Steverzag.PropertySelectors.Serialization
{
	internal sealed class PropertySelectorTypeConverter : TypeConverter
	{
		private readonly Type _type;

		public PropertySelectorTypeConverter() : this(typeof(PropertySelector)) { }

		// TypeDescriptor passes the type it was asked about when the converter has this constructor.
		public PropertySelectorTypeConverter(Type type) => _type = type;

		public override bool CanConvertFrom(ITypeDescriptorContext? context, Type sourceType)
			=> sourceType == typeof(string) || base.CanConvertFrom(context, sourceType);

		public override bool CanConvertTo(ITypeDescriptorContext? context, Type? destinationType)
			=> destinationType == typeof(string) || base.CanConvertTo(context, destinationType);

		public override object? ConvertFrom(ITypeDescriptorContext? context, CultureInfo? culture, object value)
		{
			if (value is not string text)
				return base.ConvertFrom(context, culture, value);

			if (_type != typeof(PropertySelector))
				throw PropertySelectorBinding.GenericFormNotBound(_type);

			return PropertySelectorBinding.Parse(text);
		}

		public override object? ConvertTo(ITypeDescriptorContext? context, CultureInfo? culture, object? value, Type destinationType)
			=> destinationType == typeof(string) && value is PropertySelector selector
				? selector.ToString()
				: base.ConvertTo(context, culture, value, destinationType);
	}
}
