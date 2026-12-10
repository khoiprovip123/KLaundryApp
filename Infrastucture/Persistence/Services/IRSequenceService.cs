// Implementation persistence (EF) cho interface I*Service khai báo ở Domain.Service.
﻿using Domain.Service;
using Domain.Entity;
using Domain.Interfaces;
using Infrastucture.Data;
using Infrastucture.Interfaces;
using LHK.Share.Exceptions;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Infrastucture.Persistence.Services
{
    public class IRSequenceService : BaseService<IRSequence>, IIRSequenceService
    {
			private readonly IAsyncRepository<IRSequence> _sequenceRepository;
			private readonly IWorkContext _workContext;

			public IRSequenceService(IAsyncRepository<IRSequence> repository, IDbContextProvider<LaundryDbContext> dbContextProvider, IWorkContext workContext) : base(repository, workContext, dbContextProvider)
			{
				_sequenceRepository = repository;
				_workContext = workContext;
			}

			public Task<string> GetNextRefAsync(string code, CancellationToken cancellationToken = default)
			{
				var companyId = _workContext.CompanyId
					?? throw new UserFriendlyException("Không xác định được cửa hàng của người dùng.", "COMPANY_NOT_FOUND");

				return GetNextRefAsync(code, companyId, cancellationToken);
			}

			public async Task<string> GetNextRefAsync(string code, Guid? companyId, CancellationToken cancellationToken = default)
			{
				// Tìm hoặc tạo sequence theo code + company
				var query = _sequenceRepository.SearchQuery(s => s.Code == code && s.CompanyId == companyId);
				var seq = await query.FirstOrDefaultAsync(cancellationToken);
				if (seq == null)
				{
					seq = new IRSequence
					{
						Code = code,
						CompanyId = companyId,
						Prefix = code?.Length > 0 ? code[..Math.Min(3, code.Length)].ToUpperInvariant() : "SEQ",
						Padding = 5,
						NumberNext = 1,
						NumberIncrement = 1,
						Implementation = "no_gap"
					};
					await _sequenceRepository.InsertAsync(seq);
				}

				var nextNumber = seq.NumberNext;
				var refStr = $"{seq.Prefix}{nextNumber.ToString().PadLeft(seq.Padding, '0')}";

				// Tăng số cho lần tiếp theo (save ngay để số advance cả khi request không có [Uow])
				seq.NumberNext = nextNumber + (seq.NumberIncrement <= 0 ? 1 : seq.NumberIncrement);
				await _sequenceRepository.UpdateAsync(new[] { seq });

				return refStr;
			}
    }
}
