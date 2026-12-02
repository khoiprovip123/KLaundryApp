// Implementation persistence (EF) cho interface I*Service khai báo ở Domain.Service.
using Domain.Entity;
using Domain.Interfaces;
using Domain.Service;
using Infrastucture.Data;
using Infrastucture.Interfaces;

namespace Infrastucture.Persistence.Services
{
    public class PaymentOrderService : BaseService<PaymentOrder>, IPaymentOrderService
    {
        public PaymentOrderService(
            IAsyncRepository<PaymentOrder> repository,
            IWorkContext workContext,
            IDbContextProvider<LaundryDbContext> dbContextProvider)
            : base(repository, workContext, dbContextProvider)
        {
        }
    }
}
