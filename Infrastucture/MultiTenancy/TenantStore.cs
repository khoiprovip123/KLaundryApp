using Infrastucture.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Infrastucture.MultiTenancy
{
    /// <summary>
    /// Tải thông tin tenant từ Shared DB dựa theo identifier (id hoặc hostname).
    /// </summary>
    public class TenantStore
    {
        private readonly AppTenantDbContext _sharedDb;

        public TenantStore(AppTenantDbContext sharedDb)
        {
            _sharedDb = sharedDb;
        }

        /// <summary>
        /// Tìm tenant theo Id hoặc Hostname.
        /// Trả về null nếu không tìm thấy hoặc chưa được khởi tạo.
        /// </summary>
        public async Task<TenantEntity?> FindByIdentifierAsync(
            string identifier,
            CancellationToken cancellationToken = default)
        {
            return await _sharedDb.Tenants
                .AsNoTracking()
                .FirstOrDefaultAsync(
                    t => (t.Id == identifier || t.Hostname == identifier) && t.IsInitialized,
                    cancellationToken);
        }
    }
}
