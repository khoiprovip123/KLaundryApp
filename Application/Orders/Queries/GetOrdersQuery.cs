using Application.DTOs;
using Application.Orders.Abstractions;
using MediatR;

namespace Application.Orders.Queries
{
    public class GetOrdersQuery : IRequest<PagedResult<OrderDto>>
    {
        // Giữ cho API contract; cách ly tenant do global query filter, không dùng giá trị này.
        public Guid CompanyId { get; set; }
        public int Limit { get; set; }
        public int Offset { get; set; }
        public Guid? PartnerId { get; set; }
        public string? Search { get; set; }
        public string? Status { get; set; }
        public DateTime? DateFrom { get; set; }
        public DateTime? DateTo { get; set; }
    }

    class GetOrdersQueryHandler : IRequestHandler<GetOrdersQuery, PagedResult<OrderDto>>
    {
        private readonly IOrderReadService _orderReadService;

        public GetOrdersQueryHandler(IOrderReadService orderReadService)
        {
            _orderReadService = orderReadService;
        }

        public async Task<PagedResult<OrderDto>> Handle(GetOrdersQuery request, CancellationToken cancellationToken)
        {
            return await _orderReadService.GetOrdersAsync(
                request.Limit,
                request.Offset,
                request.PartnerId,
                request.Search,
                request.Status,
                request.DateFrom,
                request.DateTo,
                cancellationToken);
        }
    }
}
