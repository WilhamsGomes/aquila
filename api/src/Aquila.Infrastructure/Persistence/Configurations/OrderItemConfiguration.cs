using Aquila.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Aquila.Infrastructure.Persistence.Configurations;

public class OrderItemConfiguration : IEntityTypeConfiguration<OrderItem>
{
    public void Configure(EntityTypeBuilder<OrderItem> builder)
    {
        builder.ToTable("order_items", t =>
        {
            t.HasCheckConstraint("ck_order_items_quantity_positive", "quantity > 0");
            t.HasCheckConstraint("ck_order_items_unit_price_positive", "unit_price > 0");
            t.HasCheckConstraint("ck_order_items_discount_amount_range", "discount_amount >= 0 AND discount_amount <= line_total");
        });

        builder.HasKey(i => i.Id);
        builder.Property(i => i.Id).UseIdentityAlwaysColumn();
        builder.Property(i => i.UnitPrice).HasPrecision(12, 2);
        builder.Property(i => i.LineTotal)
            .HasPrecision(12, 2)
            .HasComputedColumnSql("quantity * unit_price", stored: true);
        builder.Property(i => i.DiscountAmount).HasPrecision(12, 2);

        builder.HasOne(i => i.Product)
            .WithMany()
            .HasForeignKey(i => i.ProductId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(i => new { i.OrderId, i.ProductId }).IsUnique();
        builder.HasIndex(i => i.ProductId);
    }
}
