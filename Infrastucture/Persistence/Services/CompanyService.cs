// Implementation persistence (EF) cho interface I*Service khai báo ở Domain.Service.
﻿using Domain.Service;
using Domain.Entity;
using Domain.Interfaces;
using Infrastucture.Data;
using Infrastucture.Interfaces;
using Microsoft.AspNetCore.Http;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Infrastucture.Persistence.Services
{
    public class CompanyService : BaseService<Company>, ICompanyService
    {
        public CompanyService(IAsyncRepository<Company> repository, IWorkContext workContext, IDbContextProvider<LaundryDbContext> dbContextProvider) : base(repository, workContext, dbContextProvider)
        {
        }
    }
}
