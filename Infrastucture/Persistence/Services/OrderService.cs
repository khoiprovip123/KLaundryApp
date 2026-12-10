// Implementation persistence (EF) cho interface I*Service khai báo ở Domain.Service.
using Domain.Entity;
using Domain.Interfaces;
using Domain.Service;
using LHK.Share.Exceptions;
using Infrastucture.Data;
using Infrastucture.Interfaces;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace Infrastucture.Persistence.Services
{
    public class OrderService : BaseService<Order>, IOrderService
    {
        public OrderService(
            IAsyncRepository<Order> repository,
            IWorkContext workContext,
            IDbContextProvider<LaundryDbContext> dbContextProvider)
            : base(repository, workContext, dbContextProvider)
        {
        }

        public async Task<Order?> GetWithDetailsAsync(Guid id, CancellationToken cancellationToken = default)
        {
            return await SearchQuery(x => x.Id == id)
                .Include(x => x.OrderItems).ThenInclude(x => x.Service)
                .Include(x => x.PaymentOrders)
                .FirstOrDefaultAsync(cancellationToken);
        }

        public override Task UpdateAsync(IEnumerable<Order> entities)
        {
            if (entities.Any(x => x.Residual < 0))
            {
                var wrongOrders = entities.Where(x => x.Residual < 0).ToList();
                throw new UserFriendlyException(
                    "Số tiền còn lại của phiếu không được phép âm, vui lòng kiểm tra lại số tiền thanh toán. "
                    + string.Join(", ", wrongOrders.Select(x => x.Code)));
            }

            return base.UpdateAsync(entities);
        }
    }
}
