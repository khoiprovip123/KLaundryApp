using LHK.Share.Exceptions;
using Application.Companies.Abstractions;
using Domain.Entity;
using MediatR;

namespace Application.Companies.Queries
{
	public class GetCompanyByIdQuery : IRequest<Company>
	{
		public Guid Id { get; set; }
	}

	class GetCompanyByIdQueryHandler : IRequestHandler<GetCompanyByIdQuery, Company>
	{
		private readonly ICompanyReadService _companyReadService;
		public GetCompanyByIdQueryHandler(ICompanyReadService companyReadService)
		{
			_companyReadService = companyReadService;
		}

		public async Task<Company> Handle(GetCompanyByIdQuery request, CancellationToken cancellationToken)
		{
			var company = await _companyReadService.GetCompanyByIdAsync(request.Id, cancellationToken);
			if (company == null)
				throw new UserFriendlyException("Company không tồn tại");
			return company;
		}
	}
}
