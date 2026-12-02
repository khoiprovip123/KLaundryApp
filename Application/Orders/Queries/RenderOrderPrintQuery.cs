using LHK.Share.Exceptions;
using Application.DTOs;
using Application.Orders.Abstractions;
using Application.PrintTemplates.Abstractions;
using Domain.Interfaces;
using MediatR;
using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace Application.Orders.Queries
{
    public class RenderOrderPrintQuery : IRequest<PrintTemplatePreviewDto>
    {
        public Guid OrderId { get; set; }
        public string PrintType { get; set; } = "Receive";
        public Guid? TemplateId { get; set; }
    }

    public class RenderOrderPrintQueryHandler : IRequestHandler<RenderOrderPrintQuery, PrintTemplatePreviewDto>
    {
        private readonly IOrderReadService _orderReadService;
        private readonly IPrintTemplateReadService _templateReadService;
        private readonly IOrderPrintRenderer _renderer;
        private readonly IWorkContext _workContext;

        public RenderOrderPrintQueryHandler(
            IOrderReadService orderReadService,
            IPrintTemplateReadService templateReadService,
            IOrderPrintRenderer renderer,
            IWorkContext workContext)
        {
            _orderReadService = orderReadService;
            _templateReadService = templateReadService;
            _renderer = renderer;
            _workContext = workContext;
        }

        public async Task<PrintTemplatePreviewDto> Handle(RenderOrderPrintQuery request, CancellationToken cancellationToken)
        {
            var companyId = _workContext?.CompanyId;
            if (companyId == null)
            {
                throw new UserFriendlyException("Không xác định được cửa hàng của người dùng.");
            }

            // Lấy template
            PrintTemplateDto? template;
            if (request.TemplateId.HasValue)
            {
                template = await _templateReadService.GetPrintTemplateByIdAsync(request.TemplateId.Value, cancellationToken);
            }
            else
            {
                template = await _templateReadService.GetActiveDefaultTemplateAsync(request.PrintType, cancellationToken);
            }

            if (template == null)
            {
                throw new UserFriendlyException("Không tìm thấy template để in.");
            }

            // Dữ liệu đơn hàng (null khi không tồn tại; global filter loại đơn khác cửa hàng)
            var orderData = await _orderReadService.GetOrderPrintDataAsync(request.OrderId, cancellationToken);
            if (orderData == null)
            {
                throw new UserFriendlyException("Đơn hàng không tồn tại.");
            }

            orderData.PrintType = request.PrintType;
            // Giữ công thức cũ của handler này: total = Sum(Quantity * UnitPrice)
            orderData.TotalAmount = orderData.Items.Sum(i => i.Quantity * i.UnitPrice);
            orderData.RemainingAmount = orderData.TotalAmount - orderData.PaidAmount;

            // Render template với dữ liệu
            var renderedHtml = _renderer.Render(template.HtmlTemplate, orderData, template.CssStyles);

            return new PrintTemplatePreviewDto
            {
                TemplateId = template.Id,
                TemplateName = template.Name,
                RenderedHtml = renderedHtml
            };
        }
    }
}
