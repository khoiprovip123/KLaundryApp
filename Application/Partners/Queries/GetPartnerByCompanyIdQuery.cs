using System;
using Application.Partners.Abstractions;
using LHK.Share.Exceptions;
using MediatR;

namespace Application.Partners.Queries
{
    public class GetPartnerByCompanyIdQuery : IRequest<PartnerDto>
    {
        public Guid Id { get; set; }
    }

    class GetPartnerByCompanyIdQueryHandler : IRequestHandler<GetPartnerByCompanyIdQuery, PartnerDto>
    {
        private readonly IPartnerReadService _partnerReadService;

        public GetPartnerByCompanyIdQueryHandler(IPartnerReadService partnerReadService)
        {
            _partnerReadService = partnerReadService;
        }

        public async Task<PartnerDto> Handle(GetPartnerByCompanyIdQuery request, CancellationToken cancellationToken)
        {
            var partner = await _partnerReadService.GetPartnerByIdAsync(request.Id, cancellationToken);

            if (partner == null)
                throw new UserFriendlyException("Partner not found", "PARTNER_NOT_FOUND");

            return partner;
        }
    }
}
