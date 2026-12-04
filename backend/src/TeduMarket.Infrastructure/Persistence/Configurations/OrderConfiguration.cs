using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TeduMarket.Domain.Order;
using TeduMarket.Infrastructure.Identity;
using CourseAggregate = TeduMarket.Domain.Course.Course;
using OrderAggregate = TeduMarket.Domain.Order.Order;

namespace TeduMarket.Infrastructure.Persistence.Configurations;

internal sealed class OrderConfiguration : IEntityTypeConfiguration<OrderAggregate>
{
    public void Configure(EntityTypeBuilder<OrderAggregate> builder)
    {
        builder.ToTable("orders");
        builder.HasKey(order => order.OrderId);
        builder.Property(order => order.OrderId).HasColumnName("order_id").ValueGeneratedNever();
        builder.Property(order => order.OrderCode).HasColumnName("order_code").HasMaxLength(OrderAggregate.OrderCodeLength).IsRequired();
        builder.Property(order => order.StudentId).HasColumnName("student_id");
        builder.Property(order => order.Status).HasColumnName("status").HasConversion<string>().HasMaxLength(32).IsRequired();
        builder.Property(order => order.CouponCode).HasColumnName("coupon_code").HasMaxLength(TeduMarket.Domain.Coupon.Coupon.CodeMaxLength);
        builder.Property(order => order.ListTotal).HasColumnName("list_total").HasColumnType("numeric(18,0)");
        builder.Property(order => order.DiscountAmount).HasColumnName("discount_amount").HasColumnType("numeric(18,0)");
        builder.Property(order => order.FinalPrice).HasColumnName("final_price").HasColumnType("numeric(18,0)");
        builder.Property(order => order.IdempotencyKey).HasColumnName("idempotency_key").HasMaxLength(OrderAggregate.IdempotencyKeyMaxLength).IsRequired();
        builder.Property(order => order.CreatedAt).HasColumnName("created_at").HasColumnType("timestamptz");
        builder.Property(order => order.ExpiresAt).HasColumnName("expires_at").HasColumnType("timestamptz");
        builder.HasIndex(order => order.OrderCode).IsUnique().HasDatabaseName("ux_orders_order_code");
        builder.HasIndex(order => new { order.Status, order.ExpiresAt }).HasDatabaseName("ix_orders_status_expires_at");
        builder.HasIndex(order => new { order.StudentId, order.IdempotencyKey }).IsUnique().HasDatabaseName("ux_orders_student_id_idempotency_key");
        builder.HasOne<User>().WithMany().HasForeignKey(order => order.StudentId).OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("fk_orders_users_student_id");
        builder.HasMany(order => order.Items).WithOne().HasForeignKey(item => item.OrderId)
            .OnDelete(DeleteBehavior.Cascade).HasConstraintName("fk_order_items_orders_order_id");
        builder.Navigation(order => order.Items).UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}

internal sealed class OrderItemConfiguration : IEntityTypeConfiguration<OrderItem>
{
    public void Configure(EntityTypeBuilder<OrderItem> builder)
    {
        builder.ToTable("order_items");
        builder.HasKey(item => new { item.OrderId, item.CourseId });
        builder.Property(item => item.OrderId).HasColumnName("order_id");
        builder.Property(item => item.CourseId).HasColumnName("course_id");
        builder.Property(item => item.Price).HasColumnName("price").HasColumnType("numeric(18,0)");
        builder.Property(item => item.FinalPrice).HasColumnName("final_price").HasColumnType("numeric(18,0)");
        builder.Property(item => item.ShareRate).HasColumnName("share_rate");
        builder.ToTable(table => table.HasCheckConstraint("ck_order_items_share_rate", "share_rate IS NULL OR (share_rate >= 0 AND share_rate <= 100)"));
        builder.HasIndex(item => item.CourseId).HasDatabaseName("ix_order_items_course_id");
        builder.HasOne<CourseAggregate>().WithMany().HasForeignKey(item => item.CourseId).OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("fk_order_items_courses_course_id");
    }
}
