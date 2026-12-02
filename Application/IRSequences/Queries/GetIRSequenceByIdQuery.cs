using System;
using System.Threading;
using System.Threading.Tasks;
using Application.DTOs;
using Application.IRSequences.Abstractions;
using LHK.Share.Exceptions;
using MediatR;

namespace Application.IRSequences.Queries
{
    public class GetIRSequenceByIdQuery : IRequest<IRSequenceDto>
    {
        public Guid Id { get; set; }
    }

    public class GetIRSequenceByIdQueryHandler : IRequestHandler<GetIRSequenceByIdQuery, IRSequenceDto>
    {
        private readonly IIRSequenceReadService _readService;

        public GetIRSequenceByIdQueryHandler(IIRSequenceReadService readService)
        {
            _readService = readService;
        }

        public async Task<IRSequenceDto> Handle(GetIRSequenceByIdQuery request, CancellationToken cancellationToken)
        {
            var dto = await _readService.GetByIdAsync(request.Id, cancellationToken);
            if (dto == null)
                throw new UserFriendlyException("Không tìm thấy cấu hình mã.", "IRSEQUENCE_NOT_FOUND");
            return dto;
        }
    }
}
