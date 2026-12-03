using Domain.Entity;
using Infrastucture.Extensions;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastucture.EntityConfigurations
{
    public class LoyaltyProgramConfiguration : IEntityTypeConfiguration<LoyaltyProgram>
    {
        public void Configure(EntityTypeBuilder<LoyaltyProgram> builder)
        {
            builder.HasOne(x => x.Company).WithMany().HasForeignKey(x => x.CompanyId);
            builder.HasIndex(x => new { x.CompanyId, x.Active });
            builder.ConfigureBaseEntity();
        }
    }

    public class LoyaltyAccountConfiguration : IEntityTypeConfiguration<LoyaltyAccount>
    {
        public void Configure(EntityTypeBuilder<LoyaltyAccount> builder)
        {
            builder.HasOne(x => x.Company).WithMany().HasForeignKey(x => x.CompanyId);
            builder.HasOne(x => x.Partner).WithMany().HasForeignKey(x => x.PartnerId);
            // Một tài khoản loyalty duy nhất cho mỗi khách trong mỗi company.
            builder.HasIndex(x => new { x.CompanyId, x.PartnerId }).IsUnique();
            builder.ConfigureBaseEntity();
        }
    }

    public class LoyaltyTransactionConfiguration : IEntityTypeConfiguration<LoyaltyTransaction>
    {
        public void Configure(EntityTypeBuilder<LoyaltyTransaction> builder)
        {
            builder.HasOne(x => x.Company).WithMany().HasForeignKey(x => x.CompanyId);
            builder.HasOne(x => x.Partner).WithMany().HasForeignKey(x => x.PartnerId);
            builder.HasIndex(x => new { x.CompanyId, x.PartnerId, x.DateCreated }).IsDescending(false, false, true);
            // Chống cấp trùng khi event/job retry: một nguồn phát sinh chỉ ghi một dòng ledger.
            builder.HasIndex(x => x.IdempotencyKey).IsUnique().HasFilter("\"IdempotencyKey\" IS NOT NULL");
            builder.ConfigureBaseEntity();
        }
    }
}
