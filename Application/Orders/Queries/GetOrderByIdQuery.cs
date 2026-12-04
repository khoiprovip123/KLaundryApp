using Application.DTOs;
using Application.Orders.Abstractions;
using MediatR;

namespace Application.Orders.Queries
{
    /// <summary>Trả null cho cả "không tồn tại" lẫn "khác company" (global filter loại trước) — controller map thành 404.</summary>
    public class GetOrderByIdQuery : IRequest<OrderDto?>
    {
        public Guid Id { get; set; }
    }

    public class GetOrderByIdQueryHandler : IRequestHandler<GetOrderByIdQuery, OrderDto?>
    {
        private readonly IOrderReadService _orderReadService;

        public GetOrderByIdQueryHandler(IOrderReadService orderReadService)
        {
            _orderReadService = orderReadService;
        }

        public async Task<OrderDto?> Handle(GetOrderByIdQuery request, CancellationToken cancellationToken)
        {
            // Không throw khi không tìm thấy: lỗi "không tìm thấy" là kết quả nghiệp vụ (→ 404),
            // còn lỗi hệ thống (DB...) vẫn để exception lan lên → 500, không che giấu.
            return await _orderReadService.GetOrderByIdAsync(request.Id, cancellationToken);
        }
    }
}
