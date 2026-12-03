using Domain.Constants;
using Domain.Entity;
using Domain.Interfaces;
using LHK.Share.Exceptions;
using MediatR;
using System;
using System.Threading;
using System.Threading.Tasks;

namespace Application.Promotions.Commands
{
    /// <summary>Tạo chương trình khuyến mãi. Trạng thái khởi tạo draft — ActivatePromotionCommand để kích hoạt sau khi validate.</summary>
    public class CreatePromotionCommand : IRequest<Guid>
    {
        public string Name { get; set; } = string.Empty;
        public string? Description { get; set; }
        public DateTime? StartDate { get; set; }
        public DateTime? EndDate { get; set; }
        public string ConditionType { get; set; } = string.Empty;
        public int? ConditionCount { get; set; }
        public decimal? ConditionAmount { get; set; }
        public int? ConditionPeriodDays { get; set; }
        public Guid? ConditionServiceId { get; set; }
        public string? WeekDays { get; set; }
        public bool IsNewCustomerOnly { get; set; }
        public bool IsBirthdayOnly { get; set; }
        public decimal? MinWeight { get; set; }
        public decimal? MinOrderAmount { get; set; }
        public int? PerCustomerLimit { get; set; }
        public bool AutoApply { get; set; } = true;
        public bool Stackable { get; set; }
        public string RewardType { get; set; } = string.Empty;
        public decimal RewardValue { get; set; }
        public decimal? RewardMaxAmount { get; set; }
        public Guid? RewardFreeServiceId { get; set; }
        public decimal? RewardFreeMaxWeight { get; set; }
        public int? RewardValidityDays { get; set; }
        public bool RepeatCycle { get; set; } = true;
        /// <summary>Kích hoạt ngay sau khi tạo (đã validate đủ cấu hình).</summary>
        public bool Activate { get; set; }
    }

    public class CreatePromotionCommandHandler : IRequestHandler<CreatePromotionCommand, Guid>
    {
        private readonly IAsyncRepository<Promotion> _repository;

        public CreatePromotionCommandHandler(IAsyncRepository<Promotion> repository) => _repository = repository;

        public async Task<Guid> Handle(CreatePromotionCommand request, CancellationToken cancellationToken)
        {
            var promotion = NewPromotion(request);
            if (request.Activate)
            {
                try { promotion.Activate(); }
                catch (InvalidOperationException ex) { throw new UserFriendlyException(ex.Message, "INVALID_PROMOTION_CONFIG"); }
            }
            await _repository.InsertAsync(promotion);
            return promotion.Id;
        }

        internal static Promotion NewPromotion(CreatePromotionCommand request) => new()
        {
            Name = request.Name,
            Description = request.Description,
            StartDate = request.StartDate,
            EndDate = request.EndDate,
            ConditionType = request.ConditionType,
            ConditionCount = request.ConditionCount,
            ConditionAmount = request.ConditionAmount,
            ConditionPeriodDays = request.ConditionPeriodDays,
            ConditionServiceId = request.ConditionServiceId,
            WeekDays = request.WeekDays,
            IsNewCustomerOnly = request.IsNewCustomerOnly,
            IsBirthdayOnly = request.IsBirthdayOnly,
            MinWeight = request.MinWeight,
            MinOrderAmount = request.MinOrderAmount,
            PerCustomerLimit = request.PerCustomerLimit,
            AutoApply = request.AutoApply,
            Stackable = request.Stackable,
            RewardType = request.RewardType,
            RewardValue = request.RewardValue,
            RewardMaxAmount = request.RewardMaxAmount,
            RewardFreeServiceId = request.RewardFreeServiceId,
            RewardFreeMaxWeight = request.RewardFreeMaxWeight,
            RewardValidityDays = request.RewardValidityDays,
            RepeatCycle = request.RepeatCycle,
            Status = PromotionStatus.Draft
        };
    }

    /// <summary>Sửa promotion (chỉ draft/paused — đang active phải pause trước).</summary>
    public class UpdatePromotionCommand : IRequest<Unit>
    {
        public Guid Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string? Description { get; set; }
        public DateTime? StartDate { get; set; }
        public DateTime? EndDate { get; set; }
        public string ConditionType { get; set; } = string.Empty;
        public int? ConditionCount { get; set; }
        public decimal? ConditionAmount { get; set; }
        public int? ConditionPeriodDays { get; set; }
        public Guid? ConditionServiceId { get; set; }
        public string? WeekDays { get; set; }
        public bool IsNewCustomerOnly { get; set; }
        public bool IsBirthdayOnly { get; set; }
        public decimal? MinWeight { get; set; }
        public decimal? MinOrderAmount { get; set; }
        public int? PerCustomerLimit { get; set; }
        public bool AutoApply { get; set; } = true;
        public bool Stackable { get; set; }
        public string RewardType { get; set; } = string.Empty;
        public decimal RewardValue { get; set; }
        public decimal? RewardMaxAmount { get; set; }
        public Guid? RewardFreeServiceId { get; set; }
        public decimal? RewardFreeMaxWeight { get; set; }
        public int? RewardValidityDays { get; set; }
        public bool RepeatCycle { get; set; } = true;
    }

    public class UpdatePromotionCommandHandler : IRequestHandler<UpdatePromotionCommand, Unit>
    {
        private readonly IAsyncRepository<Promotion> _repository;

        public UpdatePromotionCommandHandler(IAsyncRepository<Promotion> repository) => _repository = repository;

        public async Task<Unit> Handle(UpdatePromotionCommand request, CancellationToken cancellationToken)
        {
            var promotion = await _repository.GetByIdAsync(request.Id)
                ?? throw new UserFriendlyException("Chương trình không tồn tại.", "PROMOTION_NOT_FOUND");

            try
            {
                promotion.UpdateDetails(request.Name, request.Description, request.StartDate, request.EndDate,
                    request.MinOrderAmount, request.PerCustomerLimit, request.AutoApply, request.Stackable);
            }
            catch (InvalidOperationException ex) { throw new UserFriendlyException(ex.Message, "PROMOTION_ACTIVE"); }

            // Các trường điều kiện/phần thưởng: gán trực tiếp vì entity chỉ khoá khi đang active.
            promotion.ConditionType = request.ConditionType;
            promotion.ConditionCount = request.ConditionCount;
            promotion.ConditionAmount = request.ConditionAmount;
            promotion.ConditionPeriodDays = request.ConditionPeriodDays;
            promotion.ConditionServiceId = request.ConditionServiceId;
            promotion.WeekDays = request.WeekDays;
            promotion.IsNewCustomerOnly = request.IsNewCustomerOnly;
            promotion.IsBirthdayOnly = request.IsBirthdayOnly;
            promotion.MinWeight = request.MinWeight;
            promotion.RewardType = request.RewardType;
            promotion.RewardValue = request.RewardValue;
            promotion.RewardMaxAmount = request.RewardMaxAmount;
            promotion.RewardFreeServiceId = request.RewardFreeServiceId;
            promotion.RewardFreeMaxWeight = request.RewardFreeMaxWeight;
            promotion.RewardValidityDays = request.RewardValidityDays;
            promotion.RepeatCycle = request.RepeatCycle;

            await _repository.UpdateAsync(promotion);
            return Unit.Value;
        }
    }

    /// <summary>Kích hoạt (hoặc resume) sau khi validate cấu hình đầy đủ.</summary>
    public class ActivatePromotionCommand : IRequest<Unit>
    {
        public Guid Id { get; set; }
    }

    public class ActivatePromotionCommandHandler : IRequestHandler<ActivatePromotionCommand, Unit>
    {
        private readonly IAsyncRepository<Promotion> _repository;

        public ActivatePromotionCommandHandler(IAsyncRepository<Promotion> repository) => _repository = repository;

        public async Task<Unit> Handle(ActivatePromotionCommand request, CancellationToken cancellationToken)
        {
            var promotion = await _repository.GetByIdAsync(request.Id)
                ?? throw new UserFriendlyException("Chương trình không tồn tại.", "PROMOTION_NOT_FOUND");
            try { promotion.Activate(); }
            catch (InvalidOperationException ex) { throw new UserFriendlyException(ex.Message, "INVALID_PROMOTION_CONFIG"); }
            await _repository.UpdateAsync(promotion);
            return Unit.Value;
        }
    }

    public class PausePromotionCommand : IRequest<Unit>
    {
        public Guid Id { get; set; }
    }

    public class PausePromotionCommandHandler : IRequestHandler<PausePromotionCommand, Unit>
    {
        private readonly IAsyncRepository<Promotion> _repository;

        public PausePromotionCommandHandler(IAsyncRepository<Promotion> repository) => _repository = repository;

        public async Task<Unit> Handle(PausePromotionCommand request, CancellationToken cancellationToken)
        {
            var promotion = await _repository.GetByIdAsync(request.Id)
                ?? throw new UserFriendlyException("Chương trình không tồn tại.", "PROMOTION_NOT_FOUND");
            try { promotion.Pause(); }
            catch (InvalidOperationException ex) { throw new UserFriendlyException(ex.Message, "PROMOTION_NOT_ACTIVE"); }
            await _repository.UpdateAsync(promotion);
            return Unit.Value;
        }
    }

    /// <summary>Xóa promotion draft (chưa từng kích hoạt — chưa phát sinh usage).</summary>
    public class DeletePromotionCommand : IRequest<Unit>
    {
        public Guid Id { get; set; }
    }

    public class DeletePromotionCommandHandler : IRequestHandler<DeletePromotionCommand, Unit>
    {
        private readonly IAsyncRepository<Promotion> _repository;
        private readonly IAsyncRepository<PromotionUsage> _usageRepository;

        public DeletePromotionCommandHandler(IAsyncRepository<Promotion> repository, IAsyncRepository<PromotionUsage> usageRepository)
        {
            _repository = repository;
            _usageRepository = usageRepository;
        }

        public async Task<Unit> Handle(DeletePromotionCommand request, CancellationToken cancellationToken)
        {
            var promotion = await _repository.GetByIdAsync(request.Id)
                ?? throw new UserFriendlyException("Chương trình không tồn tại.", "PROMOTION_NOT_FOUND");

            if (promotion.Status != PromotionStatus.Draft)
                throw new UserFriendlyException("Chỉ xóa được chương trình nháp. Chương trình đã chạy hãy để tạm dừng.", "PROMOTION_NOT_DRAFT");

            var hasUsage = (await _usageRepository.SearchAsync(u => u.PromotionId == promotion.Id)).Any();
            if (hasUsage)
                throw new UserFriendlyException("Chương trình đã phát sinh dữ liệu, không thể xóa.", "PROMOTION_IN_USE");

            await _repository.DeleteAsync(promotion);
            return Unit.Value;
        }
    }
}
