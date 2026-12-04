using Application.DTOs;
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace Application.Promotions.Abstractions
{
    public interface IPromotionReadService
    {
        Task<PagedResult<PromotionDto>> GetPromotionsAsync(int limit, int offset, string? status, string? search, CancellationToken cancellationToken);
        Task<PromotionDto?> GetPromotionByIdAsync(Guid id, CancellationToken cancellationToken);

        /// <summary>Reward/voucher khả dụng của khách (chưa dùng, còn hạn).</summary>
        Task<List<CustomerRewardDto>> GetAvailableRewardsAsync(Guid partnerId, CancellationToken cancellationToken);

        /// <summary>Toàn bộ reward của khách + trạng thái.</summary>
        Task<List<CustomerRewardDto>> GetCustomerRewardsAsync(Guid partnerId, CancellationToken cancellationToken);

        /// <summary>Lịch sử redeem reward của cửa hàng (filter theo khách/đơn tùy chọn).</summary>
        Task<PagedResult<RewardRedemptionDto>> GetRedemptionsAsync(int limit, int offset, Guid? partnerId, Guid? orderId, CancellationToken cancellationToken);

        /// <summary>Tiến trình tích lũy của khách trong các chương trình milestone đang active.</summary>
        Task<List<PromotionProgressDto>> GetCustomerProgressAsync(Guid partnerId, CancellationToken cancellationToken);

        /// <summary>Ưu đãi (voucher khách + promotion tức thời) có thể áp lên đơn, kèm số tiền giảm đã tính.</summary>
        Task<List<ApplicableOfferDto>> GetApplicableOffersAsync(Guid orderId, CancellationToken cancellationToken);

        /// <summary>Tiến độ tích lũy của tất cả khách hàng đối với một chương trình milestone.</summary>
        Task<List<PromotionCustomerProgressDto>> GetPromotionCustomerProgressAsync(Guid promotionId, CancellationToken cancellationToken);
    }
}
