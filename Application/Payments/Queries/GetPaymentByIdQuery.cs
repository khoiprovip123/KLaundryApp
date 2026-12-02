using System;
using System.Threading;
using System.Threading.Tasks;
using Application.DTOs;
using Application.Payments.Abstractions;
using Domain.Interfaces;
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
        private readonly IWorkContext _workContext;

        public GetPaymentByIdQueryHandler(IPaymentReadService paymentReadService, IWorkContext workContext)
        {
            _paymentReadService = paymentReadService;
            _workContext = workContext;
        }

        public async Task<PaymentDto> Handle(GetPaymentByIdQuery request, CancellationToken cancellationToken)
        {
            var companyId = _workContext.CompanyId;
            if (companyId == null)
                throw new UserFriendlyException("Không xác định được cửa hàng của người dùng.", "COMPANY_NOT_FOUND");

            var payment = await _paymentReadService.GetPaymentByIdAsync(companyId.Value, request.Id, cancellationToken);

            // Service đã lọc theo company; payment khác company cũng trả null nên chỉ còn nhánh NOT_FOUND.
            if (payment == null)
                throw new UserFriendlyException("Thanh toán không tồn tại.", "PAYMENT_NOT_FOUND");

            return payment;
        }
    }
}
