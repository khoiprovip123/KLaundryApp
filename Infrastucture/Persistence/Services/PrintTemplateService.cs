// Implementation persistence (EF) cho interface I*Service khai báo ở Domain.Service.
using Domain.Service;
using Domain.Entity;
using Domain.Interfaces;
using Infrastucture.Data;
using Infrastucture.Interfaces;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using System;
using System.Linq;
using System.Threading.Tasks;

namespace Infrastucture.Persistence.Services
{
    public class PrintTemplateService : BaseService<PrintTemplate>, IPrintTemplateService
    {
        public PrintTemplateService(IAsyncRepository<PrintTemplate> repository, IWorkContext workContext, IDbContextProvider<LaundryDbContext> dbContextProvider) 
            : base(repository, workContext, dbContextProvider)
        {
        }

        public async Task<PrintTemplate> GetDefaultTemplateAsync(string templateType, Guid? companyId)
        {
            var query = SearchQuery(t => t.TemplateType == templateType && t.IsActive && t.IsDefault);

            if (companyId.HasValue)
            {
                query = query.Where(t => t.CompanyId == companyId || t.CompanyId == null);
            }
            else
            {
                query = query.Where(t => t.CompanyId == null);
            }

            return await query
                .OrderByDescending(t => t.CompanyId.HasValue) // Ưu tiên template của company trước
                .FirstOrDefaultAsync();
        }

        public async Task<PrintTemplate> GetActiveTemplateAsync(string templateType, Guid? companyId)
        {
            var query = SearchQuery(t => t.TemplateType == templateType && t.IsActive);

            if (companyId.HasValue)
            {
                query = query.Where(t => t.CompanyId == companyId || t.CompanyId == null);
            }
            else
            {
                query = query.Where(t => t.CompanyId == null);
            }

            return await query
                .OrderByDescending(t => t.CompanyId.HasValue) // Ưu tiên template của company trước
                .ThenByDescending(t => t.IsDefault)
                .FirstOrDefaultAsync();
        }
    }
}

