using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TeduMarket.Domain.Order;
using TeduMarket.Infrastructure.Identity;
using OrderAggregate = TeduMarket.Domain.Order.Order;

namespace TeduMarket.Infrastructure.Persistence.Configurations;

internal sealed class OrderResolutionConfiguration : IEntityTypeConfiguration<OrderResolution>
{
    public void Configure(EntityTypeBuilder<OrderResolution> builder)
    {
        builder.ToTable("order_resolutions");
        builder.HasKey(resolution => resolution.OrderResolutionId);
        builder.Property(resolution => resolution.OrderResolutionId).HasColumnName("order_resolution_id").ValueGeneratedNever();
        builder.Property(resolution => resolution.OrderId).HasColumnName("order_id");
        builder.Property(resolution => resolution.ResolvedByUserId).HasColumnName("resolved_by_user_id");
        builder.Property(resolution => resolution.PreviousStatus).HasColumnName("previous_status").HasConversion<string>().HasMaxLength(32).IsRequired();
        builder.Property(resolution => resolution.Status).HasColumnName("status").HasConversion<string>().HasMaxLength(32).IsRequired();
        builder.Property(resolution => resolution.ResolvedAt).HasColumnName("resolved_at").HasColumnType("timestamptz");
        builder.HasIndex(resolution => new { resolution.OrderId, resolution.ResolvedAt }).HasDatabaseName("ix_order_resolutions_order_id_resolved_at");
        builder.HasOne<OrderAggregate>().WithMany().HasForeignKey(resolution => resolution.OrderId).OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("fk_order_resolutions_orders_order_id");
        builder.HasOne<User>().WithMany().HasForeignKey(resolution => resolution.ResolvedByUserId).OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("fk_order_resolutions_users_resolved_by_user_id");
    }
}
