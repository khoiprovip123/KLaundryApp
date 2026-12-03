using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using Application.Printing.Abstractions;
using Domain.Constants;
using Scriban;

namespace Infrastucture.Rendering.Printing;

/// <summary>
/// Validate template trước khi lưu/publish: cú pháp Scriban, field hợp lệ, kích thước,
/// function bị cấm. Không dựa vào runtime để phát hiện lỗi.
/// </summary>
public sealed class ScribanPrintTemplateValidator : IPrintTemplateValidator
{
    // Không cho include/import/func: template không được nạp nội dung ngoài hoặc định nghĩa hàm.
    private static readonly string[] ForbiddenKeywords = { "include ", "import ", "using ", "func " };

    private static readonly Regex FieldAccess = new(@"\bo\.([A-Za-z_][A-Za-z0-9_]*)", RegexOptions.Compiled);

    public PrintValidationResult Validate(string content, IPrintDocumentDefinition definition)
    {
        var errors = new List<string>();
        content ??= string.Empty;

        if (string.IsNullOrWhiteSpace(content))
            errors.Add("Nội dung template không được để trống.");
        if (content.Length > PrintConstants.MaxTemplateContentLength)
            errors.Add($"Nội dung template vượt giới hạn {PrintConstants.MaxTemplateContentLength:N0} ký tự.");
        if (errors.Count > 0)
            return PrintValidationResult.Fail(errors);

        foreach (var keyword in ForbiddenKeywords)
        {
            if (content.Contains(keyword, StringComparison.OrdinalIgnoreCase))
                errors.Add($"Không được dùng cấu trúc '{keyword.Trim()}' trong template.");
        }

        var template = Template.Parse(content);
        if (template.HasErrors)
        {
            errors.AddRange(template.Messages.Select(m => m.ToString()));
        }
        else
        {
            var allowedRoots = definition.Fields
                .Select(f => f.Path)
                .Where(p => p.StartsWith("o.", StringComparison.OrdinalIgnoreCase))
                .Select(p => p.Substring(2).Split(new[] { '.', '[' })[0])
                .ToHashSet(StringComparer.OrdinalIgnoreCase);

            foreach (Match match in FieldAccess.Matches(content))
            {
                var root = match.Groups[1].Value;
                if (!allowedRoots.Contains(root))
                    errors.Add($"Field '{match.Value}' không tồn tại trong loại tài liệu '{definition.Code}'.");
            }
        }

        return errors.Count == 0 ? PrintValidationResult.Ok() : PrintValidationResult.Fail(errors.Distinct());
    }
}
