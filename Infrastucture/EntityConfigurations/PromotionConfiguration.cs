using Domain.Entity;
using Infrastucture.Extensions;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastucture.EntityConfigurations
{
    public class PromotionConfiguration : IEntityTypeConfiguration<Promotion>
    {
        public void Configure(EntityTypeBuilder<Promotion> builder)
        {
            builder.HasOne(x => x.Company).WithMany().HasForeignKey(x => x.CompanyId);
            builder.HasIndex(x => new { x.CompanyId, x.Status });
            builder.HasOne(x => x.ConditionService).WithMany().HasForeignKey(x => x.ConditionServiceId);
            builder.HasOne(x => x.RewardFreeService).WithMany().HasForeignKey(x => x.RewardFreeServiceId);
            builder.ConfigureBaseEntity();
        }
    }

    public class CustomerRewardConfiguration : IEntityTypeConfiguration<CustomerReward>
    {
        public void Configure(EntityTypeBuilder<CustomerReward> builder)
        {
            builder.HasOne(x => x.Company).WithMany().HasForeignKey(x => x.CompanyId);
            builder.HasOne(x => x.Partner).WithMany().HasForeignKey(x => x.PartnerId);
            builder.HasOne(x => x.Promotion).WithMany().HasForeignKey(x => x.PromotionId);
            builder.HasIndex(x => new { x.CompanyId, x.PartnerId, x.Status });
            // Chống cấp trùng milestone/voucher khi retry.
            builder.HasIndex(x => x.SourceKey).IsUnique().HasFilter("\"SourceKey\" IS NOT NULL");
            builder.ConfigureBaseEntity();
        }
    }

    public class RewardRedemptionConfiguration : IEntityTypeConfiguration<RewardRedemption>
    {
        public void Configure(EntityTypeBuilder<RewardRedemption> builder)
        {
            builder.HasOne(x => x.Company).WithMany().HasForeignKey(x => x.CompanyId);
            // Một reward chỉ redeem được một lần — unique constraint chống double-click/concurrent.
            builder.HasIndex(x => x.CustomerRewardId).IsUnique();
            builder.HasOne(x => x.Order).WithMany().HasForeignKey(x => x.OrderId);
            builder.ConfigureBaseEntity();
        }
    }

    public class PromotionUsageConfiguration : IEntityTypeConfiguration<PromotionUsage>
    {
        public void Configure(EntityTypeBuilder<PromotionUsage> builder)
        {
            builder.HasOne(x => x.Company).WithMany().HasForeignKey(x => x.CompanyId);
            builder.HasOne(x => x.Promotion).WithMany().HasForeignKey(x => x.PromotionId);
            builder.HasOne(x => x.Order).WithMany().HasForeignKey(x => x.OrderId);
            builder.HasIndex(x => new { x.CompanyId, x.PartnerId });
            // Chống áp trùng promotion lên cùng một đơn khi retry.
            builder.HasIndex(x => new { x.PromotionId, x.OrderId }).IsUnique();
            builder.ConfigureBaseEntity();
        }
    }
}
