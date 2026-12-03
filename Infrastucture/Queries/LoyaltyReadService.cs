using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Application.DTOs;
using Application.Loyalty.Abstractions;
using Domain.Constants;
using Infrastucture.Data;
using Microsoft.EntityFrameworkCore;

namespace Infrastucture.Queries
{
    public class LoyaltyReadService : ILoyaltyReadService
    {
        private readonly LaundryDbContext _dbContext;

        public LoyaltyReadService(LaundryDbContext dbContext) => _dbContext = dbContext;

        public async Task<CustomerLoyaltyDto?> GetCustomerLoyaltyAsync(Guid partnerId, CancellationToken cancellationToken)
        {
            var partner = await _dbContext.Partners.AsNoTracking()
                .Where(p => p.Id == partnerId)
                .Select(p => p.Name)
                .FirstOrDefaultAsync(cancellationToken);
            if (partner == null) return null;

            var dto = new CustomerLoyaltyDto { PartnerId = partnerId, PartnerName = partner };

            var account = await _dbContext.LoyaltyAccounts.AsNoTracking()
                .Where(a => a.PartnerId == partnerId)
                .Select(a => new { a.PointsBalance, a.WashCount })
                .FirstOrDefaultAsync(cancellationToken);
            if (account != null)
            {
                dto.PointsBalance = account.PointsBalance;
                dto.WashCount = account.WashCount;
            }

            dto.Program = await _dbContext.LoyaltyPrograms.AsNoTracking()
                .Where(p => p.Active)
                .Select(p => new LoyaltyProgramDto
                {
                    Id = p.Id, Name = p.Name, Active = p.Active,
                    PointsPerUnit = p.PointsPerUnit, PointValue = p.PointValue, AwardOn = p.AwardOn
                })
                .FirstOrDefaultAsync(cancellationToken);

            var now = DateTime.UtcNow;
            dto.AvailableRewards = await _dbContext.CustomerRewards.AsNoTracking()
                .Where(r => r.PartnerId == partnerId
                            && r.Status == RewardStatus.Available
                            && (r.ExpiresAt == null || r.ExpiresAt > now))
                .OrderByDescending(r => r.DateCreated)
                .Select(r => new CustomerRewardDto
                {
                    Id = r.Id, PartnerId = r.PartnerId, Code = r.Code, RewardType = r.RewardType,
                    RewardValue = r.RewardValue, RewardMaxAmount = r.RewardMaxAmount,
                    FreeServiceId = r.FreeServiceId, FreeServiceName = r.FreeService != null ? r.FreeService.Name : null,
                    FreeMaxWeight = r.FreeMaxWeight, Status = r.Status, IssuedAt = r.IssuedAt,
                    ExpiresAt = r.ExpiresAt, Note = r.Note, PromotionId = r.PromotionId,
                    PromotionName = r.Promotion != null ? r.Promotion.Name : null
                })
                .ToListAsync(cancellationToken);

            return dto;
        }

        public async Task<LoyaltyProgramDto?> GetProgramAsync(CancellationToken cancellationToken)
        {
            return await _dbContext.LoyaltyPrograms.AsNoTracking()
                .Where(p => p.Active)
                .Select(p => new LoyaltyProgramDto
                {
                    Id = p.Id, Name = p.Name, Active = p.Active,
                    PointsPerUnit = p.PointsPerUnit, PointValue = p.PointValue, AwardOn = p.AwardOn
                })
                .FirstOrDefaultAsync(cancellationToken);
        }

        public async Task<PagedResult<LoyaltyTransactionDto>> GetTransactionsAsync(Guid partnerId, int limit, int offset, CancellationToken cancellationToken)
        {
            var query = _dbContext.LoyaltyTransactions.AsNoTracking()
                .Where(t => t.PartnerId == partnerId);

            var totalItems = await query.CountAsync(cancellationToken);
            var safeOffset = offset > 0 ? offset : 0;
            var safeLimit = limit > 0 ? limit : 20;

            var items = await query
                .OrderByDescending(t => t.DateCreated)
                .Skip(safeOffset).Take(safeLimit)
                .Select(t => new LoyaltyTransactionDto
                {
                    Id = t.Id, Type = t.Type, PointsDelta = t.PointsDelta, WashDelta = t.WashDelta,
                    AmountEligible = t.AmountEligible, SourceType = t.SourceType, SourceId = t.SourceId,
                    Reason = t.Reason, DateCreated = t.DateCreated,
                    CreatedByName = t.CreatedBy != null ? t.CreatedBy.UserName : null
                })
                .ToListAsync(cancellationToken);

            return new PagedResult<LoyaltyTransactionDto>(totalItems, safeOffset, safeLimit) { Items = items };
        }
    }
}
