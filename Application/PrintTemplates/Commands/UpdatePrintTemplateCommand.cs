using LHK.Share.Exceptions;
using Domain.Entity;
using Domain.Interfaces;
using Domain.Service;
using MediatR;
using System;
using System.Threading;
using System.Threading.Tasks;

namespace Application.PrintTemplates.Commands
{
    public class UpdatePrintTemplateCommand : IRequest
    {
        public Guid Id { get; set; }
        public string Name { get; set; }
        public string TemplateType { get; set; }
        public string HtmlTemplate { get; set; }
        public string CssStyles { get; set; }
        public bool IsActive { get; set; }
        public bool IsDefault { get; set; }
        public string Description { get; set; }
    }

    public class UpdatePrintTemplateCommandHandler : IRequestHandler<UpdatePrintTemplateCommand>
    {
        private readonly IPrintTemplateService _templateService;
        private readonly IAsyncRepository<PrintTemplate> _templateRepository;
        private readonly IWorkContext _workContext;

        public UpdatePrintTemplateCommandHandler(
            IPrintTemplateService templateService,
            IAsyncRepository<PrintTemplate> templateRepository,
            IWorkContext workContext)
        {
            _templateService = templateService;
            _templateRepository = templateRepository;
            _workContext = workContext;
        }

        public async Task Handle(UpdatePrintTemplateCommand request, CancellationToken cancellationToken)
        {
            // GetByIdAsync đi qua repository có global query filter (company hiện tại + global).
            var template = await _templateService.GetByIdAsync(request.Id);
            if (template == null)
            {
                throw new UserFriendlyException("Template không tồn tại.");
            }

            // CompanyId chỉ còn dùng để xác định phạm vi template default cùng loại (own vs global).
            var companyId = _workContext?.CompanyId;

            // Nếu set làm default, bỏ default của các template khác cùng loại
            if (request.IsDefault && !template.IsDefault)
            {
                var existingTemplates = await _templateRepository.SearchAsync(t =>
                    t.Id != request.Id &&
                    t.TemplateType == request.TemplateType &&
                    t.IsDefault &&
                    (companyId == null ? t.CompanyId == null : t.CompanyId == companyId));

                foreach (var existingTemplate in existingTemplates)
                {
                    existingTemplate.IsDefault = false;
                    await _templateService.UpdateAsync(existingTemplate);
                }
            }

            template.UpdateDetails(
                request.Name,
                request.TemplateType,
                request.HtmlTemplate,
                request.CssStyles,
                request.IsActive,
                request.IsDefault,
                request.Description);

            await _templateService.UpdateAsync(template);
        }
    }
}

