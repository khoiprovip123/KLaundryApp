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
        private readonly IWorkContext _workContext;

        public GetPaymentsQueryHandler(IPaymentReadService paymentReadService, IWorkContext workContext)
        {
            _paymentReadService = paymentReadService;
            _workContext = workContext;
        }

        public async Task<PagedResult<PaymentDto>> Handle(GetPaymentsQuery request, CancellationToken cancellationToken)
        {
            // Fail-closed: chỉ trả thanh toán của cửa hàng trong token, không tin CompanyId từ client.
            var companyId = _workContext.CompanyId;
            if (companyId == null)
                throw new UserFriendlyException("Không xác định được cửa hàng của người dùng.", "COMPANY_NOT_FOUND");

            return await _paymentReadService.GetPaymentsAsync(
                companyId.Value,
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
