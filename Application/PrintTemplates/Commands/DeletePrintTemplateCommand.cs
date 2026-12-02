using LHK.Share.Exceptions;
using Domain.Service;
using MediatR;
using System;
using System.Threading;
using System.Threading.Tasks;

namespace Application.PrintTemplates.Commands
{
    public class DeletePrintTemplateCommand : IRequest
    {
        public Guid Id { get; set; }
    }

    public class DeletePrintTemplateCommandHandler : IRequestHandler<DeletePrintTemplateCommand>
    {
        private readonly IPrintTemplateService _templateService;

        public DeletePrintTemplateCommandHandler(
            IPrintTemplateService templateService)
        {
            _templateService = templateService;
        }

        public async Task Handle(DeletePrintTemplateCommand request, CancellationToken cancellationToken)
        {
            // GetByIdAsync đi qua repository có global query filter (company hiện tại + global).
            // Sửa/xóa template global của company khác đã bị write guard (SaveChanges) chặn.
            var template = await _templateService.GetByIdAsync(request.Id);
            if (template == null)
            {
                throw new UserFriendlyException("Template không tồn tại.");
            }

            await _templateService.DeleteAsync(template);
        }
    }
}

