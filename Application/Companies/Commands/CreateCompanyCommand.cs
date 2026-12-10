using Domain.Constants;
using Domain.Entity;
using Domain.Interfaces;
using Domain.Service;
using LHK.Share.Exceptions;
using MediatR;
using Microsoft.AspNetCore.Identity;
using System;
using System.Collections.Generic;
using System.ComponentModel.Design;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Application.Companies.Commands
{
	public class CreateCompanyCommand : IRequest<Unit>
	{
		public string CompanyName { get; set; }
		public string OwnerName { get; set; }
		public string UserName { get; set; }
		public string Password { get; set; }
		public string Phone { get; set; }
		public DateTime SubscriptionStartDate { get; set; }
		public DateTime? PeriodLockDate { get; set; }
		public bool Active { get; set; }
		public bool IsActive { get; set; }
	}

	public class CreateCompanyCommandHandler : IRequestHandler<CreateCompanyCommand, Unit>
	{
		private readonly UserManager<ApplicationUser> _userManager;
		private readonly ICompanyService _companyService;
		private readonly IPartnerService _partnerService;
		private readonly IIRSequenceService _sequenceService;
		private readonly ITenantScope _tenantScope;
		private readonly IAsyncRepository<Domain.Entity.FinanceCategory> _financeCategoryRepository;
		private readonly IAsyncRepository<Domain.Entity.ServiceCategory> _serviceCategoryRepository;
		public CreateCompanyCommandHandler(UserManager<ApplicationUser> userManager, ICompanyService companyService, IPartnerService partnerService, IIRSequenceService sequenceService, ITenantScope tenantScope, IAsyncRepository<Domain.Entity.FinanceCategory> financeCategoryRepository, IAsyncRepository<Domain.Entity.ServiceCategory> serviceCategoryRepository)
		{
			_userManager = userManager;
			_companyService = companyService;
			_partnerService = partnerService;
			_sequenceService = sequenceService;
			_tenantScope = tenantScope;
			_financeCategoryRepository = financeCategoryRepository;
			_serviceCategoryRepository = serviceCategoryRepository;
		}

		public async Task<Unit> Handle(CreateCompanyCommand request, CancellationToken cancellationToken)
		{
			var company = new Company
			{
				CompanyName = request.CompanyName,
				OwnerName = request.OwnerName,
				Phone = request.Phone,
				SubscriptionStartDate = request.SubscriptionStartDate,
				PeriodLockDate = request.PeriodLockDate,
				Active = request.Active,
			};
			await _companyService.CreateAsync(company);

			// Provisioning cross-tenant (endpoint Admin đã authorize [RequireSuperAdmin]):
			// mở tenant scope tường minh cho company mới — partner + sequence ghi theo company đó.
			using (_tenantScope.Begin(company.Id))
			{
				// Seed danh mục thu/chi mặc định cho cửa hàng mới (spec §8).
				foreach (var name in FinanceDefaults.DefaultExpenseCategories)
					await _financeCategoryRepository.InsertAsync(new Domain.Entity.FinanceCategory { Kind = "expense", Name = name });
				foreach (var name in FinanceDefaults.DefaultIncomeCategories)
					await _financeCategoryRepository.InsertAsync(new Domain.Entity.FinanceCategory { Kind = "income", Name = name });

				// Seed loại dịch vụ mặc định (người dùng có thể CRUD thêm sau).
				foreach (var name in ServiceDefaults.DefaultCategories)
					await _serviceCategoryRepository.InsertAsync(new Domain.Entity.ServiceCategory { Name = name });

				// Tạo partner đại diện cửa hàng (IsCompany = true)
				var partnerRef = await _sequenceService.GetNextRefAsync("Company", company.Id, cancellationToken);
						// Tạo user gốc cho cửa hàng (IsUserRoot = true nghĩa là UserRoot)
				var user = new ApplicationUser()
				{
					UserName = request.UserName,
					// App login dùng FindByEmailAsync → phải set Email để chủ cửa hàng đăng nhập được.
					Email = request.UserName,
					PhoneNumber = request.Phone,
					CompanyId = company.Id,
					IsUserRoot = true, // Đánh dấu là chủ cửa hàng (UserRoot)
					Active = true,
					IsSuperAdmin = false
				};

				var partner = new Partner()
				{
					Active = request.IsActive,
					Name = request.OwnerName,
					NameNoSign = request.OwnerName,
					IsCompany = true,
					IsCustomer = false,
					Phone = request.Phone,
					CompanyId = company.Id,
					Ref = partnerRef,
					UserId = user.Id
				};

				var createResult = await _userManager.CreateAsync(user, request.Password);
				if (!createResult.Succeeded)
				{
					// Không tạo được user (mật khẩu yếu, UserName/Email trùng...) → báo lỗi ngay,
					// vẫn insert Partner sẽ vi phạm FK và rơi vào DATABASE_ERROR chung chung.
					throw new UserFriendlyException(string.Join("; ", createResult.Errors.Select(e => e.Description)));
				}

				partner.UserId = user.Id;
				await _partnerService.CreateAsync(partner);

				// Gán role "UserRoot" cho chủ cửa hàng (IsUserRoot = true) - có toàn quyền
				await _userManager.AddToRoleAsync(user, Domain.Constants.Roles.UserRoot);
			}

			return Unit.Value;
		}
	}
}
