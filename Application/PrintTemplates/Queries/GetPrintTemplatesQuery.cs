using Application.DTOs;
using Application.PrintTemplates.Abstractions;
using MediatR;

namespace Application.PrintTemplates.Queries
{
    public class GetPrintTemplatesQuery : IRequest<List<PrintTemplateDto>>
    {
        public string? TemplateType { get; set; }
    }

    public class GetPrintTemplatesQueryHandler : IRequestHandler<GetPrintTemplatesQuery, List<PrintTemplateDto>>
    {
        private readonly IPrintTemplateReadService _printTemplateReadService;

        public GetPrintTemplatesQueryHandler(
            IPrintTemplateReadService printTemplateReadService)
        {
            _printTemplateReadService = printTemplateReadService;
        }

        public async Task<List<PrintTemplateDto>> Handle(GetPrintTemplatesQuery request, CancellationToken cancellationToken)
        {
            return await _printTemplateReadService.GetPrintTemplatesAsync(
                request.TemplateType,
                cancellationToken);
        }
    }
}
