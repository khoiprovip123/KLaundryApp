using Domain.Entity;
using Domain.Service;
using MediatR;
using System;
using System.Threading.Tasks;

namespace Application.Payments.Commands
{
    public class DeletePaymentCommand : IRequest<Unit>
    {
        public Guid Id { get; set; }
    }

    public class DeletePaymentCommandHandler : IRequestHandler<DeletePaymentCommand, Unit>
    {
        private readonly IPaymentService _paymentService;

        public DeletePaymentCommandHandler(IPaymentService paymentService)
        {
            _paymentService = paymentService;
        }

        public async Task<Unit> Handle(DeletePaymentCommand request, CancellationToken cancellationToken)
        {
            await _paymentService.DeletePaymentAsync(request.Id, cancellationToken);

            return Unit.Value;
        }
    }
}

