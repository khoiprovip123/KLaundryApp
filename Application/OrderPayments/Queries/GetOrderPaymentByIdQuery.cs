using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Application.DTOs;
using Application.Payments.Abstractions;
using MediatR;

namespace Application.OrderPayments.Queries
{
    public class GetOrderPaymentByIdQuery : IRequest<IEnumerable<PaymentDto>>
    {
        public Guid OrderId { get; set; }
    }

    class GetOrderPaymentByIdQueryHandler : IRequestHandler<GetOrderPaymentByIdQuery, IEnumerable<PaymentDto>>
    {
        private readonly IPaymentReadService _paymentReadService;

        public GetOrderPaymentByIdQueryHandler(IPaymentReadService paymentReadService)
        {
            _paymentReadService = paymentReadService;
        }

        public async Task<IEnumerable<PaymentDto>> Handle(GetOrderPaymentByIdQuery request, CancellationToken cancellationToken)
        {
            return await _paymentReadService.GetOrderPaymentsAsync(request.OrderId, cancellationToken);
        }
    }
}
