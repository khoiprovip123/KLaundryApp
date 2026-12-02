using System;
using System.Threading;
using System.Threading.Tasks;
using Application.DTOs;
using Application.Payments.Abstractions;
using MediatR;

namespace Application.Payments.Queries
{
    public class GetPaymentsQuery : IRequest<PagedResult<PaymentDto>>
    {
        public int Limit { get; set; }
        public int Offset { get; set; }
        public Guid? OrderId { get; set; }
        public Guid? PartnerId { get; set; }
        public string? Search { get; set; }
        public DateTime? DateFrom { get; set; }
        public DateTime? DateTo { get; set; }
    }

    class GetPaymentsQueryHandler : IRequestHandler<GetPaymentsQuery, PagedResult<PaymentDto>>
    {
        private readonly IPaymentReadService _paymentReadService;

        public GetPaymentsQueryHandler(IPaymentReadService paymentReadService)
        {
            _paymentReadService = paymentReadService;
        }

        public async Task<PagedResult<PaymentDto>> Handle(GetPaymentsQuery request, CancellationToken cancellationToken)
        {
            return await _paymentReadService.GetPaymentsAsync(
                request.Limit,
                request.Offset,
                request.OrderId,
                request.PartnerId,
                request.Search,
                request.DateFrom,
                request.DateTo,
                cancellationToken);
        }
    }
}
