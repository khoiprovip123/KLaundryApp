using System;
using System.Threading;
using System.Threading.Tasks;
using Application.Companies.Abstractions;
using Domain.Interfaces;
using MediatR;

namespace Application.Companies.Commands
{
    public class DeleteCompanyDataCommand : IRequest
    {
        public Guid CompanyId { get; set; }
    }

    public class DeleteCompanyDataCommandHandler : IRequestHandler<DeleteCompanyDataCommand>
    {
        private readonly ICompanyDataMaintenanceService _companyDataMaintenanceService;
        private readonly IWorkContext _workContext;

        public DeleteCompanyDataCommandHandler(
            ICompanyDataMaintenanceService companyDataMaintenanceService,
            IWorkContext workContext)
        {
            _companyDataMaintenanceService = companyDataMaintenanceService;
            _workContext = workContext;
        }

        public async Task Handle(DeleteCompanyDataCommand request, CancellationToken cancellationToken)
        {
            var isSuperAdmin = _workContext?.IsSuperAdmin ?? false;
            var currentCompanyId = _workContext?.CompanyId;

            // SuperAdmin (endpoint admin đã authorize riêng) được thao tác cross-tenant;
            // user thường chỉ được xóa dữ liệu của chính company mình.
            if (!isSuperAdmin && currentCompanyId != request.CompanyId)
            {
                throw new UnauthorizedAccessException("Không có quyền xóa dữ liệu của company này.");
            }

            await _companyDataMaintenanceService.DeleteCompanyDataAsync(request.CompanyId, cancellationToken);
        }
    }
}
