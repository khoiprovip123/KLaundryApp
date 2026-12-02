using System.Reflection;
using Application.Orders.Abstractions;
using Domain.Entity;
using Xunit;

namespace KLaundryApp.Tests;

/// <summary>
/// Architecture guard: khoá ràng buộc dependency direction sau refactor DDD/Clean Architecture.
/// - Application KHÔNG được reference Infrastucture (interface ở Application, impl ở Infrastructure).
/// - Application KHÔNG được reference EF Core / ASP.NET web (ngoại lệ Identity đã chốt riêng).
/// - Domain KHÔNG được reference EF Core / Kafka / ASP.NET (ngoại lệ Identity đã chốt riêng).
/// - Infrastructure PHẢI reference Application (implement interface + read service).
/// </summary>
public class ArchitectureTests
{
    private static readonly Assembly ApplicationAssembly = typeof(IOrderReadService).Assembly;
    private static readonly Assembly DomainAssembly = typeof(Order).Assembly;
    private static readonly Assembly InfrastructureAssembly = typeof(Infrastucture.Data.LaundryDbContext).Assembly;

    private static string[] ReferencedAssemblies(Assembly assembly)
        => assembly.GetReferencedAssemblies().Select(a => a.Name ?? string.Empty).ToArray();

    [Fact]
    public void Application_MustNotReference_Infrastructure()
    {
        var refs = ReferencedAssemblies(ApplicationAssembly);

        Assert.DoesNotContain(refs, r => r.StartsWith("Infrastucture", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public void Application_MustNotReference_EntityFrameworkOrPresentation()
    {
        var refs = ReferencedAssemblies(ApplicationAssembly);

        Assert.DoesNotContain(refs, r => r.StartsWith("Microsoft.EntityFrameworkCore", StringComparison.OrdinalIgnoreCase));
        // Microsoft.AspNetCore.Identity là shared-kernel exception đã chốt (UserManager/SignInManager);
        // các ASP.NET Core web package khác (Http/Mvc/...) vẫn bị cấm.
        Assert.DoesNotContain(refs, r => r.StartsWith("Microsoft.AspNetCore", StringComparison.OrdinalIgnoreCase)
            && r != "Microsoft.AspNetCore.Identity");
    }

    [Fact]
    public void Domain_MustNotReference_EntityFrameworkOrKafkaOrPresentation()
    {
        var refs = ReferencedAssemblies(DomainAssembly);

        Assert.DoesNotContain(refs, r => r.StartsWith("Microsoft.EntityFrameworkCore", StringComparison.OrdinalIgnoreCase));
        Assert.DoesNotContain(refs, r => r.StartsWith("Confluent.Kafka", StringComparison.OrdinalIgnoreCase));
        Assert.DoesNotContain(refs, r => r.StartsWith("Microsoft.AspNetCore.Http", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public void Infrastructure_MustReference_Application()
    {
        var refs = ReferencedAssemblies(InfrastructureAssembly);

        Assert.Contains(refs, r => r == "Application");
    }

    /// <summary>
    /// Kiểm soát IgnoreQueryFilters: chỉ được dùng ở đúng file allowlist (login path —
    /// chưa có claim company, query giới hạn theo membership của chính user).
    /// Mọi usage mới phải được review và thêm allowlist có lý do.
    /// </summary>
    [Fact]
    public void IgnoreQueryFilters_IsConfinedToAllowlistedLoginPath()
    {
        var repoRoot = FindRepoRoot();
        var allowed = new[]
        {
            Path.Combine("Infrastucture", "Persistence", "Services", "PermissionGroupService.cs"),
        };

        // Ghép chuỗi để source của test không tự khớp needle.
        var needle = string.Concat(".IgnoreQueryFilters", "(");

        var offenders = Directory
            .EnumerateFiles(repoRoot, "*.cs", SearchOption.AllDirectories)
            .Where(f => !f.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}")
                        && !f.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}")
                        && !f.Contains($"{Path.DirectorySeparatorChar}Migrations{Path.DirectorySeparatorChar}")
                        && !f.Contains($"{Path.DirectorySeparatorChar}tests{Path.DirectorySeparatorChar}"))
            .Where(f => File.ReadLines(f).Any(line => line.Contains(needle, StringComparison.Ordinal)))
            .Select(f => Path.GetRelativePath(repoRoot, f))
            .Where(relative => !allowed.Contains(relative))
            .ToList();

        Assert.True(
            offenders.Count == 0,
            "IgnoreQueryFilters xuất hiện ngoài allowlist (rủi ro bỏ qua tenant filter):\n"
            + string.Join("\n", offenders));
    }

    private static string FindRepoRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "LaundryAPI.sln")))
            dir = dir.Parent;

        Assert.NotNull(dir);
        return dir!.FullName;
    }
}
