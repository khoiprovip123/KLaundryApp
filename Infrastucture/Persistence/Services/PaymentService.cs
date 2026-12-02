// Implementation persistence (EF) cho interface I*Service khai báo ở Domain.Service.
using Domain.Service;
using Domain.Entity;
using Domain.Interfaces;
using Infrastucture.Data;
using Infrastucture.Interfaces;

namespace Infrastucture.Persistence.Services
{
    public class PaymentService : BaseService<Payment>, IPaymentService
    {
        public PaymentService(
            IAsyncRepository<Payment> repository,
            IWorkContext workContext,
            IDbContextProvider<LaundryDbContext> dbContextProvider)
            : base(repository, workContext, dbContextProvider)
        {
        }
    }
}
