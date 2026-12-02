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
        private readonly ITenantScope _tenantScope;

        public DeleteCompanyDataCommandHandler(
            ICompanyDataMaintenanceService companyDataMaintenanceService,
            IWorkContext workContext,
            ITenantScope tenantScope)
        {
            _companyDataMaintenanceService = companyDataMaintenanceService;
            _workContext = workContext;
            _tenantScope = tenantScope;
        }

        public async Task Handle(DeleteCompanyDataCommand request, CancellationToken cancellationToken)
        {
            var isSuperAdmin = _workContext?.IsSuperAdmin ?? false;
            var currentCompanyId = _workContext?.CompanyId;

            // Authorize tại Application: SuperAdmin (endpoint admin đã authorize riêng) được thao tác
            // cross-tenant; user thường chỉ được xóa dữ liệu của chính company mình.
            if (!isSuperAdmin && currentCompanyId != request.CompanyId)
            {
                throw new UnauthorizedAccessException("Không có quyền xóa dữ liệu của company này.");
            }

            // Tenant scope tường minh cho target company — query filter + write guard chạy theo scope này,
            // không có bypass nào ở DbContext.
            using (_tenantScope.Begin(request.CompanyId))
            {
                await _companyDataMaintenanceService.DeleteCompanyDataAsync(request.CompanyId, cancellationToken);
            }
        }
    }
}
