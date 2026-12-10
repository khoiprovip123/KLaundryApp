// Implementation persistence (EF) cho interface I*Service khai báo ở Domain.Service.
using Domain.Service;
using Domain.Entity;
using Domain.Interfaces;
using Infrastucture.Caching;
using Infrastucture.Data;
using Infrastucture.Interfaces;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Caching.Distributed;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Infrastucture.Persistence.Services
{
    public class CompanyService : BaseService<Company>, ICompanyService
    {
        private readonly IDistributedCache _cache;

        public CompanyService(IAsyncRepository<Company> repository, IWorkContext workContext, IDbContextProvider<LaundryDbContext> dbContextProvider, IDistributedCache cache) : base(repository, workContext, dbContextProvider)
        {
            _cache = cache;
        }

        // Mọi write company (Update/Delete soft-delete) đều qua đây → xoá cache auth-check 1 chỗ,
        // cả khi đổi sang Redis multi-pod (các pod cùng thấy key bị xoá).
        public override async Task UpdateAsync(Company entity)
        {
            await base.UpdateAsync(entity);
            await _cache.RemoveAsync(CacheKeys.CompanyActive(entity.Id));
        }
    }
}
