// Implementation persistence (EF) cho interface I*Service khai báo ở Domain.Service.
using Domain.Service;
using Domain.Entity;
using Domain.Interfaces;
using Infrastucture.Data;
using Infrastucture.Interfaces;
using Microsoft.AspNetCore.Http;

namespace Infrastucture.Persistence.Services
{
    public class ServiceService : BaseService<Domain.Entity.Service>, IServiceService
    {
        public ServiceService(IAsyncRepository<Domain.Entity.Service> repository, IWorkContext workContext, IDbContextProvider<LaundryDbContext> dbContextProvider) 
            : base(repository, workContext, dbContextProvider)
        {
        }
    }
}

