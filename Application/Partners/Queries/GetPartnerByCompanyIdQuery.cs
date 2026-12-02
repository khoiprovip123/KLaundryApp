using System;
using Application.Partners.Abstractions;
using Domain.Interfaces;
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
        private readonly IWorkContext _workContext;

        public GetPartnerByCompanyIdQueryHandler(IPartnerReadService partnerReadService, IWorkContext workContext)
        {
            _partnerReadService = partnerReadService;
            _workContext = workContext;
        }

        public async Task<PartnerDto> Handle(GetPartnerByCompanyIdQuery request, CancellationToken cancellationToken)
        {
            var companyId = _workContext.CompanyId;
            if (companyId == null)
                throw new UserFriendlyException("Không xác định được cửa hàng của người dùng.", "COMPANY_NOT_FOUND");

            var partner = await _partnerReadService.GetPartnerByIdAsync(companyId.Value, request.Id, cancellationToken);

            if (partner == null)
                throw new UserFriendlyException("Partner not found", "PARTNER_NOT_FOUND");

            return partner;
        }
    }
}
