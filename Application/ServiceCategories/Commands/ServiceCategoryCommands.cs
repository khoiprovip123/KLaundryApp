using Application.ServiceCategories.Abstractions;
using Application.ServiceCategories.Queries;
using Domain.Entity;
using Domain.Service;
using LHK.Share.Exceptions;
using MediatR;
using System;
using System.Threading;
using System.Threading.Tasks;

namespace Application.ServiceCategories.Commands
{
    public class CreateServiceCategoryCommand : IRequest<ServiceCategoryDto>
    {
        public string Name { get; set; } = string.Empty;
        public bool Active { get; set; } = true;
    }

    public class CreateServiceCategoryCommandHandler : IRequestHandler<CreateServiceCategoryCommand, ServiceCategoryDto>
    {
        private readonly IServiceCategoryService _categoryService;

        public CreateServiceCategoryCommandHandler(IServiceCategoryService categoryService)
        {
            _categoryService = categoryService;
        }

        public async Task<ServiceCategoryDto> Handle(CreateServiceCategoryCommand request, CancellationToken cancellationToken)
        {
            if (string.IsNullOrWhiteSpace(request.Name))
                throw new UserFriendlyException("Tên loại dịch vụ không được để trống", "INVALID_ARGUMENT");

            var category = new ServiceCategory
            {
                Name = request.Name.Trim(),
                Active = request.Active
                // CompanyId do write guard (TenantIsolationInterceptor) tự gán từ tenant context.
            };
            await _categoryService.CreateAsync(category);
            // Trả DTO (không có ServiceCount) để FE quick-add chọn đúng loại vừa tạo.
            return new ServiceCategoryDto { Id = category.Id, Name = category.Name, Active = category.Active };
        }
    }

    public class UpdateServiceCategoryCommand : IRequest<Unit>
    {
        public Guid Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public bool Active { get; set; } = true;
    }

    public class UpdateServiceCategoryCommandHandler : IRequestHandler<UpdateServiceCategoryCommand, Unit>
    {
        private readonly IServiceCategoryService _categoryService;

        public UpdateServiceCategoryCommandHandler(IServiceCategoryService categoryService)
        {
            _categoryService = categoryService;
        }

        public async Task<Unit> Handle(UpdateServiceCategoryCommand request, CancellationToken cancellationToken)
        {
            if (string.IsNullOrWhiteSpace(request.Name))
                throw new UserFriendlyException("Tên loại dịch vụ không được để trống", "INVALID_ARGUMENT");

            var category = await _categoryService.GetByIdAsync(request.Id);
            if (category == null) throw new UserFriendlyException("Loại dịch vụ không tồn tại");

            category.UpdateDetails(request.Name.Trim(), request.Active);
            await _categoryService.UpdateAsync(category);
            return Unit.Value;
        }
    }

    public class DeleteServiceCategoryCommand : IRequest<Unit>
    {
        public Guid Id { get; set; }
    }

    public class DeleteServiceCategoryCommandHandler : IRequestHandler<DeleteServiceCategoryCommand, Unit>
    {
        private readonly IServiceCategoryService _categoryService;
        private readonly IServiceCategoryReadService _categoryReadService;

        public DeleteServiceCategoryCommandHandler(IServiceCategoryService categoryService, IServiceCategoryReadService categoryReadService)
        {
            _categoryService = categoryService;
            _categoryReadService = categoryReadService;
        }

        public async Task<Unit> Handle(DeleteServiceCategoryCommand request, CancellationToken cancellationToken)
        {
            var category = await _categoryService.GetByIdAsync(request.Id);
            if (category == null) throw new UserFriendlyException("Loại dịch vụ không tồn tại");

            // Chặn xoá khi đang có dịch vụ dùng — tránh dịch vụ mất phân loại âm thầm.
            if (await _categoryReadService.IsInUseAsync(request.Id, cancellationToken))
                throw new UserFriendlyException(
                    "Không thể xóa loại này vì đang có dịch vụ sử dụng. Hãy chuyển các dịch vụ sang loại khác trước.",
                    "SERVICE_CATEGORY_IN_USE");

            await _categoryService.DeleteAsync(category);
            return Unit.Value;
        }
    }
}
