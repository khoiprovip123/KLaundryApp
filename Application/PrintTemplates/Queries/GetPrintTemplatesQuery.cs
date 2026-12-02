using Application.DTOs;
using Application.PrintTemplates.Abstractions;
using Domain.Interfaces;
using LHK.Share.Exceptions;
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
        private readonly IWorkContext _workContext;

        public GetPrintTemplatesQueryHandler(
            IPrintTemplateReadService printTemplateReadService,
            IWorkContext workContext)
        {
            _printTemplateReadService = printTemplateReadService;
            _workContext = workContext;
        }

        public async Task<List<PrintTemplateDto>> Handle(GetPrintTemplatesQuery request, CancellationToken cancellationToken)
        {
            var companyId = _workContext.CompanyId;
            if (companyId == null)
                throw new UserFriendlyException("Không xác định được cửa hàng của người dùng.", "COMPANY_NOT_FOUND");

            return await _printTemplateReadService.GetPrintTemplatesAsync(
                companyId.Value,
                request.TemplateType,
                cancellationToken);
        }
    }
}
