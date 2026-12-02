using System;
using Application.DTOs;
using Application.Partners.Abstractions;
using Domain.Interfaces;
using LHK.Share.Exceptions;
using MediatR;

namespace Application.Partners.Queries
{
    public class GetPagePartnerQuery : IRequest<PagedResult<PartnerDto>>
    {
        public int Limit { get; set; }
        public int Offset { get; set; }
        public string? Search { get; set; }
    }

    class GetPagePartnerQueryHandler : IRequestHandler<GetPagePartnerQuery, PagedResult<PartnerDto>>
    {
        private readonly IPartnerReadService _partnerReadService;
        private readonly IWorkContext _workContext;

        public GetPagePartnerQueryHandler(IPartnerReadService partnerReadService, IWorkContext workContext)
        {
            _partnerReadService = partnerReadService;
            _workContext = workContext;
        }

        public async Task<PagedResult<PartnerDto>> Handle(GetPagePartnerQuery request, CancellationToken cancellationToken)
        {
            var companyId = _workContext.CompanyId;
            if (companyId == null)
                throw new UserFriendlyException("Không xác định được cửa hàng của người dùng.", "COMPANY_NOT_FOUND");

            return await _partnerReadService.GetPartnersAsync(
                companyId.Value,
                request.Limit,
                request.Offset,
                request.Search,
                cancellationToken);
        }
    }

    public class PartnerDto
    {
        public Guid Id { get; set; }
        public string Name { get; set; }
        public string Ref { get; set; }
        public string DisplayName { get; set; }
        public string NameNoSign { get; set; }
        public bool IsCustomer { get; set; }
        public bool IsCompany { get; set; }
        public string Phone { get; set; }
        public string? PhoneLastThreeDigits { get; set; }
        public string? Notes { get; set; }
        public string? Address { get; set; }
        public string? CityCode { get; set; }
        public string? CityName { get; set; }
        public string? DistrictCode { get; set; }
        public string? DistrictName { get; set; }
        public string? WardCode { get; set; }
        public string? WardName { get; set; }
        public bool Active { get; set; }
    }
}
