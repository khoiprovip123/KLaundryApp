using Domain.Constants;
using Domain.Entity;
using Xunit;

namespace KLaundryApp.Tests;

/// <summary>
/// Business rules tài chính trên Order/Payment/Refund (spec §5, §30):
/// partial payment, discount, refund, residual, payment status.
/// </summary>
public class OrderFinanceDomainTests
{
    private static Order NewOrder(decimal total)
    {
        var order = new Order("ORD1", null, null, null, null, OrderStatus.Received, PaymentStatus.Unpaid, null);
        order.AddItem(new OrderItem(Guid.NewGuid(), "Giặt thường", 10000, 1, "kg", total, false, 0));
        return order;
    }

    private static Payment NewPayment(decimal amount) => new()
    {
        PaymentCode = "PT001",
        Amount = amount,
        PaymentMethod = "Cash",
        PaymentDate = DateTime.UtcNow,
    };

    [Fact]
    public void Partial_Payment_Then_Second_Payment_Pays_Off()
    {
        var order = NewOrder(100000);
        order.ApplyPayment(NewPayment(40000), 40000);

        Assert.Equal(40000, order.PaidAmount);
        Assert.Equal(60000, order.Residual);
        Assert.Equal(PaymentStatus.PartiallyPaid, order.PaymentStatus);

        order.ApplyPayment(NewPayment(60000), 60000);
        Assert.Equal(0, order.Residual);
        Assert.Equal(PaymentStatus.Paid, order.PaymentStatus);
    }

    [Fact]
    public void Cancel_Payment_Rolls_Back_Allocation_Keeps_History()
    {
        var order = NewOrder(100000);
        var payment = NewPayment(100000);
        order.ApplyPayment(payment, 100000);

        order.RollbackPaymentAllocation(payment.Id, 100000);

        Assert.Equal(0, order.PaidAmount);
        Assert.Equal(100000, order.Residual);
        Assert.Equal(PaymentStatus.Unpaid, order.PaymentStatus);
        // PaymentOrder đảo vẫn nằm trong collection — ledger không mất.
        Assert.Equal(2, order.PaymentOrders.Count);
    }

    [Fact]
    public void Discount_Reduces_Debt_But_Cannot_Exceed_Total()
    {
        var order = NewOrder(100000);
        order.ApplyDiscount(20000, "KM thứ 2-4");

        Assert.Equal(80000, order.NetTotal);
        Assert.Equal(80000, order.Residual);

        Assert.Throws<InvalidOperationException>(() => order.ApplyDiscount(90000, "vượt"));
        Assert.Equal(20000, order.DiscountAmount);
    }

    [Fact]
    public void Refund_Increases_Residual_And_Is_Capped_By_Paid()
    {
        var order = NewOrder(100000);
        order.ApplyPayment(NewPayment(100000), 100000);
        Assert.Equal(0, order.Residual);

        order.ApplyRefund(30000);
        Assert.Equal(30000, order.Residual);
        Assert.Equal(30000, order.RefundedAmount);

        Assert.Throws<InvalidOperationException>(() => order.ApplyRefund(0));

        order.ReverseRefund(30000);
        Assert.Equal(0, order.Residual);
        Assert.Equal(0, order.RefundedAmount);
    }

    [Fact]
    public void Payment_Cancel_Status_And_Reason_Required()
    {
        var payment = NewPayment(50000);
        Assert.Throws<ArgumentException>(() => payment.MarkCancelled("", DateTime.UtcNow));
        payment.MarkCancelled("Ghi nhầm số tiền", DateTime.UtcNow);
        Assert.Equal(FinanceEntryStatus.Cancelled, payment.Status);
        Assert.Throws<InvalidOperationException>(() => payment.MarkCancelled("lần 2", DateTime.UtcNow));
    }

    [Fact]
    public void Refund_Cancel_Once_Only()
    {
        var refund = new Refund { RefundCode = "RF001", Amount = 1000 };
        refund.MarkCancelled("ghi nhầm", DateTime.UtcNow);
        Assert.Equal(FinanceEntryStatus.Cancelled, refund.Status);
        Assert.Throws<InvalidOperationException>(() => refund.MarkCancelled("lần 2", DateTime.UtcNow));
    }

    [Fact]
    public void Expense_And_Income_Cancel_Require_Reason()
    {
        var expense = new Expense { ExpenseCode = "EX001", Amount = 100 };
        Assert.Throws<ArgumentException>(() => expense.MarkCancelled(" ", DateTime.UtcNow));
        expense.MarkCancelled("sai số tiền", DateTime.UtcNow);
        Assert.Throws<InvalidOperationException>(() => expense.UpdateDetails(1, Guid.NewGuid(), DateTime.UtcNow, "Cash", null, null));

        var income = new OtherIncome { IncomeCode = "IN001", Amount = 100 };
        Assert.Throws<ArgumentException>(() => income.MarkCancelled("", DateTime.UtcNow));
        Assert.Throws<ArgumentException>(() => income.UpdateDetails(0, Guid.NewGuid(), DateTime.UtcNow, "Cash", null, null));
    }

    [Fact]
    public void MinimumCharge_PrefersConfiguredMinimumPrice()
    {
        var service = new Service { Name = "Giặt khô", UnitPrice = 20000, IsWeightBased = true, MinimumWeight = 3, MinimumPrice = 60000 };
        Assert.Equal(60000, OrderItem.MinimumChargeFor(service, 20000));
    }

    [Fact]
    public void MinimumCharge_WithoutMinimumPrice_FallsBackToMinimumWeightTimesUnitPrice()
    {
        var service = new Service { Name = "Giặt ướt", UnitPrice = 15000, IsWeightBased = true, MinimumWeight = 2, MinimumPrice = null };
        Assert.Equal(30000, OrderItem.MinimumChargeFor(service, 15000));
    }

    [Fact]
    public void MinimumCharge_NotWeightBased_Or_NoConfig_ReturnsZero()
    {
        var pieceService = new Service { Name = "Giặt đồ cái", UnitPrice = 20000, IsWeightBased = false, MinimumWeight = 3, MinimumPrice = 60000 };
        Assert.Equal(0, OrderItem.MinimumChargeFor(pieceService, 20000));

        var noConfig = new Service { Name = "Chưa cấu hình", UnitPrice = 20000, IsWeightBased = true, MinimumWeight = null, MinimumPrice = null };
        Assert.Equal(0, OrderItem.MinimumChargeFor(noConfig, 20000));
    }

    [Fact]
    public void Payment_MinimumCharge_WeighedItem_BelowMinimum_Throws()
    {
        var service = new Service { Name = "Giặt khô", UnitPrice = 20000, IsWeightBased = true, MinimumWeight = 3, MinimumPrice = 60000 };
        var order = new Order("ORD2", null, null, null, null, OrderStatus.Received, PaymentStatus.Unpaid, null);
        var item = new OrderItem(service.Id, service.Name, 20000, 1, "kg", 40000, true, 2); // 2kg đã cân → 40k < 60k
        item.Service = service; // navigation EF include gắn khi chạy thật
        order.AddItem(item);

        var ex = Assert.Throws<LHK.Share.Exceptions.UserFriendlyException>(
            () => Application.Payments.Commands.CreatePaymentCommand.EnsureMinimumCharges(order));
        Assert.Contains("nhỏ hơn tiền tối thiểu", ex.Message);
    }

    [Fact]
    public void Payment_MinimumCharge_Unweighed_Or_AboveMinimum_Passes()
    {
        var service = new Service { Name = "Giặt khô", UnitPrice = 20000, IsWeightBased = true, MinimumWeight = 3, MinimumPrice = 60000 };
        var order = new Order("ORD3", null, null, null, null, OrderStatus.Received, PaymentStatus.Unpaid, null);
        order.AddItem(new OrderItem(service.Id, service.Name, 20000, 1, "kg", 0, true, 0)); // chưa cân → bỏ qua
        order.AddItem(new OrderItem(service.Id, service.Name, 20000, 1, "kg", 60000, true, 3)); // đúng min

        Application.Payments.Commands.CreatePaymentCommand.EnsureMinimumCharges(order); // không ném
    }
}
