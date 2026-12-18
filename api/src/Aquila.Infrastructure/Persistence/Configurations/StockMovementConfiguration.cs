using Aquila.Domain.Entities;
using Aquila.Domain.Enums;
using Aquila.Infrastructure.Persistence.Converters;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Aquila.Infrastructure.Persistence.Configurations;

public class StockMovementConfiguration : IEntityTypeConfiguration<StockMovement>
{
    public void Configure(EntityTypeBuilder<StockMovement> builder)
    {
        builder.ToTable("stock_movements", t =>
        {
            t.HasCheckConstraint("ck_stock_movements_type", $"type IN ({UpperSnakeCaseEnumConverter<StockMovementType>.AllowedValuesSql()})");
            t.HasCheckConstraint("ck_stock_movements_quantity_positive", "quantity > 0");
            t.HasCheckConstraint("ck_stock_movements_order_required", "type = 'ADJUSTMENT' OR order_id IS NOT NULL");
        });

        builder.HasKey(m => m.Id);
        builder.Property(m => m.Id).UseIdentityAlwaysColumn();
        builder.Property(m => m.Type)
            .HasConversion(new UpperSnakeCaseEnumConverter<StockMovementType>())
            .HasMaxLength(20)
            .IsRequired();
        builder.Property(m => m.CreatedAt).HasDefaultValueSql("now()");

        builder.HasOne(m => m.Product)
            .WithMany()
            .HasForeignKey(m => m.ProductId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(m => m.Order)
            .WithMany()
            .HasForeignKey(m => m.OrderId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(m => new { m.OrderId, m.ProductId, m.Type }).IsUnique();
        builder.HasIndex(m => m.ProductId);
    }
}
