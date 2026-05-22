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
    internal class OrderConfiguration : IEntityTypeConfiguration<Order>
    {
        public void Configure(EntityTypeBuilder<Order> builder)
        {
            builder.HasIndex(x => new { x.Code, x.DateCreated });

            builder.HasIndex(x => new { x.CompanyId, x.DateCreated })
                .IsDescending(false, true);

            builder.HasIndex(x => x.Status);

            builder.HasOne(x => x.Partner)
                .WithMany(x => x.Orders)
                .HasForeignKey(x => x.PartnerId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.HasOne(x => x.Company)
               .WithMany()
               .HasForeignKey(x => x.CompanyId)
               .OnDelete(DeleteBehavior.Restrict);

            builder.HasMany(x => x.PaymentOrders)
               .WithOne(x => x.Order)
               .HasForeignKey(x => x.OrderId);

            builder.ConfigureBaseEntity();
        }
    }
}
