using Application.DTOs;
using Application.Orders.Abstractions;
using LHK.Share.Exceptions;
using MediatR;

namespace Application.Orders.Queries
{
    public class GetOrderByIdQuery : IRequest<OrderDto>
    {
        public Guid Id { get; set; }
    }

    class GetOrderByIdQueryHandler : IRequestHandler<GetOrderByIdQuery, OrderDto>
    {
        private readonly IOrderReadService _orderReadService;

        public GetOrderByIdQueryHandler(IOrderReadService orderReadService)
        {
            _orderReadService = orderReadService;
        }

        public async Task<OrderDto> Handle(GetOrderByIdQuery request, CancellationToken cancellationToken)
        {
            var order = await _orderReadService.GetOrderByIdAsync(request.Id, cancellationToken);

            if (order == null)
                throw new UserFriendlyException("Đơn hàng không tồn tại.", "ORDER_NOT_FOUND");

            return order;
        }
    }
}
