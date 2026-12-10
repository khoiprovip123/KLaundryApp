using Infrastucture.Caching;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace KLaundryApp.Tests
{
    // Backend in-memory (AddDistributedMemoryCache) — cùng interface IDistributedCache như khi swap Redis.
    public class CacheTests
    {
        private static IDistributedCache NewCache() =>
            new ServiceCollection().AddDistributedMemoryCache().BuildServiceProvider().GetRequiredService<IDistributedCache>();

        [Fact]
        public async Task GetOrSetAsync_TrongTTL_FactoryChayMotLan()
        {
            var cache = NewCache();
            var calls = 0;
            Task<CompanyActiveState?> Factory(bool active) => Task.FromResult<CompanyActiveState?>(new CompanyActiveState(active, null));

            var first = await cache.GetOrSetAsync("k", () => { calls++; return Factory(true); }, TimeSpan.FromMinutes(1));
            var second = await cache.GetOrSetAsync("k", () => { calls++; return Factory(false); }, TimeSpan.FromMinutes(1));

            Assert.True(first!.Active);
            Assert.Equal(1, calls);          // lần 2 đọc cache, không gọi factory
            Assert.True(second!.Active);     // giá trị cache giữ nguyên
        }

        [Fact]
        public async Task Remove_DungKey_FactoryChayLai()
        {
            var cache = NewCache();
            var id = Guid.NewGuid();
            var calls = 0;
            Task<CompanyActiveState?> Factory(bool active) => Task.FromResult<CompanyActiveState?>(new CompanyActiveState(active, null));

            await cache.GetOrSetAsync(CacheKeys.CompanyActive(id), () => { calls++; return Factory(true); }, TimeSpan.FromMinutes(1));
            await cache.RemoveAsync(CacheKeys.CompanyActive(id));
            var state = await cache.GetOrSetAsync(CacheKeys.CompanyActive(id), () => { calls++; return Factory(false); }, TimeSpan.FromMinutes(1));

            Assert.Equal(2, calls);         // xoá rồi thì phải load lại
            Assert.False(state!.Active);    // nhận giá trị mới
        }
    }
}
