using Domain.Entity;
using Infrastucture.Extensions;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastucture.EntityConfigurations
{
    public class PrintTemplateAssignmentConfiguration : IEntityTypeConfiguration<PrintTemplateAssignment>
    {
        public void Configure(EntityTypeBuilder<PrintTemplateAssignment> builder)
        {
            builder.ToTable("PrintTemplateAssignments");

            builder.HasKey(x => x.Id);

            builder.HasOne(x => x.Template)
                .WithMany()
                .HasForeignKey(x => x.TemplateId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.HasOne(x => x.TemplateVersion)
                .WithMany()
                .HasForeignKey(x => x.TemplateVersionId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.HasOne(x => x.PaperProfile)
                .WithMany()
                .HasForeignKey(x => x.PaperProfileId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.HasOne(x => x.Company)
                .WithMany()
                .HasForeignKey(x => x.CompanyId)
                .OnDelete(DeleteBehavior.Restrict);

            // Chỉ một assignment default cho mỗi template trong một company.
            builder.HasIndex(x => new { x.CompanyId, x.TemplateId })
                .IsUnique()
                .HasFilter("\"IsDefault\" = TRUE");
            builder.HasIndex(x => new { x.TemplateId, x.IsDefault });

            builder.ConfigureBaseEntity();
        }
    }
}
