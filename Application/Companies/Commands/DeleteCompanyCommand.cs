using LHK.Share.Exceptions;
using Application.Common.Abstractions;
using Domain.Service;
using MediatR;

namespace Application.Companies.Commands
{
	public class DeleteCompanyCommand : IRequest<Unit>
	{
		public Guid Id { get; set; }
	}

	public class DeleteCompanyCommandHandler : IRequestHandler<DeleteCompanyCommand, Unit>
	{
		private readonly ICompanyService _companyService;
		private readonly IRefreshTokenService _refreshTokenService;
		public DeleteCompanyCommandHandler(ICompanyService companyService, IRefreshTokenService refreshTokenService)
		{
			_companyService = companyService;
			_refreshTokenService = refreshTokenService;
		}

		public async Task<Unit> Handle(DeleteCompanyCommand request, CancellationToken cancellationToken)
		{
			var company = await _companyService.GetByIdAsync(request.Id);
			if (company == null)
				throw new UserFriendlyException("Company không tồn tại");

			// Soft delete: đặt Active = false để tránh lỗi FK
			company.Deactivate();
			await _companyService.UpdateAsync(company);

			// Huỷ toàn bộ session của cửa hàng (refresh token) — access token bị chặn ở request kế tiếp.
			await _refreshTokenService.RevokeAllForCompanyAsync(company.Id);

			return Unit.Value;
		}
	}
}

