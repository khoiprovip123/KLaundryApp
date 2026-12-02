using Application.DTOs;
using Application.Orders.Abstractions;
using Domain.Interfaces;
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
        private readonly IWorkContext _workContext;

        public GetOrderByIdQueryHandler(IOrderReadService orderReadService, IWorkContext workContext)
        {
            _orderReadService = orderReadService;
            _workContext = workContext;
        }

        public async Task<OrderDto> Handle(GetOrderByIdQuery request, CancellationToken cancellationToken)
        {
            var companyId = _workContext.CompanyId;
            if (companyId == null)
                throw new UserFriendlyException("Không xác định được cửa hàng của người dùng.", "COMPANY_NOT_FOUND");

            var order = await _orderReadService.GetOrderByIdAsync(companyId.Value, request.Id, cancellationToken);

            // null cho cả "không tồn tại" và "khác company" để không lộ tồn tại cross-tenant.
            if (order == null)
                throw new UserFriendlyException("Đơn hàng không tồn tại.", "ORDER_NOT_FOUND");

            return order;
        }
    }
}
