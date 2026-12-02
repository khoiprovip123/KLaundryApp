using LHK.Share.Exceptions;
using Application.DTOs;
using Application.PrintTemplates.Abstractions;
using MediatR;

namespace Application.PrintTemplates.Queries
{
    public class GetPrintTemplateByIdQuery : IRequest<PrintTemplateDto>
    {
        public Guid Id { get; set; }
    }

    public class GetPrintTemplateByIdQueryHandler : IRequestHandler<GetPrintTemplateByIdQuery, PrintTemplateDto>
    {
        private readonly IPrintTemplateReadService _printTemplateReadService;

        public GetPrintTemplateByIdQueryHandler(IPrintTemplateReadService printTemplateReadService)
        {
            _printTemplateReadService = printTemplateReadService;
        }

        public async Task<PrintTemplateDto> Handle(GetPrintTemplateByIdQuery request, CancellationToken cancellationToken)
        {
            var template = await _printTemplateReadService.GetPrintTemplateByIdAsync(request.Id, cancellationToken);
            if (template == null)
            {
                throw new UserFriendlyException("Template không tồn tại.");
            }

            return template;
        }
    }
}
