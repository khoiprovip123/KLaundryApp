using Application.DTOs;
using Application.Refunds.Abstractions;
using MediatR;
using System;
using System.Threading;
using System.Threading.Tasks;

namespace Application.Refunds.Queries
{
    public class GetRefundByIdQuery : IRequest<RefundDto?>
    {
        public Guid Id { get; set; }
    }

    public class GetRefundByIdQueryHandler : IRequestHandler<GetRefundByIdQuery, RefundDto?>
    {
        private readonly IRefundReadService _readService;

        public GetRefundByIdQueryHandler(IRefundReadService readService) => _readService = readService;

        public Task<RefundDto?> Handle(GetRefundByIdQuery request, CancellationToken cancellationToken)
            => _readService.GetRefundByIdAsync(request.Id, cancellationToken);
    }
}
