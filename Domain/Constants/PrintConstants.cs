namespace Domain.Constants;

/// <summary>
/// Hằng số dùng chung cho module Printing (template mẫu in). Không phụ thuộc thư viện render.
/// </summary>
public static class PrintConstants
{
    /// <summary>Giới hạn kích thước nội dung template (HTML + Scriban) để chống abuse.</summary>
    public const int MaxTemplateContentLength = 200_000;

    /// <summary>Giới hạn kích thước HTML sau render (tránh render khổng lồ).</summary>
    public const int MaxRenderedHtmlLength = 5_000_000;

    /// <summary>Timeout render (giây) — Scriban là CPU-bound, cần chặn template bệnh hoạn.</summary>
    public const int RenderTimeoutSeconds = 10;

    /// <summary>Số vòng lặp tối đa cho Scriban.</summary>
    public const int LoopLimit = 10_000;

    /// <summary>Chặn đệ quy template.</summary>
    public const int RecursiveLimit = 100;

    public static class VersionStatus
    {
        public const string Draft = "Draft";
        public const string Published = "Published";
        public const string Archived = "Archived";
    }

    public static class PaperCode
    {
        public const string A4 = "A4";
        public const string A5 = "A5";
        public const string A6 = "A6";
        public const string K80 = "K80";
        public const string Custom = "CUSTOM";
    }

    public static class Orientation
    {
        public const string Portrait = "Portrait";
        public const string Landscape = "Landscape";
    }

    /// <summary>Kích thước mặc định (mm) cho các khổ giấy dựng sẵn.</summary>
    public static readonly (string Code, string Name, decimal Width, decimal Height)[] DefaultPaperProfiles =
    {
        (PaperCode.A4, "A4 (210 × 297 mm)", 210m, 297m),
        (PaperCode.A5, "A5 (148 × 210 mm)", 148m, 210m),
        (PaperCode.A6, "A6 (105 × 148 mm)", 105m, 148m),
        (PaperCode.K80, "K80 (80 mm)", 80m, 200m),
    };

    /// <summary>Margin mặc định (mm) cho mọi profile mới.</summary>
    public const decimal DefaultMarginMm = 10m;
}
