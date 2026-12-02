using System;
using System.Threading;
using System.Threading.Tasks;
using Domain.Service;
using LHK.Share.Exceptions;
using MediatR;

namespace Application.IRSequences.Commands
{
    public class DeleteIRSequenceCommand : IRequest<Unit>
    {
        public Guid Id { get; set; }
    }

    public class DeleteIRSequenceCommandHandler : IRequestHandler<DeleteIRSequenceCommand, Unit>
    {
        private readonly IIRSequenceService _sequenceService;

        public DeleteIRSequenceCommandHandler(IIRSequenceService sequenceService)
        {
            _sequenceService = sequenceService;
        }

        public async Task<Unit> Handle(DeleteIRSequenceCommand request, CancellationToken cancellationToken)
        {
            var exist = await _sequenceService.GetByIdAsync(request.Id);
            if (exist == null)
                throw new UserFriendlyException("Không tìm thấy cấu hình mã.", "IRSEQUENCE_NOT_FOUND");

            await _sequenceService.DeleteAsync(exist);
            return Unit.Value;
        }
    }
}
