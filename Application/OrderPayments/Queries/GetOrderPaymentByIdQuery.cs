using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Application.DTOs;
using Application.Payments.Abstractions;
using Domain.Interfaces;
using LHK.Share.Exceptions;
using MediatR;

namespace Application.OrderPayment.Queries
{
    public class GetOrderPaymentByIdQuery : IRequest<IEnumerable<PaymentDto>>
    {
        public Guid OrderId { get; set; }
    }

    class GetOrderPaymentByIdQueryHandler : IRequestHandler<GetOrderPaymentByIdQuery, IEnumerable<PaymentDto>>
    {
        private readonly IPaymentReadService _paymentReadService;
        private readonly IWorkContext _workContext;

        public GetOrderPaymentByIdQueryHandler(IPaymentReadService paymentReadService, IWorkContext workContext)
        {
            _paymentReadService = paymentReadService;
            _workContext = workContext;
        }

        public async Task<IEnumerable<PaymentDto>> Handle(GetOrderPaymentByIdQuery request, CancellationToken cancellationToken)
        {
            var companyId = _workContext.CompanyId;
            if (companyId == null)
                throw new UserFriendlyException("Không xác định được cửa hàng của người dùng.", "COMPANY_NOT_FOUND");

            return await _paymentReadService.GetOrderPaymentsAsync(companyId.Value, request.OrderId, cancellationToken);
        }
    }
}
