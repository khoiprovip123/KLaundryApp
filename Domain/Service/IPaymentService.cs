using Domain.Service;
using Domain.Entity;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Domain.Service
{
    public interface IPaymentService : IBaseService<Payment>
    {
        Task DeletePaymentAsync(Guid paymentId, CancellationToken cancellationToken = default);
    }
}

