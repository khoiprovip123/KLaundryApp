using System;
using System.Threading;
using System.Threading.Tasks;
using Application.DTOs;
using Application.Payments.Abstractions;
using LHK.Share.Exceptions;
using MediatR;

namespace Application.Payments.Queries
{
    public class GetPaymentByIdQuery : IRequest<PaymentDto>
    {
        public Guid Id { get; set; }
    }

    class GetPaymentByIdQueryHandler : IRequestHandler<GetPaymentByIdQuery, PaymentDto>
    {
        private readonly IPaymentReadService _paymentReadService;

        public GetPaymentByIdQueryHandler(IPaymentReadService paymentReadService)
        {
            _paymentReadService = paymentReadService;
        }

        public async Task<PaymentDto> Handle(GetPaymentByIdQuery request, CancellationToken cancellationToken)
        {
            var payment = await _paymentReadService.GetPaymentByIdAsync(request.Id, cancellationToken);

            if (payment == null)
                throw new UserFriendlyException("Thanh toán không tồn tại.", "PAYMENT_NOT_FOUND");

            return payment;
        }
    }
}
