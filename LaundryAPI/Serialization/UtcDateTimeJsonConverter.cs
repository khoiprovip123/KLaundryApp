using System;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace LaundryAPI.Serialization;

/// <summary>
/// Npgsql 6+ chỉ nhận DateTime Kind=Utc cho cột timestamptz.
/// FE gửi ISO có offset (vd. "2026-12-03T10:00:00+07:00") → System.Text.Json trả Kind=Local
/// → ghi DB 500. Converter này chuẩn hoá mọi DateTime trong JSON body về UTC ngay tại boundary:
/// - Utc        : giữ nguyên
/// - Local      : ToUniversalTime() (đổi đúng instant)
/// - Unspecified: coi là UTC (date-only "yyyy-MM-dd" / query kiểu date)
/// </summary>
public sealed class UtcDateTimeJsonConverter : JsonConverter<DateTime>
{
    public override DateTime Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        var value = reader.GetDateTime();
        return value.Kind switch
        {
            DateTimeKind.Utc => value,
            DateTimeKind.Local => value.ToUniversalTime(),
            _ => DateTime.SpecifyKind(value, DateTimeKind.Utc)
        };
    }

    public override void Write(Utf8JsonWriter writer, DateTime value, JsonSerializerOptions options)
        => writer.WriteStringValue(value.Kind == DateTimeKind.Utc ? value : value.ToUniversalTime());
}
