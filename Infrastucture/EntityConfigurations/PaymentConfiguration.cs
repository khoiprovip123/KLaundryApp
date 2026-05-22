using Domain.Entity;
using Infrastucture.Extensions;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Infrastucture.EntityConfigurations
{
    public class PaymentConfiguration : IEntityTypeConfiguration<Payment>
    {
        public void Configure(EntityTypeBuilder<Payment> builder)
        {
            builder.HasOne(x => x.Company)
           .WithMany()
           .HasForeignKey(x => x.CompanyId);

            builder.HasIndex(x => new { x.CompanyId, x.DateCreated })
                .IsDescending(false, true);

            builder.HasMany(x => x.PaymentOrders)
               .WithOne(x => x.Payment)
               .HasForeignKey(x => x.PaymentId);
        
            builder.ConfigureBaseEntity();
        }
    }
}
