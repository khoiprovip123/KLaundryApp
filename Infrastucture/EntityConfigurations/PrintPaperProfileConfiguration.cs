using Domain.Entity;
using Infrastucture.Extensions;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastucture.EntityConfigurations
{
    public class PrintPaperProfileConfiguration : IEntityTypeConfiguration<PrintPaperProfile>
    {
        public void Configure(EntityTypeBuilder<PrintPaperProfile> builder)
        {
            builder.ToTable("PrintPaperProfiles");

            builder.HasKey(x => x.Id);
            builder.Property(x => x.Code).IsRequired().HasMaxLength(20);
            builder.Property(x => x.Name).IsRequired().HasMaxLength(200);
            builder.Property(x => x.Orientation).IsRequired().HasMaxLength(20);
            builder.Property(x => x.WidthMm).HasPrecision(8, 2);
            builder.Property(x => x.HeightMm).HasPrecision(8, 2);
            builder.Property(x => x.MarginTopMm).HasPrecision(8, 2);
            builder.Property(x => x.MarginRightMm).HasPrecision(8, 2);
            builder.Property(x => x.MarginBottomMm).HasPrecision(8, 2);
            builder.Property(x => x.MarginLeftMm).HasPrecision(8, 2);

            builder.HasOne(x => x.Company)
                .WithMany()
                .HasForeignKey(x => x.CompanyId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.HasIndex(x => new { x.CompanyId, x.Code }).IsUnique();
            builder.HasIndex(x => x.Code).IsUnique().HasFilter("\"CompanyId\" IS NULL");

            builder.ConfigureBaseEntity();
        }
    }
}
