using Domain.Service;
using Domain.Entity;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Domain.Service
{
		public interface IIRSequenceService : IBaseService<IRSequence>
    {
			/// <summary>
			/// Lấy mã kế tiếp cho company hiện tại (IWorkContext). Fail-closed nếu thiếu company.
			/// Dùng cho luồng app — handler không phải truyền CompanyId.
			/// </summary>
			Task<string> GetNextRefAsync(string code, CancellationToken cancellationToken = default);

			/// <summary>Overload cho luồng admin/system cần chỉ định company (vd. tạo company mới).</summary>
			Task<string> GetNextRefAsync(string code, Guid? companyId, CancellationToken cancellationToken = default);
    }
}
