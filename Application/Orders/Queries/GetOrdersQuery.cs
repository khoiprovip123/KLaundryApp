using Application.DTOs;
using Application.Orders.Abstractions;
using Domain.Interfaces;
using LHK.Share.Exceptions;
using MediatR;

namespace Application.Orders.Queries
{
    public class GetOrdersQuery : IRequest<PagedResult<OrderDto>>
    {
        // Giữ cho API contract; handler bỏ qua và dùng CompanyId từ work context.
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
        private readonly IWorkContext _workContext;

        public GetOrdersQueryHandler(IOrderReadService orderReadService, IWorkContext workContext)
        {
            _orderReadService = orderReadService;
            _workContext = workContext;
        }

        public async Task<PagedResult<OrderDto>> Handle(GetOrdersQuery request, CancellationToken cancellationToken)
        {
            var companyId = _workContext.CompanyId;
            if (companyId == null)
                throw new UserFriendlyException("Không xác định được cửa hàng của người dùng.", "COMPANY_NOT_FOUND");

            return await _orderReadService.GetOrdersAsync(
                companyId.Value,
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
