using System;
using System.Collections.Generic;

namespace Application.DTOs
{
    public class PrintFieldDto
    {
        public string Path { get; set; } = string.Empty;
        public string Label { get; set; } = string.Empty;
        public string DataType { get; set; } = string.Empty;
        public string? Description { get; set; }
    }

    public class PrintDocumentDefinitionDto
    {
        public string Code { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public string ModelType { get; set; } = string.Empty;
        public List<string> SupportedPaperCodes { get; set; } = new();
        public List<PrintFieldDto> Fields { get; set; } = new();
    }

    public class PrintTemplateListItemDto
    {
        public Guid Id { get; set; }
        public string Code { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public string? Description { get; set; }
        public bool IsActive { get; set; }
        public int? PublishedVersion { get; set; }
        public DateTime? LastModified { get; set; }
        public string? LastModifiedBy { get; set; }
        public bool IsGlobal { get; set; }
    }

    public class PrintTemplateVersionDto
    {
        public Guid Id { get; set; }
        public int Version { get; set; }
        public string Content { get; set; } = string.Empty;
        public string? CssContent { get; set; }
        public string Status { get; set; } = string.Empty;
        public DateTime? PublishedTime { get; set; }
        public string? PublishedBy { get; set; }
        public DateTime DateCreated { get; set; }
        public string? CreatedBy { get; set; }
        /// <summary>Null = bản hệ thống (global); có giá trị = bản của cửa hàng (được sửa).</summary>
        public Guid? CompanyId { get; set; }
    }

    public class PrintTemplateDetailDto
    {
        public Guid Id { get; set; }
        public string Code { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public string? Description { get; set; }
        public bool IsActive { get; set; }
        public bool IsGlobal { get; set; }
        public List<PrintTemplateVersionDto> Versions { get; set; } = new();
    }

    public class PrintPaperProfileDto
    {
        public Guid Id { get; set; }
        public string Code { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public decimal WidthMm { get; set; }
        public decimal HeightMm { get; set; }
        public string Orientation { get; set; } = string.Empty;
        public decimal MarginTopMm { get; set; }
        public decimal MarginRightMm { get; set; }
        public decimal MarginBottomMm { get; set; }
        public decimal MarginLeftMm { get; set; }
        public Guid? CompanyId { get; set; }
    }

    public class PrintTemplateAssignmentDto
    {
        public Guid Id { get; set; }
        public Guid TemplateId { get; set; }
        public Guid TemplateVersionId { get; set; }
        public int TemplateVersion { get; set; }
        public Guid PaperProfileId { get; set; }
        public string PaperProfileCode { get; set; } = string.Empty;
        public bool IsDefault { get; set; }
    }

    public class PrintRenderResultDto
    {
        public string Html { get; set; } = string.Empty;
        public string TemplateCode { get; set; } = string.Empty;
        public int TemplateVersion { get; set; }
        public string PaperProfileCode { get; set; } = string.Empty;
    }
}
