using System;
using Application.DTOs;
using Application.Services.Abstractions;
using Domain.Interfaces;
using LHK.Share.Exceptions;
using MediatR;

namespace Domain.Services.Queries
{
	public class GetPageServiceQuery : IRequest<PagedResult<ServiceDto>>
	{
		public int Limit { get; set; }
		public int Offset { get; set; }
		public string? Search { get; set; }
	}

	class GetPageServiceQueryHandler : IRequestHandler<GetPageServiceQuery, PagedResult<ServiceDto>>
	{
		private readonly IServiceReadService _serviceReadService;
		private readonly IWorkContext _workContext;

		public GetPageServiceQueryHandler(IServiceReadService serviceReadService, IWorkContext workContext)
		{
			_serviceReadService = serviceReadService;
			_workContext = workContext;
		}

		public async Task<PagedResult<ServiceDto>> Handle(GetPageServiceQuery request, CancellationToken cancellationToken)
		{
			var companyId = _workContext.CompanyId;
			if (companyId == null)
				throw new UserFriendlyException("Không xác định được cửa hàng của người dùng.", "COMPANY_NOT_FOUND");

			return await _serviceReadService.GetServicesAsync(
				companyId.Value,
				request.Limit,
				request.Offset,
				request.Search,
				cancellationToken);
		}
	}

	public class ServiceDto
	{
		public Guid Id { get; set; }
		public string Name { get; set; }
		public decimal UnitPrice { get; set; }
		public string UnitOfMeasure { get; set; }
		public bool IsWeightBased { get; set; }
		public decimal? MinimumWeight { get; set; }
		public decimal? MinimumPrice { get; set; }
		public string Description { get; set; }
		public string DefaultCode { get; set; }
		public bool Active { get; set; }
	}
}
