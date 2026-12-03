using Domain.Entity;
using Infrastucture.Extensions;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastucture.EntityConfigurations
{
    public class PrintDocumentTemplateVersionConfiguration : IEntityTypeConfiguration<PrintDocumentTemplateVersion>
    {
        public void Configure(EntityTypeBuilder<PrintDocumentTemplateVersion> builder)
        {
            builder.ToTable("PrintDocumentTemplateVersions");

            builder.HasKey(x => x.Id);
            builder.Property(x => x.Content).IsRequired().HasColumnType("text");
            builder.Property(x => x.CssContent).HasColumnType("text");
            builder.Property(x => x.Status).IsRequired().HasMaxLength(20);
            builder.Property(x => x.PublishedBy).HasMaxLength(450);

            builder.HasOne(x => x.Template)
                .WithMany(t => t.Versions)
                .HasForeignKey(x => x.TemplateId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.HasOne(x => x.Company)
                .WithMany()
                .HasForeignKey(x => x.CompanyId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.HasIndex(x => new { x.TemplateId, x.Version }).IsUnique();
            builder.HasIndex(x => new { x.TemplateId, x.Status });

            builder.ConfigureBaseEntity();
        }
    }
}
