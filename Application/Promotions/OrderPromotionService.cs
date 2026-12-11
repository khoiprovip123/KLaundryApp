using Domain.Constants;
using Domain.Entity;
using Domain.Interfaces;
using Domain.Service;
using LHK.Share.Exceptions;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

using Application.Loyalty;
namespace Application.Promotions
{
    /// <summary>
    /// Use case áp promotion/reward lên đơn:
    /// - ApplyInstantPromotionsAsync: giảm giá tức thời khi tạo đơn (new customer / ngày trong tuần / giá trị đơn).
    /// - RedeemRewardAsync: dùng voucher/phần thưởng của khách trên đơn (một lần, unique index chống double).
    /// - EvaluateMilestonesAsync: khi đơn Delivered, kiểm tra các chương trình tích lũy và cấp reward (idempotent theo SourceKey).
    /// - ReverseOrderAsync: đảo usage khi đơn bị xóa.
    ///
    /// Quy tắc mặc định: không cộng dồn — một đơn chỉ nhận 1 promotion instant discount tốt nhất
    /// (trừ promotion Stackable; MVP vẫn chỉ lấy 1 — Stackable dành mở rộng FE chọn nhiều).
    /// </summary>
    public class OrderPromotionService
    {
        private readonly IAsyncRepository<Promotion> _promotionRepository;
        private readonly IAsyncRepository<PromotionUsage> _usageRepository;
        private readonly IAsyncRepository<CustomerReward> _rewardRepository;
        private readonly IAsyncRepository<RewardRedemption> _redemptionRepository;
        private readonly IAsyncRepository<Order> _orderRepository;
        private readonly IAsyncRepository<Partner> _partnerRepository;
        private readonly Loyalty.OrderLoyaltyService _loyaltyService;
        private readonly IIRSequenceService _sequenceService;

        public OrderPromotionService(
            IAsyncRepository<Promotion> promotionRepository,
            IAsyncRepository<PromotionUsage> usageRepository,
            IAsyncRepository<CustomerReward> rewardRepository,
            IAsyncRepository<RewardRedemption> redemptionRepository,
            IAsyncRepository<Order> orderRepository,
            IAsyncRepository<Partner> partnerRepository,
            Loyalty.OrderLoyaltyService loyaltyService,
            IIRSequenceService sequenceService)
        {
            _promotionRepository = promotionRepository;
            _usageRepository = usageRepository;
            _rewardRepository = rewardRepository;
            _redemptionRepository = redemptionRepository;
            _orderRepository = orderRepository;
            _partnerRepository = partnerRepository;
            _loyaltyService = loyaltyService;
            _sequenceService = sequenceService;
        }

        /// <summary>Áp promotion giảm giá tức thời tốt nhất (AutoApply) lên đơn vừa tạo. Gọi trong transaction tạo đơn.</summary>
        public async Task ApplyInstantPromotionsAsync(Order order)
        {
            if (order.PartnerId == null) return;

            var now = DateTime.UtcNow;
            var promotions = (await _promotionRepository.SearchAsync(p => p.Status == PromotionStatus.Active))
                .Where(p => p.IsInstant() && p.AutoApply && p.IsCurrentlyActive(now))
                .ToList();
            if (promotions.Count == 0) return;

            var totalWeight = order.OrderItems?.Where(i => i.WeightInKg.HasValue).Sum(i => (decimal)i.WeightInKg!.Value) ?? 0;
            var isNewCustomer = !await HasAnyDeliveredOrderAsync(order.PartnerId.Value);

            Promotion? best = null;
            var bestDiscount = 0m;
            foreach (var promotion in promotions)
            {
                var discount = promotion.EvaluateInstantDiscount(order.TotalPrice, isNewCustomer, totalWeight, now);
                if (discount.HasValue && discount.Value > bestDiscount)
                {
                    best = promotion;
                    bestDiscount = discount.Value;
                }
            }

            if (best == null) return;

            order.ApplyDiscount(bestDiscount, best.Name);
            await _usageRepository.InsertAsync(new PromotionUsage
            {
                PromotionId = best.Id,
                OrderId = order.Id,
                PartnerId = order.PartnerId,
                DiscountAmount = bestDiscount,
                UsedAt = now
            });
        }

        /// <summary>
        /// Áp một promotion giảm giá tức thời cụ thể lên đơn (nhân viên chọn ở màn thanh toán).
        /// Validate lại điều kiện + chống áp trùng; discount do backend tính.
        /// </summary>
        public async Task ApplyInstantPromotionAsync(Order order, Guid promotionId)
        {
            var now = DateTime.UtcNow;
            var promotion = await _promotionRepository.GetByIdAsync(promotionId)
                ?? throw new UserFriendlyException("Chương trình khuyến mãi không tồn tại.", "PROMOTION_NOT_FOUND");

            if (!promotion.IsInstant() || !promotion.IsCurrentlyActive(now))
                throw new UserFriendlyException("Chương trình khuyến mãi không còn hiệu lực.", "PROMOTION_NOT_ACTIVE");

            var alreadyUsed = await _usageRepository.SearchAsync(u =>
                u.OrderId == order.Id && u.PromotionId == promotionId && u.ReversedAt == null);
            if (alreadyUsed.Any())
                throw new UserFriendlyException("Chương trình khuyến mãi đã được áp dụng cho đơn này.", "PROMOTION_ALREADY_APPLIED");

            var totalWeight = order.OrderItems?.Where(i => i.WeightInKg.HasValue).Sum(i => (decimal)i.WeightInKg!.Value) ?? 0;
            var isNewCustomer = order.PartnerId.HasValue && !await HasAnyDeliveredOrderAsync(order.PartnerId.Value);

            var discount = promotion.EvaluateInstantDiscount(order.TotalPrice, isNewCustomer, totalWeight, now);
            var amount = Math.Min(discount ?? 0, order.Residual); // không giảm quá phần còn phải trả
            if (amount <= 0)
                throw new UserFriendlyException("Đơn hàng không đủ điều kiện áp dụng chương trình này.", "PROMOTION_NOT_APPLICABLE");

            order.ApplyDiscount(amount, promotion.Name);
            await _usageRepository.InsertAsync(new PromotionUsage
            {
                PromotionId = promotion.Id,
                OrderId = order.Id,
                PartnerId = order.PartnerId,
                DiscountAmount = amount,
                UsedAt = now
            });
        }

        /// <summary>Dùng một reward/voucher của khách cho đơn. Discount do backend tính, không tin client.</summary>
        public async Task RedeemRewardAsync(Order order, Guid customerRewardId, string? userId)
        {
            var reward = await _rewardRepository.GetByIdAsync(customerRewardId)
                ?? throw new UserFriendlyException("Phần thưởng không tồn tại.", "REWARD_NOT_FOUND");

            if (reward.PartnerId != order.PartnerId)
                throw new UserFriendlyException("Phần thưởng không thuộc khách hàng của đơn này.", "REWARD_PARTNER_MISMATCH");

            var discount = CalcRewardDiscount(reward, order);
            if (discount <= 0)
                throw new UserFriendlyException(
                    "Đơn không có dịch vụ/giá trị để áp dụng phần thưởng này.", "REWARD_NOT_APPLICABLE");

            var now = DateTime.UtcNow;
            reward.Use(now); // throw nếu đã dùng/hết hạn — unique index RewardRedemption chặn concurrent
            order.ApplyDiscount(discount, $"Voucher {reward.Code}");

            await _rewardRepository.UpdateAsync(reward);
            await _redemptionRepository.InsertAsync(new RewardRedemption
            {
                CustomerRewardId = reward.Id,
                OrderId = order.Id,
                DiscountAmount = discount,
                RedeemedAt = now,
                RedeemedById = userId
            });
        }

        /// <summary>Khi đơn Delivered: kiểm tra milestone promotions của khách, cấp reward idempotent.</summary>
        public async Task EvaluateMilestonesAsync(Order order)
        {
            if (order.PartnerId == null) return;

            var now = DateTime.UtcNow;
            var partnerId = order.PartnerId.Value;
            var milestones = (await _promotionRepository.SearchAsync(p => p.Status == PromotionStatus.Active))
                .Where(p => p.IsMilestone() && p.IsCurrentlyActive(now))
                .ToList();
            if (milestones.Count == 0) return;

            var partner = (await _partnerRepository.SearchAsync(p => p.Id == partnerId)).FirstOrDefault();
            foreach (var promotion in milestones)
            {
                if (!await MeetsPerCustomerLimitAsync(promotion, partnerId)) continue;

                string? sourceKey = null;
                switch (promotion.ConditionType)
                {
                    case PromotionConditionType.OrderCount:
                    {
                        var count = _loyaltyService.CountDeliveredOrders(partnerId, promotion.ConditionServiceId);
                        var target = promotion.ConditionCount ?? 1;
                        if (promotion.RepeatCycle && target > 0 && count > 0 && count % target == 0)
                            sourceKey = $"promo:{promotion.Id}:{partnerId}:m{count}";
                        else if (!promotion.RepeatCycle && count == target)
                            sourceKey = $"promo:{promotion.Id}:{partnerId}:once";
                        break;
                    }
                    case PromotionConditionType.ServiceUsage:
                    {
                        var count = _loyaltyService.CountDeliveredOrders(partnerId, promotion.ConditionServiceId);
                        var target = promotion.ConditionCount ?? 1;
                        if (target > 0 && count > 0 && count % target == 0)
                            sourceKey = $"promo:{promotion.Id}:{partnerId}:m{count}";
                        break;
                    }
                    case PromotionConditionType.SpendAmount:
                    {
                        var periodStart = promotion.ConditionPeriodDays.HasValue
                            ? now.AddDays(-promotion.ConditionPeriodDays.Value)
                            : (DateTime?)null;
                        var spend = _loyaltyService.SumDeliveredNet(partnerId, periodStart);
                        if (spend >= (promotion.ConditionAmount ?? decimal.MaxValue))
                            sourceKey = $"promo:{promotion.Id}:{partnerId}:d{now:yyyyMMdd}";
                        break;
                    }
                    case PromotionConditionType.Birthday:
                    {
                        if (partner?.DateOfBirth is DateTime dob && dob.Month == now.Month)
                            sourceKey = $"promo:{promotion.Id}:{partnerId}:y{now.Year}";
                        break;
                    }
                }

                if (sourceKey == null) continue;
                if (await RewardExistsAsync(sourceKey)) continue; // đã cấp (retry/event chạy lại)

                await IssueRewardAsync(promotion, partnerId, sourceKey, now);
            }
        }

        /// <summary>Đảo khi đơn bị xóa: đánh dấu usage reversed + thu hồi reward chưa dùng của milestone không còn đủ điều kiện.</summary>
        public async Task ReverseOrderAsync(Order order)
        {
            var usages = await _usageRepository.SearchAsync(u => u.OrderId == order.Id && u.ReversedAt == null);
            foreach (var usage in usages)
            {
                usage.ReversedAt = DateTime.UtcNow;
                await _usageRepository.UpdateAsync(usage);
            }

            if (order.PartnerId == null) return;

            // Thu hồi reward chưa dùng của các milestone đã không còn đủ điều kiện do mất 1 đơn.
            var rewards = await _rewardRepository.SearchAsync(r =>
                r.PartnerId == order.PartnerId && r.Status == RewardStatus.Available && r.PromotionId != null);
            foreach (var reward in rewards.Where(r => r.PromotionId.HasValue))
            {
                var promotion = await _promotionRepository.GetByIdAsync(reward.PromotionId!.Value);
                if (promotion == null) continue;

                if (promotion.ConditionType is PromotionConditionType.OrderCount or PromotionConditionType.ServiceUsage)
                {
                    var count = _loyaltyService.CountDeliveredOrders(order.PartnerId.Value, promotion.ConditionServiceId);
                    // SourceKey dạng promo:{id}:{pid}:m{milestone} — milestone > số lượt hiện tại → không còn hợp lệ.
                    var milestone = ParseMilestone(reward.SourceKey);
                    if (milestone.HasValue && milestone.Value > count)
                        reward.Revoke($"Đơn hủy/xóa làm tiến trình giảm xuống {count} lượt");
                }
                else if (promotion.ConditionType == PromotionConditionType.SpendAmount)
                {
                    var periodStart = promotion.ConditionPeriodDays.HasValue
                        ? DateTime.UtcNow.AddDays(-promotion.ConditionPeriodDays.Value)
                        : (DateTime?)null;
                    var spend = _loyaltyService.SumDeliveredNet(order.PartnerId.Value, periodStart);
                    if (spend < (promotion.ConditionAmount ?? decimal.MaxValue))
                        reward.Revoke($"Đơn hủy/xóa làm tổng chi tiêu còn {spend:N0}đ");
                }
                await _rewardRepository.UpdateAsync(reward);
            }
        }

        // ─── Helpers ───

        /// <summary>Tính số tiền giảm của reward trên đơn (backend tự tính theo dữ liệu gốc).</summary>
        public static decimal CalcRewardDiscount(CustomerReward reward, Order order)
        {
            var total = order.TotalPrice;
            var payable = order.Residual; // còn phải trả sau giảm giá/thanh toán trước đó — không giảm vượt quá
            switch (reward.RewardType)
            {
                case PromotionRewardType.PercentOff:
                    if (reward.RewardValue <= 0 || reward.RewardValue > 100) return 0;
                    var pct = total * reward.RewardValue / 100m;
                    if (reward.RewardMaxAmount.HasValue) pct = Math.Min(pct, reward.RewardMaxAmount.Value);
                    return Math.Min(pct, payable);
                case PromotionRewardType.FixedAmountOff:
                case PromotionRewardType.Voucher:
                    return Math.Min(reward.RewardValue, payable);
                case PromotionRewardType.FreeService:
                    var item = order.OrderItems?.FirstOrDefault(i => i.ServiceId == reward.FreeServiceId);
                    if (item == null) return 0;
                    decimal cap = item.TotalPrice;
                    if (reward.FreeMaxWeight.HasValue && item.WeightInKg.HasValue && item.UnitPrice > 0)
                        cap = Math.Min(cap, reward.FreeMaxWeight.Value * item.UnitPrice);
                    if (reward.RewardMaxAmount.HasValue)
                        cap = Math.Min(cap, reward.RewardMaxAmount.Value);
                    return Math.Max(0, Math.Min(cap, payable));
                default:
                    return 0;
            }
        }

        private async Task<bool> HasAnyDeliveredOrderAsync(Guid partnerId)
            => (await _orderRepository.SearchAsync(o =>
                o.PartnerId == partnerId && o.Status == OrderStatus.Delivered)).Any();

        private async Task<bool> MeetsPerCustomerLimitAsync(Promotion promotion, Guid partnerId)
        {
            if (!promotion.PerCustomerLimit.HasValue) return true;
            var issued = (await _rewardRepository.SearchAsync(r =>
                r.PromotionId == promotion.Id && r.PartnerId == partnerId)).Count;
            return issued < promotion.PerCustomerLimit.Value;
        }

        private async Task<bool> RewardExistsAsync(string sourceKey)
            => (await _rewardRepository.SearchAsync(r => r.SourceKey == sourceKey)).Any();

        private async Task IssueRewardAsync(Promotion promotion, Guid partnerId, string sourceKey, DateTime now)
        {
            // Reward điểm: cộng thẳng vào ledger loyalty (idempotent theo sourceKey ở LoyaltyTransaction).
            // CustomerReward kiểu points không bao giờ áp được lên đơn (CalcRewardDiscount = 0)
            // → cấp dạng voucher chỉ ra row chết hiện trong "khả dụng" mà thanh toán không thấy.
            if (promotion.RewardType == PromotionRewardType.Points)
            {
                await _loyaltyService.AwardPointsAsync(partnerId, (int)promotion.RewardValue, sourceKey, promotion.Name);
                return;
            }

            var reward = new CustomerReward
            {
                PartnerId = partnerId,
                PromotionId = promotion.Id,
                RewardType = promotion.RewardType,
                RewardValue = promotion.RewardValue,
                RewardMaxAmount = promotion.RewardMaxAmount,
                FreeServiceId = promotion.RewardFreeServiceId,
                FreeMaxWeight = promotion.RewardFreeMaxWeight,
                SourceKey = sourceKey,
                ExpiresAt = promotion.RewardValidityDays.HasValue
                    ? now.AddDays(promotion.RewardValidityDays.Value)
                    : now.AddDays(60),
                Note = promotion.Name
            };
            reward.Issue(await _sequenceService.GetNextRefAsync("Reward"));
            await _rewardRepository.InsertAsync(reward);
        }

        private static int? ParseMilestone(string? sourceKey)
        {
            // promo:{promoId}:{partnerId}:m123 → 123
            if (sourceKey == null) return null;
            var idx = sourceKey.LastIndexOf(":m", StringComparison.OrdinalIgnoreCase);
            return idx >= 0 && int.TryParse(sourceKey[(idx + 2)..], out var m) ? m : null;
        }
    }
}
