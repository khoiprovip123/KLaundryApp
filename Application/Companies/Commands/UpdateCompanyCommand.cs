using LHK.Share.Exceptions;
using Application.Common.Abstractions;
using Domain.Service;
using MediatR;

namespace Application.Companies.Commands
{
	public class UpdateCompanyCommand : IRequest<Unit>
	{
		public Guid Id { get; set; }
		public string CompanyName { get; set; }
		public string OwnerName { get; set; }
		public string Phone { get; set; }
		public DateTime SubscriptionStartDate { get; set; }
		public DateTime? PeriodLockDate { get; set; }
		public bool Active { get; set; }
	}

	public class UpdateCompanyCommandHandler : IRequestHandler<UpdateCompanyCommand, Unit>
	{
		private readonly ICompanyService _companyService;
		private readonly IRefreshTokenService _refreshTokenService;
		public UpdateCompanyCommandHandler(ICompanyService companyService, IRefreshTokenService refreshTokenService)
		{
			_companyService = companyService;
			_refreshTokenService = refreshTokenService;
		}

		public async Task<Unit> Handle(UpdateCompanyCommand request, CancellationToken cancellationToken)
		{
			var company = await _companyService.GetByIdAsync(request.Id);
			if (company == null)
				throw new UserFriendlyException("Company không tồn tại");

			company.UpdateInfo(
				request.CompanyName,
				request.OwnerName,
				request.Phone,
				request.SubscriptionStartDate,
				request.PeriodLockDate,
				request.Active);

			await _companyService.UpdateAsync(company);

			// Tắt hoạt động hoặc đã hết hạn → thu hồi refresh token của mọi user trong cửa hàng.
			// Access token hết hiệu lực ngay ở request kế tiếp nhờ check company trong AppJwtBearerEvents.
			if (!company.Active || (company.PeriodLockDate.HasValue && company.PeriodLockDate.Value < DateTime.UtcNow))
				await _refreshTokenService.RevokeAllForCompanyAsync(company.Id);

			return Unit.Value;
		}
	}
}

