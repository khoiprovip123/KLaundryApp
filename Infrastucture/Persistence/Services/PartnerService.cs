// Implementation persistence (EF) cho interface I*Service khai báo ở Domain.Service.
using Domain.Entity;
using Domain.Interfaces;
using Domain.Service;
using Infrastucture.Data;
using Infrastucture.Interfaces;

namespace Infrastucture.Persistence.Services
{
    public class PartnerService : BaseService<Partner>, IPartnerService
    {
        public PartnerService(
            IAsyncRepository<Partner> repository,
            IWorkContext workContext,
            IDbContextProvider<LaundryDbContext> dbContextProvider)
            : base(repository, workContext, dbContextProvider)
        {
        }
    }
}
