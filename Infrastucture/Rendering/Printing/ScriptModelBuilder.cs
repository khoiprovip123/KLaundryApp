using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using Scriban.Runtime;

namespace Infrastucture.Rendering.Printing;

/// <summary>
/// Chuyển Print DTO (PascalCase) sang ScriptObject với key camelCase để template dùng
/// cố định: o.company.name, o.invoice.totalAmount... Không expose method/service nào khác.
/// </summary>
public static class ScriptModelBuilder
{
    public static ScriptObject Build(object model)
    {
        var result = ToScriptObject(model);
        return result as ScriptObject ?? new ScriptObject();
    }

    private static object? ToScriptValue(object? value)
    {
        if (value == null)
            return null;

        var type = value.GetType();

        if (value is string || type.IsPrimitive || value is decimal || value is DateTime
            || value is DateTimeOffset || value is Guid || type.IsEnum)
        {
            return value is decimal d ? d : value;
        }

        if (value is IDictionary dictionary)
        {
            var obj = new ScriptObject();
            foreach (DictionaryEntry entry in dictionary)
                obj[ToCamel(entry.Key?.ToString() ?? string.Empty)] = ToScriptValue(entry.Value);
            return obj;
        }

        if (value is IEnumerable enumerable)
        {
            var array = new ScriptArray();
            foreach (var item in enumerable)
                array.Add(ToScriptValue(item));
            return array;
        }

        return ToScriptObject(value);
    }

    private static ScriptObject ToScriptObject(object value)
    {
        var obj = new ScriptObject();
        foreach (var property in value.GetType().GetProperties())
        {
            if (property.GetIndexParameters().Length > 0 || !property.CanRead)
                continue;
            obj[ToCamel(property.Name)] = ToScriptValue(property.GetValue(value));
        }
        return obj;
    }

    private static string ToCamel(string name)
    {
        if (string.IsNullOrEmpty(name))
            return name;
        return char.ToLowerInvariant(name[0]) + name.Substring(1);
    }
}

/// <summary>Hàm định dạng an toàn được đăng ký cho Scriban (không truy cập fs/network/service).</summary>
public static class PrintFunctions
{
    private static readonly CultureInfo ViCulture = CultureInfo.GetCultureInfo("vi-VN");

    public static string Money(decimal value) => value.ToString("N0", ViCulture) + " ₫";

    public static string Date(DateTime value, string format) => value.ToString(format, ViCulture);

    public static string Upper(string? value) => value?.ToUpperInvariant() ?? string.Empty;
}
