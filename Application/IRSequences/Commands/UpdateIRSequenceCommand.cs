using System;
using System.Threading;
using System.Threading.Tasks;
using Application.DTOs;
using Domain.Service;
using LHK.Share.Exceptions;
using MediatR;

namespace Application.IRSequences.Commands
{
    public class UpdateIRSequenceCommand : IRequest<IRSequenceDto>
    {
        public Guid Id { get; set; }
        public string Code { get; set; } = default!;
        public string Prefix { get; set; } = default!;
        public int Padding { get; set; } = 5;
        public int NumberNext { get; set; } = 1;
        public int NumberIncrement { get; set; } = 1;
        public string Implementation { get; set; } = "no_gap";
    }

    public class UpdateIRSequenceCommandHandler : IRequestHandler<UpdateIRSequenceCommand, IRSequenceDto>
    {
        private readonly IIRSequenceService _sequenceService;

        public UpdateIRSequenceCommandHandler(IIRSequenceService sequenceService)
        {
            _sequenceService = sequenceService;
        }

        public async Task<IRSequenceDto> Handle(UpdateIRSequenceCommand request, CancellationToken cancellationToken)
        {
            var exist = await _sequenceService.GetByIdAsync(request.Id);
            if (exist == null)
                throw new UserFriendlyException("Không tìm thấy cấu hình mã.", "IRSEQUENCE_NOT_FOUND");

            exist.Code = request.Code;
            exist.Prefix = request.Prefix;
            exist.Padding = request.Padding;
            exist.NumberNext = request.NumberNext;
            exist.NumberIncrement = request.NumberIncrement;
            exist.Implementation = request.Implementation;

            await _sequenceService.UpdateAsync(exist);

            return CreateIRSequenceCommandHandler.ToDto(exist);
        }
    }
}
