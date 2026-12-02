using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Application.DTOs;
using Application.IRSequences.Abstractions;
using Domain.Entity;
using Infrastucture.Data;
using Microsoft.EntityFrameworkCore;

namespace Infrastucture.Queries
{
    public class IRSequenceReadService : IIRSequenceReadService
    {
        private readonly LaundryDbContext _dbContext;

        public IRSequenceReadService(LaundryDbContext dbContext)
        {
            _dbContext = dbContext;
        }

        public async Task<PagedResult<IRSequenceDto>> GetSequencesAsync(
            int limit,
            int offset,
            CancellationToken cancellationToken)
        {
            // Company scoping do global query filter của DbContext áp dụng.
            var sequences = _dbContext.Set<IRSequence>()
                .AsNoTracking();

            var totalItems = await sequences.CountAsync(cancellationToken);

            var items = await sequences
                .OrderBy(s => s.Code)
                .Skip(offset)
                .Take(limit)
                .Select(s => new IRSequenceDto
                {
                    Id = s.Id,
                    Code = s.Code,
                    Prefix = s.Prefix,
                    Padding = s.Padding,
                    NumberNext = s.NumberNext,
                    NumberIncrement = s.NumberIncrement,
                    Implementation = s.Implementation,
                    CompanyId = s.CompanyId,
                    CreatedById = s.CreatedById,
                    UpdateById = s.UpdateById,
                    DateCreated = s.DateCreated,
                    LastUpdated = s.LastUpdated,
                })
                .ToListAsync(cancellationToken);

            return new PagedResult<IRSequenceDto>(totalItems, offset, limit)
            {
                Items = items,
            };
        }

        public async Task<IRSequenceDto?> GetByIdAsync(
            Guid id,
            CancellationToken cancellationToken)
        {
            // Trả null cho cả "không tồn tại" và "khác company" (global query filter) để không lộ tồn tại cross-tenant.
            return await _dbContext.Set<IRSequence>()
                .AsNoTracking()
                .Where(s => s.Id == id)
                .Select(s => new IRSequenceDto
                {
                    Id = s.Id,
                    Code = s.Code,
                    Prefix = s.Prefix,
                    Padding = s.Padding,
                    NumberNext = s.NumberNext,
                    NumberIncrement = s.NumberIncrement,
                    Implementation = s.Implementation,
                    CompanyId = s.CompanyId,
                    CreatedById = s.CreatedById,
                    UpdateById = s.UpdateById,
                    DateCreated = s.DateCreated,
                    LastUpdated = s.LastUpdated,
                })
                .FirstOrDefaultAsync(cancellationToken);
        }
    }
}
