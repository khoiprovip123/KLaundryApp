using Domain.Constants;
using Domain.Entity;
using Xunit;

namespace KLaundryApp.Tests;

/// <summary>
/// Loyalty domain rules (spec §12-13, §32): quy đổi điểm, không âm số dư,
/// điều chỉnh phải qua ledger (ApplyTransaction).
/// </summary>
public class LoyaltyDomainTests
{
    [Fact]
    public void Points_Calculation_Floors()
    {
        var program = new LoyaltyProgram { PointsPerUnit = 10000, PointValue = 1000 };
        Assert.Equal(0, program.CalcPoints(9999));
        Assert.Equal(1, program.CalcPoints(10000));
        Assert.Equal(15, program.CalcPoints(159000));
        Assert.Equal(0, program.CalcPoints(-1));
    }

    [Fact]
    public void Balance_Cannot_Go_Negative()
    {
        var account = new LoyaltyAccount { PartnerId = Guid.NewGuid() };
        account.ApplyTransaction(3, 1);

        Assert.Equal(3, account.PointsBalance);
        Assert.Equal(1, account.WashCount);

        Assert.Throws<InvalidOperationException>(() => account.ApplyTransaction(-4, 0));
        Assert.Throws<InvalidOperationException>(() => account.ApplyTransaction(0, -2));

        account.ApplyTransaction(-3, -1);
        Assert.Equal(0, account.PointsBalance);
        Assert.Equal(0, account.WashCount);
    }

    [Fact]
    public void Program_Config_Validation()
    {
        var program = new LoyaltyProgram();
        Assert.Throws<ArgumentException>(() => program.UpdateDetails("", 10000, 1000, LoyaltyAwardPolicy.OnDelivered));
        Assert.Throws<ArgumentException>(() => program.UpdateDetails("P", 0, 1000, LoyaltyAwardPolicy.OnDelivered));
        Assert.Throws<ArgumentException>(() => program.UpdateDetails("P", 10000, 1000, "không hợp lệ"));
        program.UpdateDetails("P", 5000, 500, LoyaltyAwardPolicy.OnPaidFull);
        Assert.Equal(LoyaltyAwardPolicy.OnPaidFull, program.AwardOn);
    }

    [Fact]
    public void FinanceCategory_Requires_Name()
    {
        var category = new FinanceCategory { Kind = "expense" };
        Assert.Throws<ArgumentException>(() => category.UpdateDetails(" "));
        category.UpdateDetails(" Tiền điện ");
        Assert.Equal("Tiền điện", category.Name);
    }
}
