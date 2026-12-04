using Domain.Constants;
using Domain.Entity;
using Xunit;

namespace KLaundryApp.Tests;

/// <summary>
/// Promotion engine domain rules (spec §16-19, §32): điều kiện, reward caps,
/// validate cấu hình khi kích hoạt, trạng thái reward.
/// </summary>
public class PromotionDomainTests
{
    private static readonly DateTime Monday = new(2026, 11, 30, 10, 0, 0); // Thứ 2

    private static Promotion NewPromotion(string condition, string reward) => new()
    {
        Name = "Test",
        ConditionType = condition,
        RewardType = reward,
        RewardValue = 15,
        Status = PromotionStatus.Active,
        StartDate = Monday.AddDays(-1),
    };

    [Fact]
    public void PercentOff_Discount_Capped_By_MaxAmount_And_Total()
    {
        var p = NewPromotion(PromotionConditionType.DayOfWeek, PromotionRewardType.PercentOff);
        p.WeekDays = "1,2,3";
        p.RewardMaxAmount = 50000;

        // 15% của 500000 = 75000 → cap 50000
        Assert.Equal(50000, p.EvaluateInstantDiscount(500000, false, 0, Monday));
        // 15% của 200000 = 30000 < cap
        Assert.Equal(30000, p.EvaluateInstantDiscount(200000, false, 0, Monday));
    }

    [Fact]
    public void DayOfWeek_Does_Not_Apply_On_Other_Days()
    {
        var p = NewPromotion(PromotionConditionType.DayOfWeek, PromotionRewardType.PercentOff);
        p.WeekDays = "1,2,3"; // T2-T4

        var friday = new DateTime(2026, 12, 4, 10, 0, 0);
        Assert.Null(p.EvaluateInstantDiscount(500000, false, 0, friday));
        Assert.NotNull(p.EvaluateInstantDiscount(500000, false, 0, Monday));
    }

    [Fact]
    public void NewCustomer_Only_Applies_For_New_Customer()
    {
        var p = NewPromotion(PromotionConditionType.NewCustomer, PromotionRewardType.PercentOff);
        p.RewardValue = 20;
        p.RewardMaxAmount = 30000;

        Assert.Equal(30000, p.EvaluateInstantDiscount(400000, isNewCustomer: true, 0, Monday)); // 20% = 80k → cap 30k
        Assert.Null(p.EvaluateInstantDiscount(400000, isNewCustomer: false, 0, Monday));
    }

    [Fact]
    public void OrderMinValue_Requires_Threshold()
    {
        var p = NewPromotion(PromotionConditionType.OrderMinValue, PromotionRewardType.FixedAmountOff);
        p.RewardValue = 30000;
        p.ConditionAmount = 200000;

        Assert.Null(p.EvaluateInstantDiscount(199000, false, 0, Monday));
        Assert.Equal(30000, p.EvaluateInstantDiscount(200000, false, 0, Monday));
        // Giảm không vượt giá trị đơn (đơn 25000, giảm 30000 → chỉ được 25000)
        var small = NewPromotion(PromotionConditionType.OrderMinValue, PromotionRewardType.FixedAmountOff);
        small.RewardValue = 30000;
        small.ConditionAmount = 20000;
        Assert.Equal(25000, small.EvaluateInstantDiscount(25000, false, 0, Monday));
    }

    [Fact]
    public void Paused_Or_Expired_Promotion_Does_Not_Apply()
    {
        var p = NewPromotion(PromotionConditionType.DayOfWeek, PromotionRewardType.PercentOff);
        p.Pause();
        Assert.Null(p.EvaluateInstantDiscount(500000, false, 0, Monday));

        var expired = NewPromotion(PromotionConditionType.DayOfWeek, PromotionRewardType.PercentOff);
        expired.EndDate = Monday.AddDays(-10);
        Assert.False(expired.IsCurrentlyActive(Monday));
    }

    [Fact]
    public void Activate_Validates_Incomplete_Config()
    {
        var p = new Promotion { Name = "10+1", ConditionType = PromotionConditionType.OrderCount, RewardType = PromotionRewardType.FreeService };
        p.ConditionCount = 10; // thiếu dịch vụ miễn phí
        Assert.Throws<InvalidOperationException>(() => p.Activate());

        p.RewardFreeServiceId = Guid.NewGuid();
        p.Activate();
        Assert.Equal(PromotionStatus.Active, p.Status);

        var badPercent = new Promotion { Name = "x", ConditionType = PromotionConditionType.DayOfWeek, RewardType = PromotionRewardType.PercentOff, RewardValue = 150 };
        Assert.Throws<InvalidOperationException>(() => badPercent.Activate());
    }

    [Fact]
    public void Reward_Redeem_Once_Only_And_Expiry_Enforced()
    {
        var now = DateTime.UtcNow;
        var reward = new CustomerReward
        {
            PartnerId = Guid.NewGuid(),
            RewardType = PromotionRewardType.Voucher,
            RewardValue = 100000,
        };
        reward.Issue("RW001");

        reward.Use(now);
        Assert.Equal(RewardStatus.Used, reward.Status);
        Assert.Throws<InvalidOperationException>(() => reward.Use(now)); // không redeem 2 lần

        var expired = new CustomerReward { PartnerId = Guid.NewGuid(), RewardType = PromotionRewardType.Voucher, RewardValue = 1 };
        expired.Issue("RW002");
        typeof(CustomerReward).GetProperty(nameof(CustomerReward.ExpiresAt))!.SetValue(expired, now.AddDays(-1));
        Assert.False(expired.IsRedeemable(now));

        // Used reward không được thu hồi
        Assert.Throws<InvalidOperationException>(() => reward.Revoke("thu hồi"));
    }

    [Fact]
    public void Free_Service_Reward_Discount_Capped_By_Weight_And_MaxAmount()
    {
        var serviceId = Guid.NewGuid();
        var order = new Order("ORD1", null, null, null, null, OrderStatus.Received, PaymentStatus.Unpaid, null);
        order.AddItem(new OrderItem(serviceId, "Giặt thường", 30000, 1, "kg", 150000, true, 5)); // 5kg * 30k

        var reward = new CustomerReward
        {
            PartnerId = Guid.NewGuid(),
            RewardType = PromotionRewardType.FreeService,
            FreeServiceId = serviceId,
            FreeMaxWeight = 6, // > 5kg → toàn bộ
        };
        // 5kg * 30k = 150k, cap weight 6kg → 150k
        var discount = Application.Promotions.OrderPromotionService.CalcRewardDiscount(reward, order);
        Assert.Equal(150000, discount);

        reward.FreeMaxWeight = 2; // 2kg * 30k = 60k
        Assert.Equal(60000, Application.Promotions.OrderPromotionService.CalcRewardDiscount(reward, order));

        reward.RewardMaxAmount = 40000; // cap thêm 40k
        Assert.Equal(40000, Application.Promotions.OrderPromotionService.CalcRewardDiscount(reward, order));

        // Đơn không có dịch vụ áp dụng → 0
        var otherReward = new CustomerReward { PartnerId = Guid.NewGuid(), RewardType = PromotionRewardType.FreeService, FreeServiceId = Guid.NewGuid() };
        Assert.Equal(0, Application.Promotions.OrderPromotionService.CalcRewardDiscount(otherReward, order));
    }

    [Fact]
    public void Reward_Discount_Never_Exceeds_Amount_Still_Payable()
    {
        var order = new Order("ORD2", null, null, null, null, OrderStatus.Received, PaymentStatus.Unpaid, null);
        order.AddItem(new OrderItem(Guid.NewGuid(), "Giặt", 100000, 1, "kg", 100000, false, 0));
        order.ApplyDiscount(30000, "promo cũ"); // NetTotal còn 70k

        var voucher = new CustomerReward { PartnerId = Guid.NewGuid(), RewardType = PromotionRewardType.Voucher, RewardValue = 90000 };
        Assert.Equal(70000, Application.Promotions.OrderPromotionService.CalcRewardDiscount(voucher, order));

        var percent = new CustomerReward { PartnerId = Guid.NewGuid(), RewardType = PromotionRewardType.PercentOff, RewardValue = 100 };
        Assert.Equal(70000, Application.Promotions.OrderPromotionService.CalcRewardDiscount(percent, order));
    }
}
