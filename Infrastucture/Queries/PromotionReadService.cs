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
            var promotions = await _dbContext.Promotions.AsNoTracking()
                .Where(p => p.Status == PromotionStatus.Active && p.IsMilestone())
                .ToListAsync(cancellationToken);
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
