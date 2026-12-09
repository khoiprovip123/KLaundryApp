// Implementation persistence (EF) cho interface IServiceCategoryService khai báo ở Domain.Service.
using Domain.Service;
using Domain.Entity;
using Domain.Interfaces;
using Infrastucture.Data;
using Infrastucture.Interfaces;
using Microsoft.AspNetCore.Http;

namespace Infrastucture.Persistence.Services
{
    public class ServiceCategoryService : BaseService<ServiceCategory>, IServiceCategoryService
    {
        public ServiceCategoryService(IAsyncRepository<ServiceCategory> repository, IWorkContext workContext, IDbContextProvider<LaundryDbContext> dbContextProvider)
            : base(repository, workContext, dbContextProvider)
        {
        }
    }
}
