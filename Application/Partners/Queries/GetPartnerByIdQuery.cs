using System;
using Application.Partners.Abstractions;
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

        public GetPartnerByIdQueryHandler(IPartnerReadService partnerReadService)
        {
            _partnerReadService = partnerReadService;
        }

        public async Task<PartnerDto> Handle(GetPartnerByIdQuery request, CancellationToken cancellationToken)
        {
            var partner = await _partnerReadService.GetPartnerByIdAsync(request.Id, cancellationToken);

            // Global query filter đã lọc theo company; partner khác company cũng trả null nên chỉ còn nhánh NOT_FOUND.
            if (partner == null)
                throw new UserFriendlyException("Khách hàng không tồn tại", "PARTNER_NOT_FOUND");

            return partner;
        }
    }
}
