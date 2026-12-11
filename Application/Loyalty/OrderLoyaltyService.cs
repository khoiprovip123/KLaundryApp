using Domain.Constants;
using Domain.Entity;
using Domain.Interfaces;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace Application.Loyalty
{
    /// <summary>
    /// Use case cộng/đảo loyalty khi đơn hoàn thành hoặc bị hủy/xóa.
    /// Idempotent theo IdempotencyKey (unique index) — event/job retry không cấp trùng.
    ///
    /// Chính sách điểm (nhất quán mỗi chương trình):
    /// - AwardOn = delivered  : cộng 1 lượt + điểm trên NetTotal khi đơn chuyển Delivered.
    /// - AwardOn = paid_full  : chỉ cộng khi đơn đã thu đủ (hook gọi cả khi Delivered lẫn khi Payment).
    /// </summary>
    public class OrderLoyaltyService
    {
        private readonly IAsyncRepository<LoyaltyProgram> _programRepository;
        private readonly IAsyncRepository<LoyaltyAccount> _accountRepository;
        private readonly IAsyncRepository<LoyaltyTransaction> _transactionRepository;
        private readonly IAsyncRepository<Order> _orderRepository;

        public OrderLoyaltyService(
            IAsyncRepository<LoyaltyProgram> programRepository,
            IAsyncRepository<LoyaltyAccount> accountRepository,
            IAsyncRepository<LoyaltyTransaction> transactionRepository,
            IAsyncRepository<Order> orderRepository)
        {
            _programRepository = programRepository;
            _accountRepository = accountRepository;
            _transactionRepository = transactionRepository;
            _orderRepository = orderRepository;
        }

        /// <summary>
        /// Cộng điểm thưởng từ milestone promotion vào ledger (idempotent theo idempotencyKey).
        /// Reward kiểu "points" không áp được lên đơn nên không cấp dạng CustomerReward.
        /// </summary>
        public async Task AwardPointsAsync(Guid partnerId, int points, string idempotencyKey, string reason)
        {
            if (points <= 0) return;
            if (await HasTransactionAsync(idempotencyKey)) return; // retry/event chạy lại không cấp trùng

            var account = await GetOrCreateAccountAsync(partnerId);
            await AppendTransactionAsync(account, partnerId,
                type: LoyaltyTransactionType.EarnPoints, pointsDelta: points, washDelta: 0,
                amountEligible: null, sourceType: "promotion", sourceId: null,
                idempotencyKey: idempotencyKey, reason: reason);
        }

        /// <summary>Gọi khi đơn chuyển Delivered (và cả khi payment xong nếu policy paid_full). Idempotent.</summary>
        public async Task AwardOrderAsync(Order order)
        {
            if (order.PartnerId == null) return;

            var program = (await _programRepository.SearchAsync(p => p.Active)).FirstOrDefault();
            if (program == null) return; // chưa bật loyalty cho cửa hàng

            if (program.AwardOn == LoyaltyAwardPolicy.OnPaidFull && order.Residual > 0)
                return; // chờ thu đủ — hook payment sẽ gọi lại

            var account = await GetOrCreateAccountAsync(order.PartnerId.Value);

            // 1 lượt giặt cho đơn hoàn thành — idempotent theo nguồn.
            var washKey = $"order:{order.Id}:wash";
            if (!await HasTransactionAsync(washKey))
            {
                await AppendTransactionAsync(account, order.PartnerId.Value,
                    type: LoyaltyTransactionType.EarnWash, pointsDelta: 0, washDelta: 1,
                    amountEligible: order.NetTotal, sourceType: "order", sourceId: order.Id,
                    idempotencyKey: washKey, reason: $"Đơn {order.Code} hoàn thành");
            }

            // Điểm trên giá trị đơn sau giảm giá — idempotent theo nguồn.
            var points = program.CalcPoints(order.NetTotal);
            if (points > 0)
            {
                var pointsKey = $"order:{order.Id}:points";
                if (!await HasTransactionAsync(pointsKey))
                {
                    await AppendTransactionAsync(account, order.PartnerId.Value,
                        type: LoyaltyTransactionType.EarnPoints, pointsDelta: points, washDelta: 0,
                        amountEligible: order.NetTotal, sourceType: "order", sourceId: order.Id,
                        idempotencyKey: pointsKey, reason: $"Đơn {order.Code}: {order.NetTotal:N0}đ");
                }
            }
        }

        /// <summary>Gọi khi đơn đã cấp loyalty bị hủy/xóa: đảo lượt + điểm bằng giao dịch reversal (không xóa ledger).</summary>
        public async Task ReverseOrderAsync(Order order)
        {
            if (order.PartnerId == null) return;

            var account = (await _accountRepository.SearchAsync(a => a.PartnerId == order.PartnerId)).FirstOrDefault();
            if (account == null) return;

            var sources = await _transactionRepository.SearchAsync(t =>
                t.SourceId == order.Id &&
                (t.Type == LoyaltyTransactionType.EarnWash || t.Type == LoyaltyTransactionType.EarnPoints));

            foreach (var original in sources)
            {
                var reversalKey = $"order:{order.Id}:reversal:{original.Id}";
                if (await HasTransactionAsync(reversalKey)) continue;

                // Điểm/trước đã dùng có thể làm số dư không đủ để đảo → kẹp về mức 0, không âm.
                var pointsDelta = -Math.Min(original.PointsDelta, account.PointsBalance);
                var washDelta = -Math.Min(original.WashDelta, account.WashCount);

                var reversal = new LoyaltyTransaction
                {
                    PartnerId = order.PartnerId.Value,
                    Type = LoyaltyTransactionType.Reversal,
                    PointsDelta = pointsDelta,
                    WashDelta = washDelta,
                    AmountEligible = original.AmountEligible,
                    SourceType = "order",
                    SourceId = order.Id,
                    IdempotencyKey = reversalKey,
                    ReversalOfTransactionId = original.Id,
                    Reason = $"Đảo do đơn {order.Code} bị hủy/xóa"
                };
                account.ApplyTransaction(Math.Min(0, pointsDelta), Math.Min(0, washDelta));
                await _accountRepository.UpdateAsync(account);
                await _transactionRepository.InsertAsync(reversal);
            }
        }

        /// <summary>
        /// Đếm số đơn Delivered của khách (chứa dịch vụ nếu truyền serviceId).
        /// COUNT chạy ở SQL qua SearchQuery — không tải Order về RAM.
        /// ponytail: IQueryable sync-execution (Application không được ref EF);
        /// nếu cần async thuần, thêm CountAsync về sau.
        /// </summary>
        public int CountDeliveredOrders(Guid partnerId, Guid? serviceId)
            => serviceId.HasValue
                ? _orderRepository.SearchQuery(o =>
                        o.PartnerId == partnerId &&
                        o.Status == OrderStatus.Delivered &&
                        o.OrderItems.Any(i => i.ServiceId == serviceId.Value))
                    .Count()
                : _orderRepository.SearchQuery(o =>
                        o.PartnerId == partnerId && o.Status == OrderStatus.Delivered)
                    .Count();

        /// <summary>Tổng NetTotal đơn Delivered (từ periodStart nếu có) — SUM ở SQL.</summary>
        public decimal SumDeliveredNet(Guid partnerId, DateTime? periodStart)
            => _orderRepository.SearchQuery(o =>
                    o.PartnerId == partnerId &&
                    o.Status == OrderStatus.Delivered &&
                    (periodStart == null || o.DateCreated >= periodStart))
                // NetTotal là computed (unmapped) — viết rõ phép trừ để SUM dịch được sang SQL.
                .Sum(o => o.TotalPrice - o.DiscountAmount);

        private async Task<LoyaltyAccount> GetOrCreateAccountAsync(Guid partnerId)
        {
            var account = (await _accountRepository.SearchAsync(a => a.PartnerId == partnerId)).FirstOrDefault();
            if (account != null) return account;

            account = new LoyaltyAccount { PartnerId = partnerId };
            await _accountRepository.InsertAsync(account);
            return account;
        }

        private Task<bool> HasTransactionAsync(string idempotencyKey)
            => Task.FromResult(_transactionRepository
                .SearchQuery(t => t.IdempotencyKey == idempotencyKey)
                .Any()); // EXISTS ở SQL, không tải transaction về

        private async Task AppendTransactionAsync(
            LoyaltyAccount account, Guid partnerId,
            string type, int pointsDelta, int washDelta,
            decimal? amountEligible, string sourceType, Guid? sourceId,
            string idempotencyKey, string reason)
        {
            var tx = new LoyaltyTransaction
            {
                PartnerId = partnerId,
                Type = type,
                PointsDelta = pointsDelta,
                WashDelta = washDelta,
                AmountEligible = amountEligible,
                SourceType = sourceType,
                SourceId = sourceId,
                IdempotencyKey = idempotencyKey,
                Reason = reason
            };
            account.ApplyTransaction(pointsDelta, washDelta);
            await _accountRepository.UpdateAsync(account);
            await _transactionRepository.InsertAsync(tx);
        }
    }
}
