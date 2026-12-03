using Application.DTOs;
using Application.Refunds.Abstractions;
using MediatR;
using System;
using System.Threading;
using System.Threading.Tasks;

namespace Application.Refunds.Queries
{
    public class GetRefundsQuery : IRequest<PagedResult<RefundDto>>
    {
        public int Limit { get; set; } = 20;
        public int Offset { get; set; }
        public Guid? OrderId { get; set; }
        public Guid? PartnerId { get; set; }
        public string? Status { get; set; }
        public DateTime? DateFrom { get; set; }
        public DateTime? DateTo { get; set; }
        public string? Search { get; set; }
    }

    public class GetRefundsQueryHandler : IRequestHandler<GetRefundsQuery, PagedResult<RefundDto>>
    {
        private readonly IRefundReadService _readService;

        public GetRefundsQueryHandler(IRefundReadService readService) => _readService = readService;

        public Task<PagedResult<RefundDto>> Handle(GetRefundsQuery request, CancellationToken cancellationToken)
            => _readService.GetRefundsAsync(request.Limit, request.Offset, request.OrderId, request.PartnerId,
                request.Status, request.DateFrom, request.DateTo, request.Search, cancellationToken);
    }
}
