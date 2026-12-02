using Application.DTOs;
using Application.Orders.Abstractions;
using LHK.Share.Exceptions;
using MediatR;
using System;
using System.Threading;
using System.Threading.Tasks;

namespace Application.Orders.Queries
{
    public class GetOrderPrintQuery : IRequest<OrderPrintDto>
    {
        // Giữ cho API contract; cách ly tenant do global query filter, không dùng giá trị này.
        public Guid CompanyId { get; set; }
        public Guid OrderId { get; set; }
        public string PrintType { get; set; } = "Receive"; // "Receive" hoặc "Delivery"
    }

    public class GetOrderPrintQueryHandler : IRequestHandler<GetOrderPrintQuery, OrderPrintDto>
    {
        private readonly IOrderReadService _orderReadService;

        public GetOrderPrintQueryHandler(
            IOrderReadService orderReadService)
        {
            _orderReadService = orderReadService;
        }

        public async Task<OrderPrintDto> Handle(GetOrderPrintQuery request, CancellationToken cancellationToken)
        {
            var data = await _orderReadService.GetOrderPrintDataAsync(request.OrderId, cancellationToken);
            if (data == null)
                throw new UserFriendlyException("Đơn hàng không tồn tại.", "ORDER_NOT_FOUND");

            data.PrintType = request.PrintType;
            return data;
        }
    }
}
