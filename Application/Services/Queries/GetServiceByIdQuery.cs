using System;
using Application.Services.Abstractions;
using LHK.Share.Exceptions;
using MediatR;

namespace Application.Services.Queries
{
	public class GetServiceByIdQuery : IRequest<ServiceDto>
	{
		public Guid Id { get; set; }
	}

	class GetServiceByIdQueryHandler : IRequestHandler<GetServiceByIdQuery, ServiceDto>
	{
		private readonly IServiceReadService _serviceReadService;

		public GetServiceByIdQueryHandler(IServiceReadService serviceReadService)
		{
			_serviceReadService = serviceReadService;
		}

		public async Task<ServiceDto> Handle(GetServiceByIdQuery request, CancellationToken cancellationToken)
		{
			var service = await _serviceReadService.GetServiceByIdAsync(request.Id, cancellationToken);

			// Global query filter đã lọc theo company; service khác company cũng trả null nên chỉ còn nhánh NOT_FOUND.
			if (service == null)
				throw new UserFriendlyException("Dịch vụ không tồn tại", "SERVICE_NOT_FOUND");

			return service;
		}
	}
}
