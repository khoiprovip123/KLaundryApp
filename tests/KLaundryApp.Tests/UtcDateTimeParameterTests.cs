using Infrastucture.Persistence;
using Npgsql;
using Xunit;

namespace KLaundryApp.Tests;

/// <summary>Chuẩn hoá DateTime parameter: mọi kind → Utc, không đổi instant.</summary>
public class UtcDateTimeParameterTests
{
    [Fact]
    public void Normalize_HandlesAllKinds()
    {
        var utc = new DateTime(2026, 1, 2, 3, 4, 5, DateTimeKind.Utc);
        Assert.Equal(utc, UtcDateTimeParameterInterceptor.Normalize(utc));

        var local = new DateTime(2026, 1, 2, 3, 4, 5, DateTimeKind.Local);
        var fromLocal = UtcDateTimeParameterInterceptor.Normalize(local);
        Assert.Equal(DateTimeKind.Utc, fromLocal.Kind);
        Assert.Equal(local.ToUniversalTime(), fromLocal);

        var unspecified = new DateTime(2026, 1, 2, 3, 4, 5, DateTimeKind.Unspecified);
        var fromUnspecified = UtcDateTimeParameterInterceptor.Normalize(unspecified);
        Assert.Equal(DateTimeKind.Utc, fromUnspecified.Kind);
        Assert.Equal(unspecified.Ticks, fromUnspecified.Ticks);
    }

    [Fact]
    public void NormalizeCommand_RewritesOnlyDateTimeParameters()
    {
        using var command = new NpgsqlCommand();
        var dateParam = command.Parameters.Add(
            new NpgsqlParameter("date", new DateTime(2026, 1, 2, 3, 4, 5, DateTimeKind.Unspecified)));
        var textParam = command.Parameters.Add(new NpgsqlParameter("text", "x"));

        UtcDateTimeParameterInterceptor.Normalize(command);

        Assert.Equal(DateTimeKind.Utc, ((DateTime)dateParam.Value!).Kind);
        Assert.Equal("x", textParam.Value);
    }
}
