using System;
using System.Linq;
using Application.Printing.Abstractions;
using Domain.Constants;
using Domain.Entity;
using Infrastucture.Rendering.Printing;
using Scriban;
using Scriban.Runtime;
using Xunit;

namespace KLaundryApp.Tests;

public class PrintTemplateVersionDomainTests
{
    [Fact]
    public void Draft_CanBeEdited_Published_IsImmutable()
    {
        var version = new PrintDocumentTemplateVersion { Content = "a", Status = PrintConstants.VersionStatus.Draft };

        version.UpdateContent("b", null);
        Assert.Equal("b", version.Content);

        version.Publish("u1", DateTime.UtcNow);
        Assert.Equal(PrintConstants.VersionStatus.Published, version.Status);
        Assert.NotNull(version.PublishedTime);

        Assert.Throws<InvalidOperationException>(() => version.UpdateContent("c", null));
        Assert.Equal("b", version.Content);
    }

    [Fact]
    public void Archive_OnlyAffectsPublished()
    {
        var draft = new PrintDocumentTemplateVersion { Status = PrintConstants.VersionStatus.Draft };
        draft.Archive();
        Assert.Equal(PrintConstants.VersionStatus.Draft, draft.Status);

        var published = new PrintDocumentTemplateVersion { Status = PrintConstants.VersionStatus.Published };
        published.Archive();
        Assert.Equal(PrintConstants.VersionStatus.Archived, published.Status);
    }
}

public class ScribanPrintTemplateValidatorTests
{
    private static IPrintDocumentDefinition Definition() =>
        new LaundryInvoiceDefinition(new LaundryInvoiceDataProvider(new StubOrderReadService()));

    [Fact]
    public void ValidTemplate_Passes()
    {
        var result = new ScribanPrintTemplateValidator().Validate(
            "{{ o.company.name }} - {{ o.invoice.totalAmount | money }}", Definition());
        Assert.True(result.IsValid, string.Join(" | ", result.Errors));
    }

    [Fact]
    public void UnknownField_Fails()
    {
        var result = new ScribanPrintTemplateValidator().Validate("{{ o.secret.key }}", Definition());
        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, e => e.Contains("o.secret"));
    }

    [Fact]
    public void ForbiddenInclude_Fails()
    {
        var result = new ScribanPrintTemplateValidator().Validate("{{ include 'x' }}", Definition());
        Assert.False(result.IsValid);
    }

    [Fact]
    public void SyntaxError_Fails()
    {
        var result = new ScribanPrintTemplateValidator().Validate("{{ if }}", Definition());
        Assert.False(result.IsValid);
    }

    [Fact]
    public void TooLarge_Fails()
    {
        var content = new string('x', PrintConstants.MaxTemplateContentLength + 1);
        var result = new ScribanPrintTemplateValidator().Validate(content, Definition());
        Assert.False(result.IsValid);
    }
}

public class PrintTemplateRenderTests
{
    private static TemplateContext NewContext(LaundryInvoicePrintModel model)
    {
        var context = new TemplateContext
        {
            MemberRenamer = member => char.ToLowerInvariant(member.Name[0]) + member.Name.Substring(1),
            EnableRelaxedMemberAccess = true,
        };
        context.PushGlobal(new ScriptObject { ["o"] = ScriptModelBuilder.Build(model) });
        context.BuiltinObject.Import("money", new Func<decimal, string>(PrintFunctions.Money));
        context.BuiltinObject.Import("fmt_date", new Func<DateTime, string, string>(PrintFunctions.Date));
        return context;
    }

    [Fact]
    public async System.Threading.Tasks.Task DefaultTemplate_RendersLoopAndMoneyAndDate()
    {
        var model = LaundryInvoiceDataProvider.Sample();
        var template = Template.Parse(DefaultLaundryInvoiceTemplate.Content);

        var html = await template.RenderAsync(NewContext(model));

        Assert.Contains("Tiệm Giặt Sạch 24h", html);
        Assert.Contains("Giặt sấy theo kg", html);
        Assert.Contains("250.000", html);
        Assert.Contains("₫", html);
    }

    [Fact]
    public async System.Threading.Tasks.Task Condition_Loop_And_NullSafe_Work()
    {
        var content = "{{ if o.invoice.paidAmount > 0 }}PAID{{ else }}UNPAID{{ end }}"
                    + "{{ for line in o.lines }}{{ line.index }}:{{ line.name }};{{ end }}"
                    + "[{{ o.customer.notes }}]";

        var html = await Template.Parse(content).RenderAsync(NewContext(LaundryInvoiceDataProvider.Sample()));

        Assert.Contains("PAID", html);
        Assert.Contains("1:Giặt sấy theo kg;2:Áo vest (giặt khô);", html);
        Assert.Contains("[]", html); // field không tồn tại → rỗng, không throw
    }
}

/// <summary>Stub cho definition (không chạm DB) — chỉ cần instance để lấy metadata fields.</summary>
internal sealed class StubOrderReadService : global::Application.Orders.Abstractions.IOrderReadService
{
    public System.Threading.Tasks.Task<global::Application.DTOs.OrderPrintDto?> GetOrderPrintDataAsync(
        Guid orderId, System.Threading.CancellationToken cancellationToken)
        => System.Threading.Tasks.Task.FromResult<global::Application.DTOs.OrderPrintDto?>(null);

    // Các member còn lại của IOrderReadService không dùng trong test → NotImplemented.
    public System.Threading.Tasks.Task<global::Application.DTOs.PagedResult<global::Application.DTOs.OrderDto>> GetOrdersAsync(
        int limit, int offset, Guid? partnerId, string? search, string? status,
        DateTime? dateFrom, DateTime? dateTo, System.Threading.CancellationToken cancellationToken)
        => throw new NotImplementedException();

    public System.Threading.Tasks.Task<global::Application.DTOs.OrderDto?> GetOrderByIdAsync(
        Guid orderId, System.Threading.CancellationToken cancellationToken)
        => throw new NotImplementedException();
}
