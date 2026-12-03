using Domain.Constants;
using Domain.Entity;
using Domain.Interfaces;
using Domain.Service;
using LHK.Share.Exceptions;
using MediatR;
using System;
using System.Threading;
using System.Threading.Tasks;

namespace Application.Finance.Commands
{
    public class CreateExpenseCommand : IRequest<Guid>
    {
        public decimal Amount { get; set; }
        public Guid CategoryId { get; set; }
        public DateTime ExpenseDate { get; set; }
        public string PaymentMethod { get; set; } = string.Empty;
        public string? Payee { get; set; }
        public string? Note { get; set; }
    }

    public class CreateExpenseCommandHandler : IRequestHandler<CreateExpenseCommand, Guid>
    {
        private readonly IAsyncRepository<Expense> _expenseRepository;
        private readonly IAsyncRepository<FinanceCategory> _categoryRepository;
        private readonly IIRSequenceService _sequenceService;

        public CreateExpenseCommandHandler(
            IAsyncRepository<Expense> expenseRepository,
            IAsyncRepository<FinanceCategory> categoryRepository,
            IIRSequenceService sequenceService)
        {
            _expenseRepository = expenseRepository;
            _categoryRepository = categoryRepository;
            _sequenceService = sequenceService;
        }

        public async Task<Guid> Handle(CreateExpenseCommand request, CancellationToken cancellationToken)
        {
            if (request.Amount <= 0)
                throw new UserFriendlyException("Số tiền chi phải lớn hơn 0.", "INVALID_AMOUNT");

            var category = await _categoryRepository.GetByIdAsync(request.CategoryId)
                ?? throw new UserFriendlyException("Danh mục chi không tồn tại.", "CATEGORY_NOT_FOUND");
            if (!category.Active || category.Kind != "expense")
                throw new UserFriendlyException("Danh mục chi không hợp lệ hoặc đã ngừng sử dụng.", "CATEGORY_INACTIVE");

            var expense = new Expense
            {
                ExpenseCode = await _sequenceService.GetNextRefAsync("Expense", cancellationToken),
                Amount = request.Amount,
                CategoryId = request.CategoryId,
                ExpenseDate = request.ExpenseDate,
                PaymentMethod = request.PaymentMethod,
                Payee = request.Payee,
                Note = request.Note
            };
            await _expenseRepository.InsertAsync(expense);
            return expense.Id;
        }
    }

    public class UpdateExpenseCommand : IRequest<Unit>
    {
        public Guid Id { get; set; }
        public decimal Amount { get; set; }
        public Guid CategoryId { get; set; }
        public DateTime ExpenseDate { get; set; }
        public string PaymentMethod { get; set; } = string.Empty;
        public string? Payee { get; set; }
        public string? Note { get; set; }
    }

    public class UpdateExpenseCommandHandler : IRequestHandler<UpdateExpenseCommand, Unit>
    {
        private readonly IAsyncRepository<Expense> _expenseRepository;
        private readonly IAsyncRepository<FinanceCategory> _categoryRepository;

        public UpdateExpenseCommandHandler(
            IAsyncRepository<Expense> expenseRepository,
            IAsyncRepository<FinanceCategory> categoryRepository)
        {
            _expenseRepository = expenseRepository;
            _categoryRepository = categoryRepository;
        }

        public async Task<Unit> Handle(UpdateExpenseCommand request, CancellationToken cancellationToken)
        {
            var expense = await _expenseRepository.GetByIdAsync(request.Id)
                ?? throw new UserFriendlyException("Khoản chi không tồn tại.", "EXPENSE_NOT_FOUND");

            var category = await _categoryRepository.GetByIdAsync(request.CategoryId)
                ?? throw new UserFriendlyException("Danh mục chi không tồn tại.", "CATEGORY_NOT_FOUND");
            if (!category.Active || category.Kind != "expense")
                throw new UserFriendlyException("Danh mục chi không hợp lệ hoặc đã ngừng sử dụng.", "CATEGORY_INACTIVE");

            try { expense.UpdateDetails(request.Amount, request.CategoryId, request.ExpenseDate, request.PaymentMethod, request.Payee, request.Note); }
            catch (ArgumentException ex) { throw new UserFriendlyException(ex.Message, "INVALID_AMOUNT"); }
            catch (InvalidOperationException ex) { throw new UserFriendlyException(ex.Message, "EXPENSE_CANCELLED"); }

            await _expenseRepository.UpdateAsync(expense);
            return Unit.Value;
        }
    }

    /// <summary>Hủy khoản chi (đảo, không xóa vật lý — bắt buộc lý do).</summary>
    public class CancelExpenseCommand : IRequest<Unit>
    {
        public Guid Id { get; set; }
        public string Reason { get; set; } = string.Empty;
    }

    public class CancelExpenseCommandHandler : IRequestHandler<CancelExpenseCommand, Unit>
    {
        private readonly IAsyncRepository<Expense> _expenseRepository;

        public CancelExpenseCommandHandler(IAsyncRepository<Expense> expenseRepository) => _expenseRepository = expenseRepository;

        public async Task<Unit> Handle(CancelExpenseCommand request, CancellationToken cancellationToken)
        {
            var expense = await _expenseRepository.GetByIdAsync(request.Id)
                ?? throw new UserFriendlyException("Khoản chi không tồn tại.", "EXPENSE_NOT_FOUND");

            try { expense.MarkCancelled(request.Reason, DateTime.UtcNow); }
            catch (ArgumentException) { throw new UserFriendlyException("Hủy khoản chi phải có lý do.", "CANCEL_REASON_REQUIRED"); }
            catch (InvalidOperationException ex) { throw new UserFriendlyException(ex.Message, "EXPENSE_ALREADY_CANCELLED"); }

            await _expenseRepository.UpdateAsync(expense);
            return Unit.Value;
        }
    }
}
