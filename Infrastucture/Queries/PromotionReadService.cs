using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Application.DTOs;
using Application.Promotions.Abstractions;
using Domain.Constants;
using Infrastucture.Data;
using Microsoft.EntityFrameworkCore;

namespace Infrastucture.Queries
{
    public class PromotionReadService : IPromotionReadService
    {
        private readonly LaundryDbContext _dbContext;

        public PromotionReadService(LaundryDbContext dbContext) => _dbContext = dbContext;

        public async Task<PagedResult<PromotionDto>> GetPromotionsAsync(int limit, int offset, string? status, string? search, CancellationToken cancellationToken)
        {
            var query = _dbContext.Promotions.AsNoTracking();
            if (!string.IsNullOrWhiteSpace(status) && status != "all")
                query = query.Where(p => p.Status == status);
            if (!string.IsNullOrWhiteSpace(search))
            {
                var keyword = search.Trim();
                query = query.Where(p => p.Name.Contains(keyword) || (p.Description != null && p.Description.Contains(keyword)));
            }

            var totalItems = await query.CountAsync(cancellationToken);
            var safeOffset = offset > 0 ? offset : 0;
            var safeLimit = limit > 0 ? limit : 20;

            var items = await query
                .OrderByDescending(p => p.DateCreated)
                .Skip(safeOffset).Take(safeLimit)
                .Select(p => ToDto(p))
                .ToListAsync(cancellationToken);

            return new PagedResult<PromotionDto>(totalItems, safeOffset, safeLimit) { Items = items };
        }

        public async Task<PromotionDto?> GetPromotionByIdAsync(Guid id, CancellationToken cancellationToken)
        {
            return await _dbContext.Promotions.AsNoTracking()
                .Where(p => p.Id == id)
                .Select(p => ToDto(p))
                .FirstOrDefaultAsync(cancellationToken);
        }

        public async Task<List<CustomerRewardDto>> GetAvailableRewardsAsync(Guid partnerId, CancellationToken cancellationToken)
        {
            var now = DateTime.UtcNow;
            return await _dbContext.CustomerRewards.AsNoTracking()
                .Where(r => r.PartnerId == partnerId
                            && r.Status == RewardStatus.Available
                            && (r.ExpiresAt == null || r.ExpiresAt > now))
                .OrderByDescending(r => r.DateCreated)
                .Select(r => ToRewardDto(r))
                .ToListAsync(cancellationToken);
        }

        public async Task<List<CustomerRewardDto>> GetCustomerRewardsAsync(Guid partnerId, CancellationToken cancellationToken)
        {
            return await _dbContext.CustomerRewards.AsNoTracking()
                .Where(r => r.PartnerId == partnerId)
                .OrderByDescending(r => r.DateCreated)
                .Select(r => ToRewardDto(r))
                .ToListAsync(cancellationToken);
        }

        public async Task<PagedResult<RewardRedemptionDto>> GetRedemptionsAsync(int limit, int offset, Guid? partnerId, Guid? orderId, CancellationToken cancellationToken)
        {
            var query = _dbContext.RewardRedemptions.AsNoTracking();
            if (partnerId.HasValue) query = query.Where(x => x.CustomerReward.PartnerId == partnerId);
            if (orderId.HasValue) query = query.Where(x => x.OrderId == orderId);

            var totalItems = await query.CountAsync(cancellationToken);
            var safeOffset = offset > 0 ? offset : 0;
            var safeLimit = limit > 0 ? limit : 20;

            var items = await query
                .OrderByDescending(x => x.RedeemedAt)
                .Skip(safeOffset).Take(safeLimit)
                .Select(x => new RewardRedemptionDto
                {
                    Id = x.Id,
                    CustomerRewardId = x.CustomerRewardId,
                    RewardCode = x.CustomerReward.Code,
                    RewardType = x.CustomerReward.RewardType,
                    OrderId = x.OrderId,
                    OrderCode = x.Order.Code,
                    PartnerName = x.CustomerReward.Partner != null ? x.CustomerReward.Partner.Name : null,
                    DiscountAmount = x.DiscountAmount,
                    RedeemedAt = x.RedeemedAt,
                    RedeemedByName = x.RedeemedById != null ? _dbContext.Users
                        .Where(u => u.Id == x.RedeemedById)
                        .Select(u => u.UserName).FirstOrDefault() : null
                })
                .ToListAsync(cancellationToken);

            return new PagedResult<RewardRedemptionDto>(totalItems, safeOffset, safeLimit) { Items = items };
        }

        public async Task<List<PromotionProgressDto>> GetCustomerProgressAsync(Guid partnerId, CancellationToken cancellationToken)
        {
            // IsMilestone() là method C# — lọc status ở SQL rồi lọc milestone trong bộ nhớ
            // (EF không dịch được method call trong Where).
            var promotions = (await _dbContext.Promotions.AsNoTracking()
                    .Where(p => p.Status == PromotionStatus.Active)
                    .ToListAsync(cancellationToken))
                .Where(p => p.IsMilestone())
                .ToList();
            if (promotions.Count == 0) return new List<PromotionProgressDto>();

            var delivered = await _dbContext.Orders.AsNoTracking()
                .Where(o => o.PartnerId == partnerId && o.Status == OrderStatus.Delivered)
                .Select(o => new { o.Id, o.NetTotal, o.DateCreated, ServiceIds = o.OrderItems.Select(i => i.ServiceId).ToList() })
                .ToListAsync(cancellationToken);

            var result = new List<PromotionProgressDto>();
            var now = DateTime.UtcNow;
            foreach (var promotion in promotions)
            {
                decimal current = 0, target = 0;
                switch (promotion.ConditionType)
                {
                    case PromotionConditionType.OrderCount:
                        current = promotion.ConditionServiceId.HasValue
                            ? delivered.Count(o => o.ServiceIds.Contains(promotion.ConditionServiceId.Value))
                            : delivered.Count;
                        target = promotion.ConditionCount ?? 1;
                        break;
                    case PromotionConditionType.ServiceUsage:
                        current = delivered.Count(o => o.ServiceIds.Contains(promotion.ConditionServiceId ?? Guid.Empty));
                        target = promotion.ConditionCount ?? 1;
                        break;
                    case PromotionConditionType.SpendAmount:
                        var periodStart = promotion.ConditionPeriodDays.HasValue
                            ? now.AddDays(-promotion.ConditionPeriodDays.Value)
                            : (DateTime?)null;
                        current = delivered
                            .Where(o => periodStart == null || o.DateCreated >= periodStart)
                            .Sum(o => o.NetTotal);
                        target = promotion.ConditionAmount ?? 1;
                        break;
                    default:
                        continue; // birthday không có "tiến trình" số học
                }

                result.Add(new PromotionProgressDto
                {
                    PromotionId = promotion.Id,
                    PromotionName = promotion.Name,
                    ConditionType = promotion.ConditionType,
                    CurrentValue = current,
                    TargetValue = target,
                    DescriptionText = promotion.Description
                });
            }
            return result;
        }

        public async Task<List<ApplicableOfferDto>> GetApplicableOffersAsync(Guid orderId, CancellationToken cancellationToken)
        {
            var now = DateTime.UtcNow;
            var order = await _dbContext.Orders.AsNoTracking()
                .Include(o => o.OrderItems)
                .FirstOrDefaultAsync(o => o.Id == orderId, cancellationToken);
            if (order == null)
                return new List<ApplicableOfferDto>();

            var offers = new List<ApplicableOfferDto>();

            // 1) Voucher/phần thưởng khách đang có (chưa dùng, còn hạn) — tính giảm theo đơn hiện tại.
            if (order.PartnerId.HasValue)
            {
                var rewards = await _dbContext.CustomerRewards.AsNoTracking()
                    .Include(r => r.FreeService)
                    .Include(r => r.Promotion)
                    .Where(r => r.PartnerId == order.PartnerId
                                && r.Status == RewardStatus.Available
                                && (r.ExpiresAt == null || r.ExpiresAt > now))
                    .ToListAsync(cancellationToken);

                foreach (var reward in rewards)
                {
                    var discount = Application.Promotions.OrderPromotionService.CalcRewardDiscount(reward, order);

                    // Luôn trả reward của khách kèm trạng thái áp dụng — nhân viên cần thấy
                    // "voucher có mà thanh toán không thấy" để không tưởng nó mất.
                    var applicable = discount > 0;
                    string? reason = null;
                    if (!applicable)
                    {
                        if (order.Residual <= 0)
                            reason = "Đơn đã thanh toán đủ / ưu đãi đã phủ hết";
                        else if (reward.RewardType == PromotionRewardType.FreeService && order.OrderItems?.Any(i => i.ServiceId == reward.FreeServiceId) != true)
                            reason = $"Đơn không có dịch vụ \"{reward.FreeService?.Name ?? "miễn phí"}\" để áp dụng";
                        else
                            reason = "Không áp dụng được cho đơn này";
                    }

                    offers.Add(new ApplicableOfferDto
                    {
                        Kind = "reward",
                        Id = reward.Id,
                        Name = reward.Promotion?.Name ?? reward.Note ?? "Voucher",
                        Code = reward.Code,
                        RewardType = reward.RewardType,
                        RewardValue = reward.RewardValue,
                        RewardMaxAmount = reward.RewardMaxAmount,
                        DiscountAmount = discount,
                        Applicable = applicable,
                        NotApplicableReason = reason,
                        ExpiresAt = reward.ExpiresAt,
                        Description = DescribeOffer(reward.RewardType, reward.RewardValue, reward.RewardMaxAmount, reward.FreeService?.Name)
                    });
                }
            }

            // 2) Promotion giảm giá tức thời đang áp dụng được cho đơn này (bỏ cái đã áp).
            var promotions = (await _dbContext.Promotions.AsNoTracking()
                    .Where(p => p.Status == PromotionStatus.Active)
                    .ToListAsync(cancellationToken))
                .Where(p => p.IsInstant() && p.IsCurrentlyActive(now))
                .ToList();

            if (promotions.Count > 0)
            {
                var appliedPromotionIds = await _dbContext.PromotionUsages.AsNoTracking()
                    .Where(u => u.OrderId == orderId && u.ReversedAt == null)
                    .Select(u => u.PromotionId)
                    .ToListAsync(cancellationToken);

                var hasAppliedPromotion = appliedPromotionIds.Count > 0;
                var totalWeight = order.OrderItems?.Where(i => i.WeightInKg.HasValue).Sum(i => (decimal)i.WeightInKg!.Value) ?? 0;
                var isNewCustomer = order.PartnerId.HasValue
                    && !await _dbContext.Orders.AsNoTracking().AnyAsync(o =>
                        o.PartnerId == order.PartnerId && o.Status == OrderStatus.Delivered, cancellationToken);

                foreach (var promotion in promotions)
                {
                    if (appliedPromotionIds.Contains(promotion.Id)) continue;
                    // Không cộng dồn: đơn đã có promotion thì chỉ ưu đãi stackable mới xuất hiện thêm.
                    if (hasAppliedPromotion && !promotion.Stackable) continue;

                    var discount = promotion.EvaluateInstantDiscount(order.TotalPrice, isNewCustomer, totalWeight, now);
                    if (!discount.HasValue || discount.Value <= 0) continue;

                    offers.Add(new ApplicableOfferDto
                    {
                        Kind = "promotion",
                        Id = promotion.Id,
                        Name = promotion.Name,
                        RewardType = promotion.RewardType,
                        RewardValue = promotion.RewardValue,
                        RewardMaxAmount = promotion.RewardMaxAmount,
                        DiscountAmount = discount.Value,
                        Description = DescribeOffer(promotion.RewardType, promotion.RewardValue, promotion.RewardMaxAmount, null)
                    });
                }
            }

            return offers.OrderByDescending(o => o.DiscountAmount).ToList();
        }

        public async Task<List<PromotionCustomerProgressDto>> GetPromotionCustomerProgressAsync(Guid promotionId, CancellationToken cancellationToken)
        {
            var now = DateTime.UtcNow;
            var promotion = await _dbContext.Promotions.AsNoTracking()
                .FirstOrDefaultAsync(p => p.Id == promotionId, cancellationToken);
            if (promotion == null || !promotion.IsMilestone())
                return new List<PromotionCustomerProgressDto>();

            // Sinh nhật: không có "số lần" — liệt kê khách có sinh nhật trong tháng.
            if (promotion.ConditionType == PromotionConditionType.Birthday)
            {
                var birthdayCustomers = await _dbContext.Partners.AsNoTracking()
                    .Where(p => p.DateOfBirth != null && p.DateOfBirth.Value.Month == now.Month)
                    .OrderBy(p => p.Name)
                    .Select(p => new { p.Id, p.Name, p.Phone })
                    .ToListAsync(cancellationToken);

                return birthdayCustomers.Select(p => new PromotionCustomerProgressDto
                {
                    PartnerId = p.Id,
                    PartnerName = p.Name,
                    Phone = p.Phone,
                    CurrentValue = 1,
                    TargetValue = 1
                }).ToList();
            }

            var ordersQuery = _dbContext.Orders.AsNoTracking()
                .Where(o => o.PartnerId != null && o.Status == OrderStatus.Delivered);
            if (promotion.ConditionServiceId.HasValue)
                ordersQuery = ordersQuery.Where(o => o.OrderItems.Any(i => i.ServiceId == promotion.ConditionServiceId.Value));
            if (promotion.ConditionType == PromotionConditionType.SpendAmount && promotion.ConditionPeriodDays.HasValue)
            {
                var periodStart = now.AddDays(-promotion.ConditionPeriodDays.Value);
                ordersQuery = ordersQuery.Where(o => o.DateCreated >= periodStart);
            }

            var stats = await ordersQuery
                .GroupBy(o => o.PartnerId!.Value)
                .Select(g => new
                {
                    PartnerId = g.Key,
                    Count = g.Count(),
                    Spend = g.Sum(o => o.TotalPrice - o.DiscountAmount),
                    LastOrderAt = g.Max(o => o.DateCreated)
                })
                .ToListAsync(cancellationToken);

            if (stats.Count == 0)
                return new List<PromotionCustomerProgressDto>();

            var partnerIds = stats.Select(s => s.PartnerId).ToList();
            var partnerMap = (await _dbContext.Partners.AsNoTracking()
                    .Where(p => partnerIds.Contains(p.Id))
                    .Select(p => new { p.Id, p.Name, p.Phone })
                    .ToListAsync(cancellationToken))
                .ToDictionary(p => p.Id);

            var rewardMap = (await _dbContext.CustomerRewards.AsNoTracking()
                    .Where(r => r.PromotionId == promotionId)
                    .GroupBy(r => r.PartnerId)
                    .Select(g => new { PartnerId = g.Key, Count = g.Count() })
                    .ToListAsync(cancellationToken))
                .ToDictionary(r => r.PartnerId, r => r.Count);

            var isSpend = promotion.ConditionType == PromotionConditionType.SpendAmount;
            var target = isSpend ? (promotion.ConditionAmount ?? 1) : (promotion.ConditionCount ?? 1);

            return stats
                .Select(s => new PromotionCustomerProgressDto
                {
                    PartnerId = s.PartnerId,
                    PartnerName = partnerMap.TryGetValue(s.PartnerId, out var partner) ? partner.Name : string.Empty,
                    Phone = partnerMap.TryGetValue(s.PartnerId, out var p) ? p.Phone : null,
                    CurrentValue = isSpend ? s.Spend : s.Count,
                    TargetValue = target,
                    RewardIssuedCount = rewardMap.TryGetValue(s.PartnerId, out var count) ? count : 0,
                    LastAchievedAt = s.LastOrderAt
                })
                .OrderByDescending(r => r.CurrentValue)
                .ToList();
        }

        private static string DescribeOffer(string rewardType, decimal value, decimal? maxAmount, string? freeServiceName)
        {
            switch (rewardType)
            {
                case PromotionRewardType.PercentOff:
                    return maxAmount.HasValue
                        ? $"Giảm {value:0.##}% (tối đa {maxAmount.Value:N0}đ)"
                        : $"Giảm {value:0.##}%";
                case PromotionRewardType.FixedAmountOff:
                case PromotionRewardType.Voucher:
                    return $"Giảm {value:N0}đ";
                case PromotionRewardType.FreeService:
                    return freeServiceName != null ? $"Miễn phí {freeServiceName}" : "Miễn phí dịch vụ";
                default:
                    return rewardType;
            }
        }

        private static PromotionDto ToDto(Domain.Entity.Promotion p) => new()
        {
            Id = p.Id, Name = p.Name, Description = p.Description, Status = p.Status,
            StartDate = p.StartDate, EndDate = p.EndDate,
            ConditionType = p.ConditionType, ConditionCount = p.ConditionCount,
            ConditionAmount = p.ConditionAmount, ConditionPeriodDays = p.ConditionPeriodDays,
            ConditionServiceId = p.ConditionServiceId,
            ConditionServiceName = p.ConditionService != null ? p.ConditionService.Name : null,
            WeekDays = p.WeekDays, IsNewCustomerOnly = p.IsNewCustomerOnly, IsBirthdayOnly = p.IsBirthdayOnly,
            MinWeight = p.MinWeight, MinOrderAmount = p.MinOrderAmount,
            PerCustomerLimit = p.PerCustomerLimit, AutoApply = p.AutoApply, Stackable = p.Stackable,
            RewardType = p.RewardType, RewardValue = p.RewardValue, RewardMaxAmount = p.RewardMaxAmount,
            RewardFreeServiceId = p.RewardFreeServiceId,
            RewardFreeServiceName = p.RewardFreeService != null ? p.RewardFreeService.Name : null,
            RewardFreeMaxWeight = p.RewardFreeMaxWeight,
            RewardValidityDays = p.RewardValidityDays, RepeatCycle = p.RepeatCycle,
            DateCreated = p.DateCreated
        };

        private static CustomerRewardDto ToRewardDto(Domain.Entity.CustomerReward r) => new()
        {
            Id = r.Id, PartnerId = r.PartnerId, Code = r.Code, RewardType = r.RewardType,
            RewardValue = r.RewardValue, RewardMaxAmount = r.RewardMaxAmount,
            FreeServiceId = r.FreeServiceId, FreeServiceName = r.FreeService != null ? r.FreeService.Name : null,
            FreeMaxWeight = r.FreeMaxWeight, Status = r.Status, IssuedAt = r.IssuedAt,
            ExpiresAt = r.ExpiresAt, Note = r.Note, PromotionId = r.PromotionId,
            PromotionName = r.Promotion != null ? r.Promotion.Name : null
        };
    }
}
