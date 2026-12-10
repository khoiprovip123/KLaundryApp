using System;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Caching.Distributed;

namespace Infrastucture.Caching
{
    /// <summary>Khóa cache dùng chung giữa nơi đọc (auth) và nơi invalidate (write service).</summary>
    public static class CacheKeys
    {
        public const string CompanyActivePrefix = "cache:company:active:";
        public static string CompanyActive(Guid companyId) => CompanyActivePrefix + companyId;
    }

    /// <summary>Trạng thái company dùng cho auth check mỗi request — không cache entity (tracked).</summary>
    public sealed record CompanyActiveState(bool Active, DateTime? PeriodLockDate);

    /// <summary>
    /// Wrapper JSON cho IDistributedCache. Backend đăng ký ở Dependecies:
    /// Redis nếu có Redis:ConnectionString (multi-pod), không thì in-memory (1 pod). Code không đổi khi scale.
    /// </summary>
    public static class DistributedCacheExtensions
    {
        // ponytail: get-or-set không khoá — cold cache tốn thêm 1 DB query/pod, đủ tốt; thêm SemaphoreSlim khi thấy herd thật.
        public static async Task<T?> GetOrSetAsync<T>(
            this IDistributedCache cache,
            string key,
            Func<Task<T?>> factory,
            TimeSpan ttl,
            CancellationToken cancellationToken = default)
            where T : class
        {
            var bytes = await cache.GetAsync(key, cancellationToken);
            if (bytes is { Length: > 0 })
                return JsonSerializer.Deserialize<T>(bytes);

            var value = await factory();
            if (value != null)
            {
                await cache.SetAsync(
                    key,
                    JsonSerializer.SerializeToUtf8Bytes(value),
                    new DistributedCacheEntryOptions { AbsoluteExpirationRelativeToNow = ttl },
                    cancellationToken);
            }

            return value;
        }
    }
}
