using System.Reflection;
using Application.Orders.Abstractions;
using Domain.Entity;
using Xunit;

namespace KLaundryApp.Tests;

/// <summary>
/// Architecture guard: khoá ràng buộc dependency direction sau refactor DDD/Clean Architecture.
/// - Application KHÔNG được reference Infrastucture (interface ở Application, impl ở Infrastructure).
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
        Assert.DoesNotContain(refs, r => r.StartsWith("Microsoft.AspNetCore", StringComparison.OrdinalIgnoreCase));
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
}
