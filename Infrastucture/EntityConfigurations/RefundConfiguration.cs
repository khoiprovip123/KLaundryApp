using Domain.Entity;
using Infrastucture.Extensions;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastucture.EntityConfigurations
{
    public class RefundConfiguration : IEntityTypeConfiguration<Refund>
    {
        public void Configure(EntityTypeBuilder<Refund> builder)
        {
            builder.HasOne(x => x.Company).WithMany().HasForeignKey(x => x.CompanyId);
            builder.HasIndex(x => new { x.CompanyId, x.DateCreated }).IsDescending(false, true);
            builder.HasIndex(x => new { x.CompanyId, x.PartnerId });
            builder.HasOne(x => x.Order).WithMany().HasForeignKey(x => x.OrderId);
            builder.ConfigureBaseEntity();
        }
    }
}
