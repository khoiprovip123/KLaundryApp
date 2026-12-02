// IMPLEMENTATION INFRASTRUCTURE — file vốn nằm ở Domain/Service, namespace giữ nguyên (Domain.Service) để không phải sửa using nơi gọi.
using Domain.Service;
using Domain.Entity;
using Domain.Interfaces;
using Infrastucture.Data;
using Infrastucture.Interfaces;
using Microsoft.AspNetCore.Http;

namespace Domain.Service
{
    public class ServiceService : BaseService<Domain.Entity.Service>, IServiceService
    {
        public ServiceService(IAsyncRepository<Domain.Entity.Service> repository, IHttpContextAccessor httpContextAccessor, IDbContextProvider<LaundryDbContext> dbContextProvider) 
            : base(repository, httpContextAccessor, dbContextProvider)
        {
        }
    }
}

