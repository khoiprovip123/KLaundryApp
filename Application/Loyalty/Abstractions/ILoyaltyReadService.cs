using Application.DTOs;
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace Application.Loyalty.Abstractions
{
    /// <summary>Read-side loyalty của khách hàng.</summary>
    public interface ILoyaltyReadService
    {
        Task<CustomerLoyaltyDto?> GetCustomerLoyaltyAsync(Guid partnerId, CancellationToken cancellationToken);
        Task<LoyaltyProgramDto?> GetProgramAsync(CancellationToken cancellationToken);
        Task<PagedResult<LoyaltyTransactionDto>> GetTransactionsAsync(Guid partnerId, int limit, int offset, CancellationToken cancellationToken);
    }
}
