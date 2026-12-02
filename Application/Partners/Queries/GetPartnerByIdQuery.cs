using System;
using Application.Partners.Abstractions;
using Domain.Interfaces;
using LHK.Share.Exceptions;
using MediatR;

namespace Application.Partners.Queries
{
    public class GetPartnerByIdQuery : IRequest<PartnerDto>
    {
        public Guid Id { get; set; }
    }

    class GetPartnerByIdQueryHandler : IRequestHandler<GetPartnerByIdQuery, PartnerDto>
    {
        private readonly IPartnerReadService _partnerReadService;
        private readonly IWorkContext _workContext;

        public GetPartnerByIdQueryHandler(IPartnerReadService partnerReadService, IWorkContext workContext)
        {
            _partnerReadService = partnerReadService;
            _workContext = workContext;
        }

        public async Task<PartnerDto> Handle(GetPartnerByIdQuery request, CancellationToken cancellationToken)
        {
            var companyId = _workContext.CompanyId;
            if (companyId == null)
                throw new UserFriendlyException("Không xác định được cửa hàng của người dùng.", "COMPANY_NOT_FOUND");

            var partner = await _partnerReadService.GetPartnerByIdAsync(companyId.Value, request.Id, cancellationToken);

            // Service đã lọc theo company; partner khác company cũng trả null nên chỉ còn nhánh NOT_FOUND.
            if (partner == null)
                throw new UserFriendlyException("Khách hàng không tồn tại", "PARTNER_NOT_FOUND");

            return partner;
        }
    }
}
