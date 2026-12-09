using LHK.Share.Exceptions;
using Domain.Service;
using MediatR;

namespace Application.Services.Commands
{
	public class UpdateServiceCommand : IRequest<Unit>
	{
		public Guid Id { get; set; }
		public string Name { get; set; } = string.Empty;
		public decimal UnitPrice { get; set; }
		public string UnitOfMeasure { get; set; } = "kg";
		public bool IsWeightBased { get; set; } = false;
		public decimal? MinimumWeight { get; set; }
		public decimal? MinimumPrice { get; set; }
		public string? Description { get; set; }
		public Guid? CategoryId { get; set; }
		public string? ImageName { get; set; }
		public bool Active { get; set; } = true;
	}

	public class UpdateServiceCommandHandler : IRequestHandler<UpdateServiceCommand, Unit>
	{
		private readonly IServiceService _serviceService;
		public UpdateServiceCommandHandler(IServiceService serviceService)
		{
			_serviceService = serviceService;
		}

		public async Task<Unit> Handle(UpdateServiceCommand request, CancellationToken cancellationToken)
		{
			var service = await _serviceService.GetByIdAsync(request.Id);
			if (service == null) throw new UserFriendlyException("Dịch vụ không tồn tại");

			// Không cho phép sửa mã dịch vụ - UpdateDetails giữ nguyên DefaultCode
			service.UpdateDetails(
				request.Name,
				request.UnitPrice,
				request.UnitOfMeasure,
				request.IsWeightBased,
				request.MinimumWeight,
				request.MinimumPrice,
				request.Description,
				request.CategoryId,
				request.ImageName);

			service.SetActive(request.Active);

			await _serviceService.UpdateAsync(service);
			return Unit.Value;
		}
	}
}

