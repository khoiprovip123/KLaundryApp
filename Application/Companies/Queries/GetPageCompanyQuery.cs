using Application.Companies.Abstractions;
using Application.DTOs;
using MediatR;

namespace Application.Companies.Queries
{
	public class GetPageCompanyQuery : IRequest<PagedResult<CompanyDto>>
	{
		public int Limit { get; set; }
		public int Offset { get; set; }
	}

	class GetPageCompanyQueryHandler : IRequestHandler<GetPageCompanyQuery, PagedResult<CompanyDto>>
	{
		private readonly ICompanyReadService _companyReadService;
		public GetPageCompanyQueryHandler(ICompanyReadService companyReadService)
		{
			_companyReadService = companyReadService;
		}
		public async Task<PagedResult<CompanyDto>> Handle(GetPageCompanyQuery request, CancellationToken cancellationToken)
		{
			return await _companyReadService.GetCompaniesAsync(
				request.Limit,
				request.Offset,
				cancellationToken);
		}
	}

	public class CompanyDto
	{
		public Guid Id { get; set; }
		public string CompanyName { get; set; }
		public string OwnerName { get; set; }
		public string Phone { get; set; }
		public DateTime SubscriptionStartDate { get; set; }
		public DateTime? PeriodLockDate { get; set; }
		public bool Active { get; set; }
	}
}
