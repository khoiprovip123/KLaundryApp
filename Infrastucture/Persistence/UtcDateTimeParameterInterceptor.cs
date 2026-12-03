using System;
using System.Data.Common;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace Infrastucture.Persistence;

/// <summary>
/// Npgsql 6+ chỉ nhận <see cref="DateTimeKind.Utc"/> cho cột 'timestamp with time zone';
/// Unspecified (vd. DateTime model-bound từ query string, DateTime.MinValue, DateTime.Parse) → 500.
/// Chuẩn hoá MỌI DateTime parameter ngay trước khi lệnh chạy — một chỗ duy nhất, phủ cả
/// INSERT/UPDATE lẫn WHERE (entity, raw SQL, DbFunction). Semantics khớp UtcDateTimeJsonConverter:
/// Local → ToUniversalTime(), Unspecified → coi là UTC.
/// </summary>
public sealed class UtcDateTimeParameterInterceptor : DbCommandInterceptor
{
    public override InterceptionResult<DbDataReader> ReaderExecuting(
        DbCommand command, CommandEventData eventData, InterceptionResult<DbDataReader> result)
    {
        Normalize(command);
        return base.ReaderExecuting(command, eventData, result);
    }

    public override ValueTask<InterceptionResult<DbDataReader>> ReaderExecutingAsync(
        DbCommand command, CommandEventData eventData, InterceptionResult<DbDataReader> result,
        CancellationToken cancellationToken = default)
    {
        Normalize(command);
        return base.ReaderExecutingAsync(command, eventData, result, cancellationToken);
    }

    public override InterceptionResult<object> ScalarExecuting(
        DbCommand command, CommandEventData eventData, InterceptionResult<object> result)
    {
        Normalize(command);
        return base.ScalarExecuting(command, eventData, result);
    }

    public override ValueTask<InterceptionResult<object>> ScalarExecutingAsync(
        DbCommand command, CommandEventData eventData, InterceptionResult<object> result,
        CancellationToken cancellationToken = default)
    {
        Normalize(command);
        return base.ScalarExecutingAsync(command, eventData, result, cancellationToken);
    }

    public override InterceptionResult<int> NonQueryExecuting(
        DbCommand command, CommandEventData eventData, InterceptionResult<int> result)
    {
        Normalize(command);
        return base.NonQueryExecuting(command, eventData, result);
    }

    public override ValueTask<InterceptionResult<int>> NonQueryExecutingAsync(
        DbCommand command, CommandEventData eventData, InterceptionResult<int> result,
        CancellationToken cancellationToken = default)
    {
        Normalize(command);
        return base.NonQueryExecutingAsync(command, eventData, result, cancellationToken);
    }

    public static void Normalize(DbCommand command)
    {
        foreach (DbParameter parameter in command.Parameters)
        {
            if (parameter.Value is DateTime value && value.Kind != DateTimeKind.Utc)
                parameter.Value = Normalize(value);
        }
    }

    public static DateTime Normalize(DateTime value) => value.Kind switch
    {
        DateTimeKind.Utc => value,
        DateTimeKind.Local => value.ToUniversalTime(),
        _ => DateTime.SpecifyKind(value, DateTimeKind.Utc)
    };
}
