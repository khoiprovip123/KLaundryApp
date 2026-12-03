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
    public class CreateOtherIncomeCommand : IRequest<Guid>
    {
        public decimal Amount { get; set; }
        public Guid CategoryId { get; set; }
        public DateTime IncomeDate { get; set; }
        public string PaymentMethod { get; set; } = string.Empty;
        public string? Source { get; set; }
        public string? Note { get; set; }
    }

    public class CreateOtherIncomeCommandHandler : IRequestHandler<CreateOtherIncomeCommand, Guid>
    {
        private readonly IAsyncRepository<OtherIncome> _incomeRepository;
        private readonly IAsyncRepository<FinanceCategory> _categoryRepository;
        private readonly IIRSequenceService _sequenceService;

        public CreateOtherIncomeCommandHandler(
            IAsyncRepository<OtherIncome> incomeRepository,
            IAsyncRepository<FinanceCategory> categoryRepository,
            IIRSequenceService sequenceService)
        {
            _incomeRepository = incomeRepository;
            _categoryRepository = categoryRepository;
            _sequenceService = sequenceService;
        }

        public async Task<Guid> Handle(CreateOtherIncomeCommand request, CancellationToken cancellationToken)
        {
            if (request.Amount <= 0)
                throw new UserFriendlyException("Số tiền thu phải lớn hơn 0.", "INVALID_AMOUNT");

            var category = await _categoryRepository.GetByIdAsync(request.CategoryId)
                ?? throw new UserFriendlyException("Danh mục thu không tồn tại.", "CATEGORY_NOT_FOUND");
            if (!category.Active || category.Kind != "income")
                throw new UserFriendlyException("Danh mục thu không hợp lệ hoặc đã ngừng sử dụng.", "CATEGORY_INACTIVE");

            var income = new OtherIncome
            {
                IncomeCode = await _sequenceService.GetNextRefAsync("OtherIncome", cancellationToken),
                Amount = request.Amount,
                CategoryId = request.CategoryId,
                IncomeDate = request.IncomeDate,
                PaymentMethod = request.PaymentMethod,
                Source = request.Source,
                Note = request.Note
            };
            await _incomeRepository.InsertAsync(income);
            return income.Id;
        }
    }

    public class UpdateOtherIncomeCommand : IRequest<Unit>
    {
        public Guid Id { get; set; }
        public decimal Amount { get; set; }
        public Guid CategoryId { get; set; }
        public DateTime IncomeDate { get; set; }
        public string PaymentMethod { get; set; } = string.Empty;
        public string? Source { get; set; }
        public string? Note { get; set; }
    }

    public class UpdateOtherIncomeCommandHandler : IRequestHandler<UpdateOtherIncomeCommand, Unit>
    {
        private readonly IAsyncRepository<OtherIncome> _incomeRepository;
        private readonly IAsyncRepository<FinanceCategory> _categoryRepository;

        public UpdateOtherIncomeCommandHandler(
            IAsyncRepository<OtherIncome> incomeRepository,
            IAsyncRepository<FinanceCategory> categoryRepository)
        {
            _incomeRepository = incomeRepository;
            _categoryRepository = categoryRepository;
        }

        public async Task<Unit> Handle(UpdateOtherIncomeCommand request, CancellationToken cancellationToken)
        {
            var income = await _incomeRepository.GetByIdAsync(request.Id)
                ?? throw new UserFriendlyException("Khoản thu không tồn tại.", "INCOME_NOT_FOUND");

            var category = await _categoryRepository.GetByIdAsync(request.CategoryId)
                ?? throw new UserFriendlyException("Danh mục thu không tồn tại.", "CATEGORY_NOT_FOUND");
            if (!category.Active || category.Kind != "income")
                throw new UserFriendlyException("Danh mục thu không hợp lệ hoặc đã ngừng sử dụng.", "CATEGORY_INACTIVE");

            try { income.UpdateDetails(request.Amount, request.CategoryId, request.IncomeDate, request.PaymentMethod, request.Source, request.Note); }
            catch (ArgumentException ex) { throw new UserFriendlyException(ex.Message, "INVALID_AMOUNT"); }
            catch (InvalidOperationException ex) { throw new UserFriendlyException(ex.Message, "INCOME_CANCELLED"); }

            await _incomeRepository.UpdateAsync(income);
            return Unit.Value;
        }
    }

    public class CancelOtherIncomeCommand : IRequest<Unit>
    {
        public Guid Id { get; set; }
        public string Reason { get; set; } = string.Empty;
    }

    public class CancelOtherIncomeCommandHandler : IRequestHandler<CancelOtherIncomeCommand, Unit>
    {
        private readonly IAsyncRepository<OtherIncome> _incomeRepository;

        public CancelOtherIncomeCommandHandler(IAsyncRepository<OtherIncome> incomeRepository) => _incomeRepository = incomeRepository;

        public async Task<Unit> Handle(CancelOtherIncomeCommand request, CancellationToken cancellationToken)
        {
            var income = await _incomeRepository.GetByIdAsync(request.Id)
                ?? throw new UserFriendlyException("Khoản thu không tồn tại.", "INCOME_NOT_FOUND");

            try { income.MarkCancelled(request.Reason, DateTime.UtcNow); }
            catch (ArgumentException) { throw new UserFriendlyException("Hủy khoản thu phải có lý do.", "CANCEL_REASON_REQUIRED"); }
            catch (InvalidOperationException ex) { throw new UserFriendlyException(ex.Message, "INCOME_ALREADY_CANCELLED"); }

            await _incomeRepository.UpdateAsync(income);
            return Unit.Value;
        }
    }
}
