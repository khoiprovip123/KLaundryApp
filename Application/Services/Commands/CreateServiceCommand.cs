using Domain.Entity;
using Domain.Interfaces;
using Domain.Service;
using LHK.Share.Exceptions;
using MediatR;
using ServiceEntity = Domain.Entity.Service;
using IServiceService = Domain.Service.IServiceService;

namespace Application.Services.Commands
{
	public class CreateServiceCommand : IRequest<Unit>
	{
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

	public class CreateServiceCommandHandler : IRequestHandler<CreateServiceCommand, Unit>
	{
		private readonly IServiceService _serviceService;
		private readonly IIRSequenceService _sequenceService;

		public CreateServiceCommandHandler(IServiceService serviceService, IIRSequenceService sequenceService)
		{
			_serviceService = serviceService;
			_sequenceService = sequenceService;
		}

		public async Task<Unit> Handle(CreateServiceCommand request, CancellationToken cancellationToken)
		{
			// Tự động sinh mã dịch vụ (company lấy từ tenant context trong sequence service)
			var serviceCode = await _sequenceService.GetNextRefAsync("Service", cancellationToken);

			var service = new ServiceEntity
			{
				Name = request.Name,
				UnitPrice = request.UnitPrice,
				UnitOfMeasure = request.UnitOfMeasure ?? "kg",
				IsWeightBased = request.IsWeightBased,
				MinimumWeight = request.MinimumWeight,
				MinimumPrice = request.MinimumPrice,
				Description = request.Description ?? string.Empty,
				CategoryId = request.CategoryId,
				ImageName = request.ImageName,
				DefaultCode = serviceCode,
				Active = request.Active
				// CompanyId do write guard (TenantIsolationInterceptor) tự gán từ ITenantContext.
			};

			await _serviceService.CreateAsync(service);
			return Unit.Value;
		}
	}
}

