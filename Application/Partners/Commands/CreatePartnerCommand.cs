using Domain.Entity;
using Domain.Interfaces;
using Domain.Service;
using LHK.Share.Exceptions;
using MediatR;

namespace Application.Partners.Commands
{
    public class CreatePartnerCommand : IRequest<Unit>
    {
        public string Name { get; set; }
        public string Phone { get; set; }
        public string? PhoneLastThreeDigits { get; set; }
        public string? Notes { get; set; }
        public string? Address { get; set; }
        public DateTime? DateOfBirth { get; set; }
        public string? CityCode { get; set; }
        public string? CityName { get; set; }
        public string? DistrictCode { get; set; }
        public string? DistrictName { get; set; }
        public string? WardCode { get; set; }
        public string? WardName { get; set; }
        public bool IsCustomer { get; set; } = true;
        public bool IsCompany { get; set; } = false;
    }

    public class CreatePartnerCommandHandle : IRequestHandler<CreatePartnerCommand, Unit>
    {
        private readonly IPartnerService _partnerService;
        private readonly IIRSequenceService _sequenceService;

        public CreatePartnerCommandHandle(IPartnerService partnerService, IIRSequenceService sequenceService)
        {
            _partnerService = partnerService;
            _sequenceService = sequenceService;
        }

        public async Task<Unit> Handle(CreatePartnerCommand request, CancellationToken cancellationToken)
        {
            var partnerRef = await _sequenceService.GetNextRefAsync("Customer", cancellationToken);

            // Tự động lấy 3 số cuối từ Phone nếu PhoneLastThreeDigits chưa được cung cấp
            var phoneLastThreeDigits = !string.IsNullOrEmpty(request.PhoneLastThreeDigits)
                ? request.PhoneLastThreeDigits
                : Partner.ExtractPhoneLastThreeDigits(request.Phone);

            var partner = new Partner
            {
                Name = request.Name,
                Phone = request.Phone,
                PhoneLastThreeDigits = phoneLastThreeDigits,
                Notes = request.Notes,
                Address = request.Address,
                DateOfBirth = request.DateOfBirth,
                CityCode = request.CityCode,
                CityName = request.CityName,
                DistrictCode = request.DistrictCode,
                DistrictName = request.DistrictName,
                WardCode = request.WardCode,
                WardName = request.WardName,
                // CompanyId do write guard (TenantIsolationInterceptor) tự gán từ ITenantContext.
                // Theo mô hình Odoo: customer chỉ là partner với cờ IsCustomer
                IsCustomer = true,
                IsCompany = request.IsCompany,
                Ref = partnerRef,
                NameNoSign = string.Empty,
                UserId = null // Không liên kết user
            };

            await _partnerService.CreateAsync(partner);
            return Unit.Value;
        }
    }
}
