using System.Threading.Tasks;

namespace Domain.Interfaces;
public interface ICatalogDbContextMigrationService
{
    Task MigrationAsync();
}
