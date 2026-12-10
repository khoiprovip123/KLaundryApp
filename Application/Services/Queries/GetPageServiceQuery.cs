using System;
using Application.DTOs;
using Application.Services.Abstractions;
using MediatR;

namespace Application.Services.Queries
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

		public GetPageServiceQueryHandler(IServiceReadService serviceReadService)
		{
			_serviceReadService = serviceReadService;
		}

		public async Task<PagedResult<ServiceDto>> Handle(GetPageServiceQuery request, CancellationToken cancellationToken)
		{
			return await _serviceReadService.GetServicesAsync(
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
		public string? ImageName { get; set; }
		public Guid? CategoryId { get; set; }
		public string? CategoryName { get; set; }
		public bool IsPinned { get; set; }
		public bool Active { get; set; }
	}
}
