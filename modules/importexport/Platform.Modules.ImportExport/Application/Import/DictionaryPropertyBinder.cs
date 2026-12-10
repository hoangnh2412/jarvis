using System.Collections.Concurrent;
using System.Globalization;
using System.Reflection;

namespace Platform.Modules.ImportExport.Application.Import;

/// <summary>
/// Bind dictionary row → property public của object theo tên (whitelist).
/// Chỉ scalar hỗ trợ; bỏ qua key ngoài whitelist / property không set được.
/// </summary>
public static class DictionaryPropertyBinder
{
    private static readonly ConcurrentDictionary<Type, PropertyInfo[]> WritableCache = new();

    public static void Bind<T>(
        T target,
        IReadOnlyDictionary<string, object?> values,
        IReadOnlySet<string> whitelist)
        where T : class
    {
        ArgumentNullException.ThrowIfNull(target);
        ArgumentNullException.ThrowIfNull(values);
        ArgumentNullException.ThrowIfNull(whitelist);

        var properties = WritableCache.GetOrAdd(
            typeof(T),
            static type => type
                .GetProperties(BindingFlags.Public | BindingFlags.Instance)
                .Where(p => p.CanWrite && p.GetIndexParameters().Length == 0)
                .ToArray());

        foreach (var property in properties)
        {
            if (!whitelist.Contains(property.Name))
                continue;

            if (!TryGetValue(values, property.Name, out var raw))
                continue;

            if (raw is null)
            {
                if (IsNullable(property.PropertyType))
                    property.SetValue(target, null);
                continue;
            }

            var converted = ConvertValue(raw, property.PropertyType, property.Name);
            property.SetValue(target, converted);
        }
    }

    private static bool TryGetValue(
        IReadOnlyDictionary<string, object?> values,
        string name,
        out object? value)
    {
        if (values.TryGetValue(name, out value))
            return true;

        foreach (var pair in values)
        {
            if (pair.Key.Equals(name, StringComparison.OrdinalIgnoreCase))
            {
                value = pair.Value;
                return true;
            }
        }

        value = null;
        return false;
    }

    private static object? ConvertValue(object raw, Type propertyType, string propertyName)
    {
        var targetType = Nullable.GetUnderlyingType(propertyType) ?? propertyType;

        if (targetType.IsInstanceOfType(raw))
            return raw;

        if (raw is string s && targetType == typeof(string))
            return s;

        try
        {
            if (targetType == typeof(string))
                return Convert.ToString(raw, CultureInfo.InvariantCulture);

            if (targetType == typeof(bool))
            {
                if (raw is bool b) return b;
                if (raw is string bs) return bool.Parse(bs);
                return Convert.ToBoolean(raw, CultureInfo.InvariantCulture);
            }

            if (targetType == typeof(int))
                return Convert.ToInt32(raw, CultureInfo.InvariantCulture);

            if (targetType == typeof(long))
                return Convert.ToInt64(raw, CultureInfo.InvariantCulture);

            if (targetType == typeof(decimal))
                return Convert.ToDecimal(raw, CultureInfo.InvariantCulture);

            if (targetType == typeof(double))
                return Convert.ToDouble(raw, CultureInfo.InvariantCulture);

            if (targetType == typeof(float))
                return Convert.ToSingle(raw, CultureInfo.InvariantCulture);

            if (targetType == typeof(Guid))
            {
                if (raw is Guid g) return g;
                return Guid.Parse(Convert.ToString(raw, CultureInfo.InvariantCulture)!);
            }

            if (targetType == typeof(DateTime))
            {
                if (raw is DateTime dt) return dt;
                return DateTime.Parse(Convert.ToString(raw, CultureInfo.InvariantCulture)!, CultureInfo.InvariantCulture);
            }

            if (targetType == typeof(DateTimeOffset))
            {
                if (raw is DateTimeOffset dto) return dto;
                return DateTimeOffset.Parse(Convert.ToString(raw, CultureInfo.InvariantCulture)!, CultureInfo.InvariantCulture);
            }

            if (targetType.IsEnum)
            {
                if (raw is string es) return Enum.Parse(targetType, es, ignoreCase: true);
                return Enum.ToObject(targetType, raw);
            }

            return Convert.ChangeType(raw, targetType, CultureInfo.InvariantCulture);
        }
        catch (Exception ex)
        {
            throw new InvalidOperationException(
                $"Cannot bind field '{propertyName}' value '{raw}' to {targetType.Name}.", ex);
        }
    }

    private static bool IsNullable(Type type) =>
        !type.IsValueType || Nullable.GetUnderlyingType(type) is not null;
}
