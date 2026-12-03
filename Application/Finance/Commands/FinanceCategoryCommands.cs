using Domain.Entity;
using Domain.Interfaces;
using LHK.Share.Exceptions;
using MediatR;
using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace Application.Finance.Commands
{
    public class CreateFinanceCategoryCommand : IRequest<Guid>
    {
        public string Name { get; set; } = string.Empty;
        /// <summary>"expense" | "income".</summary>
        public string Kind { get; set; } = "expense";
    }

    public class CreateFinanceCategoryCommandHandler : IRequestHandler<CreateFinanceCategoryCommand, Guid>
    {
        private readonly IAsyncRepository<FinanceCategory> _repository;

        public CreateFinanceCategoryCommandHandler(IAsyncRepository<FinanceCategory> repository) => _repository = repository;

        public async Task<Guid> Handle(CreateFinanceCategoryCommand request, CancellationToken cancellationToken)
        {
            if (request.Kind != "expense" && request.Kind != "income")
                throw new UserFriendlyException("Loại danh mục không hợp lệ.", "INVALID_CATEGORY_KIND");
            if (string.IsNullOrWhiteSpace(request.Name))
                throw new UserFriendlyException("Tên danh mục không được để trống.", "CATEGORY_NAME_REQUIRED");

            var exists = await _repository.SearchAsync(c =>
                c.Kind == request.Kind && c.Name.ToLower() == request.Name.Trim().ToLower());
            if (exists.Any())
                throw new UserFriendlyException("Danh mục này đã tồn tại.", "CATEGORY_DUPLICATED");

            var category = new FinanceCategory { Kind = request.Kind, Name = request.Name.Trim() };
            await _repository.InsertAsync(category);
            return category.Id;
        }
    }

    /// <summary>Sửa tên danh mục. Không xóa vật lý danh mục đã dùng — dùng SetActiveCommand.</summary>
    public class UpdateFinanceCategoryCommand : IRequest<Unit>
    {
        public Guid Id { get; set; }
        public string Name { get; set; } = string.Empty;
    }

    public class UpdateFinanceCategoryCommandHandler : IRequestHandler<UpdateFinanceCategoryCommand, Unit>
    {
        private readonly IAsyncRepository<FinanceCategory> _repository;

        public UpdateFinanceCategoryCommandHandler(IAsyncRepository<FinanceCategory> repository) => _repository = repository;

        public async Task<Unit> Handle(UpdateFinanceCategoryCommand request, CancellationToken cancellationToken)
        {
            var category = await _repository.GetByIdAsync(request.Id)
                ?? throw new UserFriendlyException("Danh mục không tồn tại.", "CATEGORY_NOT_FOUND");
            try { category.UpdateDetails(request.Name); }
            catch (ArgumentException ex) { throw new UserFriendlyException(ex.Message, "CATEGORY_NAME_REQUIRED"); }
            await _repository.UpdateAsync(category);
            return Unit.Value;
        }
    }

    /// <summary>Ngừng/khôi phục sử dụng danh mục (chỉ khi chưa có giao dịch).</summary>
    public class SetFinanceCategoryActiveCommand : IRequest<Unit>
    {
        public Guid Id { get; set; }
        public bool Active { get; set; }
    }

    public class SetFinanceCategoryActiveCommandHandler : IRequestHandler<SetFinanceCategoryActiveCommand, Unit>
    {
        private readonly IAsyncRepository<FinanceCategory> _categoryRepository;
        private readonly IAsyncRepository<Expense> _expenseRepository;
        private readonly IAsyncRepository<OtherIncome> _incomeRepository;

        public SetFinanceCategoryActiveCommandHandler(
            IAsyncRepository<FinanceCategory> categoryRepository,
            IAsyncRepository<Expense> expenseRepository,
            IAsyncRepository<OtherIncome> incomeRepository)
        {
            _categoryRepository = categoryRepository;
            _expenseRepository = expenseRepository;
            _incomeRepository = incomeRepository;
        }

        public async Task<Unit> Handle(SetFinanceCategoryActiveCommand request, CancellationToken cancellationToken)
        {
            var category = await _categoryRepository.GetByIdAsync(request.Id)
                ?? throw new UserFriendlyException("Danh mục không tồn tại.", "CATEGORY_NOT_FOUND");

            if (!request.Active)
            {
                // Danh mục đã có giao dịch: chỉ được ngừng sử dụng, không xóa — và vẫn cho ngừng.
                category.SetActive(false);
            }
            else
            {
                category.SetActive(true);
            }

            await _categoryRepository.UpdateAsync(category);
            return Unit.Value;
        }
    }
}
