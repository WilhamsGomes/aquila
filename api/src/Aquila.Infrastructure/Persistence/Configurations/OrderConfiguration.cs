using Aquila.Domain.Entities;
using Aquila.Domain.Enums;
using Aquila.Infrastructure.Persistence.Converters;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Aquila.Infrastructure.Persistence.Configurations;

public class OrderConfiguration : IEntityTypeConfiguration<Order>
{
    public void Configure(EntityTypeBuilder<Order> builder)
    {
        builder.ToTable("orders", t =>
        {
            t.HasCheckConstraint("ck_orders_status", $"status IN ({UpperSnakeCaseEnumConverter<OrderStatus>.AllowedValuesSql()})");
            t.HasCheckConstraint("ck_orders_subtotal_non_negative", "subtotal >= 0");
            t.HasCheckConstraint("ck_orders_discount_range", "discount >= 0 AND discount <= subtotal");
            t.HasCheckConstraint("ck_orders_total_consistent", "total = subtotal - discount");
            t.HasCheckConstraint("ck_orders_confirmed_at", "status <> 'CONFIRMED' OR confirmed_at IS NOT NULL");
            t.HasCheckConstraint("ck_orders_cancelled_at", "status <> 'CANCELLED' OR cancelled_at IS NOT NULL");
        });

        builder.HasKey(o => o.Id);
        builder.Property(o => o.Id).UseIdentityAlwaysColumn();
        builder.Property(o => o.OrderDate).HasDefaultValueSql("now()");
        builder.Property(o => o.Status)
            .HasConversion(new UpperSnakeCaseEnumConverter<OrderStatus>())
            .HasMaxLength(20)
            .IsRequired();
        builder.Property(o => o.Subtotal).HasPrecision(12, 2);
        builder.Property(o => o.Discount).HasPrecision(12, 2);
        builder.Property(o => o.Total).HasPrecision(12, 2);

        builder.HasOne(o => o.Customer)
            .WithMany()
            .HasForeignKey(o => o.CustomerId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(o => o.User)
            .WithMany()
            .HasForeignKey(o => o.UserId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasMany(o => o.Items)
            .WithOne()
            .HasForeignKey(i => i.OrderId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Navigation(o => o.Items).UsePropertyAccessMode(PropertyAccessMode.Field);

        builder.HasIndex(o => new { o.Status, o.OrderDate });
        builder.HasIndex(o => o.CustomerId);
        builder.HasIndex(o => o.UserId);
    }
}
