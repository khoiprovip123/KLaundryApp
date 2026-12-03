using Domain.Service;
using LHK.Share.Exceptions;
using MediatR;

namespace Application.Partners.Commands
{
	public class UpdatePartnerCommand : IRequest<Unit>
	{
		public Guid Id { get; set; }
		public required string Name { get; set; }
		public required string Phone { get; set; }
        public string? PhoneLastThreeDigits { get; set; }
        public string? Notes { get; set; }
		public string? Address { get; set; }
		public string? CityCode { get; set; }
		public string? CityName { get; set; }
		public string? DistrictCode { get; set; }
		public string? DistrictName { get; set; }
		public string? WardCode { get; set; }
		public string? WardName { get; set; }
		public bool Active { get; set; } = true;
		public DateTime? DateOfBirth { get; set; }
	}

	public class UpdatePartnerCommandHandler : IRequestHandler<UpdatePartnerCommand, Unit>
	{
		private readonly IPartnerService _partnerService;
		public UpdatePartnerCommandHandler(IPartnerService partnerService)
		{
			_partnerService = partnerService;
		}

		public async Task<Unit> Handle(UpdatePartnerCommand request, CancellationToken cancellationToken)
		{
			var partner = await _partnerService.GetByIdAsync(request.Id);
            if (partner == null) throw new UserFriendlyException("Khách hàng không tồn tại", "PARTNER_NOT_FOUND");

            partner.UpdateContactInfo(
                request.Name,
                request.Phone,
                request.PhoneLastThreeDigits,
                request.Notes,
                request.Address,
                request.CityCode,
                request.CityName,
                request.DistrictCode,
                request.DistrictName,
                request.WardCode,
                request.WardName,
                request.DateOfBirth);

            partner.SetActive(request.Active);

			await _partnerService.UpdateAsync(partner);
			return Unit.Value;
		}
	}
}


