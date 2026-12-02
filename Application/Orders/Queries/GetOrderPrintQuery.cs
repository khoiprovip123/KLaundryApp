using Application.DTOs;
using Application.Orders.Abstractions;
using Domain.Interfaces;
using LHK.Share.Exceptions;
using MediatR;
using System;
using System.Threading;
using System.Threading.Tasks;

namespace Application.Orders.Queries
{
    public class GetOrderPrintQuery : IRequest<OrderPrintDto>
    {
        public Guid CompanyId { get; set; }
        public Guid OrderId { get; set; }
        public string PrintType { get; set; } = "Receive"; // "Receive" hoặc "Delivery"
    }

    public class GetOrderPrintQueryHandler : IRequestHandler<GetOrderPrintQuery, OrderPrintDto>
    {
        private readonly IOrderReadService _orderReadService;
        private readonly IWorkContext _workContext;

        public GetOrderPrintQueryHandler(
            IOrderReadService orderReadService,
            IWorkContext workContext)
        {
            _orderReadService = orderReadService;
            _workContext = workContext;
        }

        public async Task<OrderPrintDto> Handle(GetOrderPrintQuery request, CancellationToken cancellationToken)
        {
            // Fail-closed theo cửa hàng trong token (IWorkContext); bỏ qua request.CompanyId.
            var companyId = _workContext?.CompanyId;
            if (companyId == null)
                throw new UserFriendlyException("Không xác định được cửa hàng của người dùng.", "COMPANY_NOT_FOUND");

            var data = await _orderReadService.GetOrderPrintDataAsync(companyId.Value, request.OrderId, cancellationToken);
            if (data == null)
                throw new UserFriendlyException("Đơn hàng không tồn tại.", "ORDER_NOT_FOUND");

            data.PrintType = request.PrintType;
            return data;
        }
    }
}
