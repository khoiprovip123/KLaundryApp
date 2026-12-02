using System.Threading;
using System.Threading.Tasks;
using Application.DTOs;
using Domain.Entity;
using Domain.Service;
using MediatR;

namespace Application.IRSequences.Commands
{
    public class CreateIRSequenceCommand : IRequest<IRSequenceDto>
    {
        public string Code { get; set; } = default!;
        public string Prefix { get; set; } = default!;
        public int Padding { get; set; } = 5;
        public int NumberNext { get; set; } = 1;
        public int NumberIncrement { get; set; } = 1;
        public string Implementation { get; set; } = "no_gap";
    }

    public class CreateIRSequenceCommandHandler : IRequestHandler<CreateIRSequenceCommand, IRSequenceDto>
    {
        private readonly IIRSequenceService _sequenceService;

        public CreateIRSequenceCommandHandler(IIRSequenceService sequenceService)
        {
            _sequenceService = sequenceService;
        }

        public async Task<IRSequenceDto> Handle(CreateIRSequenceCommand request, CancellationToken cancellationToken)
        {
            // CompanyId do write guard (TenantIsolationInterceptor) tự gán từ ITenantContext.
            var entity = new IRSequence
            {
                Code = request.Code,
                Prefix = request.Prefix,
                Padding = request.Padding,
                NumberNext = request.NumberNext,
                NumberIncrement = request.NumberIncrement,
                Implementation = request.Implementation,
            };

            await _sequenceService.CreateAsync(entity);

            return ToDto(entity);
        }

        internal static IRSequenceDto ToDto(IRSequence s) => new IRSequenceDto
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
        };
    }
}
