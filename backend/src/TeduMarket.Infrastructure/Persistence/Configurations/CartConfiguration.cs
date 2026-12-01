using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TeduMarket.Domain.Cart;
using TeduMarket.Infrastructure.Identity;
using CartAggregate = TeduMarket.Domain.Cart.Cart;
using CourseAggregate = TeduMarket.Domain.Course.Course;

namespace TeduMarket.Infrastructure.Persistence.Configurations;

internal sealed class CartConfiguration : IEntityTypeConfiguration<CartAggregate>
{
    public void Configure(EntityTypeBuilder<CartAggregate> builder)
    {
        builder.ToTable("carts");
        builder.HasKey(cart => cart.CartId);
        builder.Property(cart => cart.CartId).HasColumnName("cart_id").ValueGeneratedNever();
        builder.Property(cart => cart.StudentId).HasColumnName("student_id");
        builder.Property(cart => cart.CouponCode).HasColumnName("coupon_code").HasMaxLength(TeduMarket.Domain.Coupon.Coupon.CodeMaxLength);
        builder.Property(cart => cart.CreatedAt).HasColumnName("created_at").HasColumnType("timestamptz");
        builder.Property(cart => cart.UpdatedAt).HasColumnName("updated_at").HasColumnType("timestamptz");
        builder.HasIndex(cart => cart.StudentId).IsUnique().HasDatabaseName("ux_carts_student_id");
        builder.HasOne<User>().WithMany().HasForeignKey(cart => cart.StudentId).OnDelete(DeleteBehavior.Cascade)
            .HasConstraintName("fk_carts_users_student_id");
        builder.HasMany(cart => cart.Items).WithOne().HasForeignKey(item => item.CartId)
            .OnDelete(DeleteBehavior.Cascade).HasConstraintName("fk_cart_items_carts_cart_id");
        builder.Navigation(cart => cart.Items).UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}

internal sealed class CartItemConfiguration : IEntityTypeConfiguration<CartItem>
{
    public void Configure(EntityTypeBuilder<CartItem> builder)
    {
        builder.ToTable("cart_items");
        builder.HasKey(item => new { item.CartId, item.CourseId });
        builder.Property(item => item.CartId).HasColumnName("cart_id");
        builder.Property(item => item.CourseId).HasColumnName("course_id");
        builder.Property(item => item.AddedAt).HasColumnName("added_at").HasColumnType("timestamptz");
        builder.HasIndex(item => item.CourseId).HasDatabaseName("ix_cart_items_course_id");
        builder.HasOne<CourseAggregate>().WithMany().HasForeignKey(item => item.CourseId).OnDelete(DeleteBehavior.Cascade)
            .HasConstraintName("fk_cart_items_courses_course_id");
    }
}
