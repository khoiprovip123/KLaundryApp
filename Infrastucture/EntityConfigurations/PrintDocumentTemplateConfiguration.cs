using Domain.Entity;
using Infrastucture.Extensions;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastucture.EntityConfigurations
{
    public class PrintDocumentTemplateConfiguration : IEntityTypeConfiguration<PrintDocumentTemplate>
    {
        public void Configure(EntityTypeBuilder<PrintDocumentTemplate> builder)
        {
            builder.ToTable("PrintDocumentTemplates");

            builder.HasKey(x => x.Id);
            builder.Property(x => x.Code).IsRequired().HasMaxLength(100);
            builder.Property(x => x.Name).IsRequired().HasMaxLength(200);
            builder.Property(x => x.Description).HasMaxLength(500);

            builder.HasOne(x => x.Company)
                .WithMany()
                .HasForeignKey(x => x.CompanyId)
                .OnDelete(DeleteBehavior.Restrict);

            // Code unique trong phạm vi company; template global (CompanyId null) unique riêng
            // bằng filtered index (Postgres coi các NULL là khác nhau).
            builder.HasIndex(x => new { x.CompanyId, x.Code }).IsUnique();
            builder.HasIndex(x => x.Code).IsUnique().HasFilter("\"CompanyId\" IS NULL");

            builder.ConfigureBaseEntity();
        }
    }
}
