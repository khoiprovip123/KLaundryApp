using System;
using Application.Services.Abstractions;
using Domain.Interfaces;
using LHK.Share.Exceptions;
using MediatR;

namespace Domain.Services.Queries
{
	public class GetServiceByIdQuery : IRequest<ServiceDto>
	{
		public Guid Id { get; set; }
	}

	class GetServiceByIdQueryHandler : IRequestHandler<GetServiceByIdQuery, ServiceDto>
	{
		private readonly IServiceReadService _serviceReadService;
		private readonly IWorkContext _workContext;

		public GetServiceByIdQueryHandler(IServiceReadService serviceReadService, IWorkContext workContext)
		{
			_serviceReadService = serviceReadService;
			_workContext = workContext;
		}

		public async Task<ServiceDto> Handle(GetServiceByIdQuery request, CancellationToken cancellationToken)
		{
			var companyId = _workContext.CompanyId;
			if (companyId == null)
				throw new UserFriendlyException("Không xác định được cửa hàng của người dùng.", "COMPANY_NOT_FOUND");

			var service = await _serviceReadService.GetServiceByIdAsync(companyId.Value, request.Id, cancellationToken);

			// Service đã lọc theo company; service khác company cũng trả null nên chỉ còn nhánh NOT_FOUND.
			if (service == null)
				throw new UserFriendlyException("Dịch vụ không tồn tại", "SERVICE_NOT_FOUND");

			return service;
		}
	}
}
