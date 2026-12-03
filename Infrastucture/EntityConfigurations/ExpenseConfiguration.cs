using Domain.Entity;
using Infrastucture.Extensions;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastucture.EntityConfigurations
{
    public class ExpenseConfiguration : IEntityTypeConfiguration<Expense>
    {
        public void Configure(EntityTypeBuilder<Expense> builder)
        {
            builder.HasOne(x => x.Company).WithMany().HasForeignKey(x => x.CompanyId);
            builder.HasOne(x => x.Category).WithMany().HasForeignKey(x => x.CategoryId);
            builder.HasIndex(x => new { x.CompanyId, x.ExpenseDate }).IsDescending(false, true);
            builder.HasIndex(x => new { x.CompanyId, x.Status });
            builder.HasIndex(x => x.ExpenseCode);
            builder.ConfigureBaseEntity();
        }
    }
}
