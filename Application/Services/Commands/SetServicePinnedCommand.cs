using Domain.Service;
using LHK.Share.Exceptions;
using MediatR;
using System;
using System.Threading;
using System.Threading.Tasks;

namespace Application.Services.Commands
{
	/// <summary>Đặt/bỏ ghim dịch vụ hay dùng (hiển thị đầu trang tạo đơn).</summary>
	public class SetServicePinnedCommand : IRequest<Unit>
	{
		public Guid Id { get; set; }
		public bool IsPinned { get; set; }
	}

	public class SetServicePinnedCommandHandler : IRequestHandler<SetServicePinnedCommand, Unit>
	{
		private readonly IServiceService _serviceService;

		public SetServicePinnedCommandHandler(IServiceService serviceService)
		{
			_serviceService = serviceService;
		}

		public async Task<Unit> Handle(SetServicePinnedCommand request, CancellationToken cancellationToken)
		{
			var service = await _serviceService.GetByIdAsync(request.Id);
			if (service == null) throw new UserFriendlyException("Dịch vụ không tồn tại");

			service.SetPinned(request.IsPinned);
			await _serviceService.UpdateAsync(service);
			return Unit.Value;
		}
	}
}
