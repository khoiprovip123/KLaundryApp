using Application.DTOs;
using Application.Loyalty.Abstractions;
using Domain.Constants;
using Domain.Entity;
using Domain.Interfaces;
using Domain.Service;
using LHK.Share.Exceptions;
using MediatR;
using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace Application.Loyalty.Commands
{
    /// <summary>Cấu hình/ bật tắt chương trình loyalty của cửa hàng (một chương trình active).</summary>
    public class UpdateLoyaltyProgramCommand : IRequest<Guid>
    {
        public string Name { get; set; } = "Tích điểm khách hàng";
        public bool Active { get; set; } = true;
        public decimal PointsPerUnit { get; set; } = 10000m;
        public decimal PointValue { get; set; } = 1000m;
        public string AwardOn { get; set; } = LoyaltyAwardPolicy.OnDelivered;
    }

    public class UpdateLoyaltyProgramCommandHandler : IRequestHandler<UpdateLoyaltyProgramCommand, Guid>
    {
        private readonly IAsyncRepository<LoyaltyProgram> _repository;

        public UpdateLoyaltyProgramCommandHandler(IAsyncRepository<LoyaltyProgram> repository) => _repository = repository;

        public async Task<Guid> Handle(UpdateLoyaltyProgramCommand request, CancellationToken cancellationToken)
        {
            var program = (await _repository.SearchAsync(p => p.Active)).FirstOrDefault();
            if (program == null)
            {
                program = new LoyaltyProgram();
                try { program.UpdateDetails(request.Name, request.PointsPerUnit, request.PointValue, request.AwardOn); }
                catch (ArgumentException ex) { throw new UserFriendlyException(ex.Message, "INVALID_LOYALTY_CONFIG"); }
                program.Active = request.Active;
                await _repository.InsertAsync(program);
            }
            else
            {
                try { program.UpdateDetails(request.Name, request.PointsPerUnit, request.PointValue, request.AwardOn); }
                catch (ArgumentException ex) { throw new UserFriendlyException(ex.Message, "INVALID_LOYALTY_CONFIG"); }
                program.Active = request.Active;
                await _repository.UpdateAsync(program);
            }
            return program.Id;
        }
    }

    /// <summary>Điều chỉnh thủ công điểm/lượt — quyền riêng, lý do bắt buộc, ghi ledger adjustment.</summary>
    public class AdjustLoyaltyCommand : IRequest<Unit>
    {
        public Guid PartnerId { get; set; }
        public int PointsDelta { get; set; }
        public int WashDelta { get; set; }
        public string Reason { get; set; } = string.Empty;
    }

    public class AdjustLoyaltyCommandHandler : IRequestHandler<AdjustLoyaltyCommand, Unit>
    {
        private readonly IAsyncRepository<LoyaltyAccount> _accountRepository;
        private readonly IAsyncRepository<LoyaltyTransaction> _transactionRepository;
        private readonly IPartnerService _partnerService;

        public AdjustLoyaltyCommandHandler(
            IAsyncRepository<LoyaltyAccount> accountRepository,
            IAsyncRepository<LoyaltyTransaction> transactionRepository,
            IPartnerService partnerService)
        {
            _accountRepository = accountRepository;
            _transactionRepository = transactionRepository;
            _partnerService = partnerService;
        }

        public async Task<Unit> Handle(AdjustLoyaltyCommand request, CancellationToken cancellationToken)
        {
            if (request.PointsDelta == 0 && request.WashDelta == 0)
                throw new UserFriendlyException("Phải điều chỉnh điểm hoặc lượt (khác 0).", "EMPTY_ADJUSTMENT");
            if (string.IsNullOrWhiteSpace(request.Reason))
                throw new UserFriendlyException("Điều chỉnh phải có lý do.", "ADJUST_REASON_REQUIRED");

            var partner = await _partnerService.GetByIdAsync(request.PartnerId);
            if (partner == null)
                throw new UserFriendlyException("Khách hàng không tồn tại.", "PARTNER_NOT_FOUND");

            var account = (await _accountRepository.SearchAsync(a => a.PartnerId == request.PartnerId)).FirstOrDefault();
            if (account == null)
            {
                account = new LoyaltyAccount { PartnerId = request.PartnerId };
                await _accountRepository.InsertAsync(account);
            }

            try { account.ApplyTransaction(request.PointsDelta, request.WashDelta); }
            catch (InvalidOperationException ex) { throw new UserFriendlyException(ex.Message, "LOYALTY_INSUFFICIENT_BALANCE"); }

            await _accountRepository.UpdateAsync(account);
            await _transactionRepository.InsertAsync(new LoyaltyTransaction
            {
                PartnerId = request.PartnerId,
                Type = LoyaltyTransactionType.Adjust,
                PointsDelta = request.PointsDelta,
                WashDelta = request.WashDelta,
                Reason = request.Reason
            });
            return Unit.Value;
        }
    }

    /// <summary>Đổi điểm lấy voucher giảm tiền: trừ điểm (ledger redeem) + cấp CustomerReward voucher.</summary>
    public class RedeemPointsCommand : IRequest<Guid>
    {
        public Guid PartnerId { get; set; }
        public int Points { get; set; }
        public DateTime? ExpiresAt { get; set; }
    }

    public class RedeemPointsCommandHandler : IRequestHandler<RedeemPointsCommand, Guid>
    {
        private readonly IAsyncRepository<LoyaltyProgram> _programRepository;
        private readonly IAsyncRepository<LoyaltyAccount> _accountRepository;
        private readonly IAsyncRepository<LoyaltyTransaction> _transactionRepository;
        private readonly IAsyncRepository<CustomerReward> _rewardRepository;
        private readonly IIRSequenceService _sequenceService;

        public RedeemPointsCommandHandler(
            IAsyncRepository<LoyaltyProgram> programRepository,
            IAsyncRepository<LoyaltyAccount> accountRepository,
            IAsyncRepository<LoyaltyTransaction> transactionRepository,
            IAsyncRepository<CustomerReward> rewardRepository,
            IIRSequenceService sequenceService)
        {
            _programRepository = programRepository;
            _accountRepository = accountRepository;
            _transactionRepository = transactionRepository;
            _rewardRepository = rewardRepository;
            _sequenceService = sequenceService;
        }

        public async Task<Guid> Handle(RedeemPointsCommand request, CancellationToken cancellationToken)
        {
            if (request.Points <= 0)
                throw new UserFriendlyException("Số điểm đổi phải lớn hơn 0.", "INVALID_POINTS");

            var program = (await _programRepository.SearchAsync(p => p.Active)).FirstOrDefault()
                ?? throw new UserFriendlyException("Cửa hàng chưa kích hoạt chương trình tích điểm.", "LOYALTY_NOT_CONFIGURED");

            var account = (await _accountRepository.SearchAsync(a => a.PartnerId == request.PartnerId)).FirstOrDefault()
                ?? throw new UserFriendlyException("Khách chưa có tài khoản tích lũy.", "ACCOUNT_NOT_FOUND");

            var voucherValue = request.Points * program.PointValue;
            if (voucherValue <= 0)
                throw new UserFriendlyException("Số điểm không đủ quy đổi.", "INVALID_POINTS");

            try { account.ApplyTransaction(-request.Points, 0); }
            catch (InvalidOperationException) { throw new UserFriendlyException("Số dư điểm không đủ.", "LOYALTY_INSUFFICIENT_BALANCE"); }

            var reward = new CustomerReward
            {
                PartnerId = request.PartnerId,
                RewardType = PromotionRewardType.Voucher,
                RewardValue = voucherValue,
                ExpiresAt = request.ExpiresAt ?? DateTime.UtcNow.AddDays(365),
                Note = $"Đổi {request.Points} điểm"
            };
            reward.Issue(await _sequenceService.GetNextRefAsync("Reward", cancellationToken));

            await _accountRepository.UpdateAsync(account);
            await _transactionRepository.InsertAsync(new LoyaltyTransaction
            {
                PartnerId = request.PartnerId,
                Type = LoyaltyTransactionType.RedeemPoints,
                PointsDelta = -request.Points,
                WashDelta = 0,
                Reason = $"Đổi {request.Points} điểm lấy voucher {voucherValue:N0}đ"
            });
            await _rewardRepository.InsertAsync(reward);
            return reward.Id;
        }
    }
}
