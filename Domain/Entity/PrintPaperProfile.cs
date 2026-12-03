using Domain.Constants;

namespace Domain.Entity;

/// <summary>
/// Cấu hình khổ giấy (mm) độc lập với template. CompanyId = null → profile dùng chung (global).
/// </summary>
public class PrintPaperProfile : BaseEntity, ICompanyOwnedEntity
{
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;

    public decimal WidthMm { get; set; }
    public decimal HeightMm { get; set; }

    /// <summary>Portrait | Landscape.</summary>
    public string Orientation { get; set; } = PrintConstants.Orientation.Portrait;

    public decimal MarginTopMm { get; set; } = PrintConstants.DefaultMarginMm;
    public decimal MarginRightMm { get; set; } = PrintConstants.DefaultMarginMm;
    public decimal MarginBottomMm { get; set; } = PrintConstants.DefaultMarginMm;
    public decimal MarginLeftMm { get; set; } = PrintConstants.DefaultMarginMm;

    public Guid? CompanyId { get; set; }
    public Company? Company { get; set; }

    public void UpdateDetails(
        string name, decimal widthMm, decimal heightMm, string orientation,
        decimal marginTop, decimal marginRight, decimal marginBottom, decimal marginLeft)
    {
        Name = name;
        WidthMm = widthMm;
        HeightMm = heightMm;
        Orientation = orientation;
        MarginTopMm = marginTop;
        MarginRightMm = marginRight;
        MarginBottomMm = marginBottom;
        MarginLeftMm = marginLeft;
    }
}
