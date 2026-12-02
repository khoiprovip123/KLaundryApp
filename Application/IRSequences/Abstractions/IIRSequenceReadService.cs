using System;
using System.Threading;
using System.Threading.Tasks;
using Application.DTOs;

namespace Application.IRSequences.Abstractions
{
    /// <summary>
    /// Read-side của IRSequence. Query + projection EF nằm ở Infrastucture; handler chỉ điều phối.
    /// Cách ly tenant do global query filter theo CompanyId của DbContext đảm bảo.
    /// </summary>
    public interface IIRSequenceReadService
    {
        Task<PagedResult<IRSequenceDto>> GetSequencesAsync(
            int limit,
            int offset,
            CancellationToken cancellationToken);

        /// <summary>Trả null khi không tồn tại hoặc không thuộc company hiện tại.</summary>
        Task<IRSequenceDto?> GetByIdAsync(
            Guid id,
            CancellationToken cancellationToken);
    }
}
