using System.Threading;
using System.Threading.Tasks;
using Application.DTOs;
using Application.IRSequences.Abstractions;
using MediatR;

namespace Application.IRSequences.Queries
{
    public class GetIRSequencesQuery : IRequest<PagedResult<IRSequenceDto>>
    {
        public int Limit { get; set; } = 50;
        public int Offset { get; set; }
    }

    public class GetIRSequencesQueryHandler : IRequestHandler<GetIRSequencesQuery, PagedResult<IRSequenceDto>>
    {
        private readonly IIRSequenceReadService _readService;

        public GetIRSequencesQueryHandler(IIRSequenceReadService readService)
        {
            _readService = readService;
        }

        public async Task<PagedResult<IRSequenceDto>> Handle(GetIRSequencesQuery request, CancellationToken cancellationToken)
        {
            return await _readService.GetSequencesAsync(
                request.Limit,
                request.Offset,
                cancellationToken);
        }
    }
}
