using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TeduMarket.Domain.Coupon;
using CouponAggregate = TeduMarket.Domain.Coupon.Coupon;
using CourseAggregate = TeduMarket.Domain.Course.Course;

namespace TeduMarket.Infrastructure.Persistence.Configurations;

internal sealed class CouponConfiguration : IEntityTypeConfiguration<CouponAggregate>
{
    public void Configure(EntityTypeBuilder<CouponAggregate> builder)
    {
        builder.ToTable("coupons");
        builder.HasKey(coupon => coupon.CouponId);
        builder.Property(coupon => coupon.CouponId).HasColumnName("coupon_id").ValueGeneratedNever();
        builder.Property(coupon => coupon.Code).HasColumnName("code").HasMaxLength(CouponAggregate.CodeMaxLength).IsRequired();
        builder.Property(coupon => coupon.DiscountPercent).HasColumnName("discount_percent");
        builder.Property(coupon => coupon.ExpiresAt).HasColumnName("expires_at").HasColumnType("timestamptz");
        builder.Property(coupon => coupon.AppliesToAllCourses).HasColumnName("applies_to_all_courses");
        builder.Property(coupon => coupon.CreatedAt).HasColumnName("created_at").HasColumnType("timestamptz");
        builder.Property(coupon => coupon.UpdatedAt).HasColumnName("updated_at").HasColumnType("timestamptz");
        builder.HasIndex(coupon => coupon.Code).IsUnique().HasDatabaseName("ux_coupons_code");
        builder.ToTable(table => table.HasCheckConstraint(
            "ck_coupons_discount_percent", $"discount_percent BETWEEN {CouponAggregate.DiscountPercentMin} AND {CouponAggregate.DiscountPercentMax}"));
        builder.HasMany(coupon => coupon.Courses).WithOne().HasForeignKey(course => course.CouponId)
            .OnDelete(DeleteBehavior.Cascade).HasConstraintName("fk_coupon_courses_coupons_coupon_id");
        builder.Navigation(coupon => coupon.Courses).UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}

internal sealed class CouponCourseConfiguration : IEntityTypeConfiguration<CouponCourse>
{
    public void Configure(EntityTypeBuilder<CouponCourse> builder)
    {
        builder.ToTable("coupon_courses");
        builder.HasKey(course => new { course.CouponId, course.CourseId });
        builder.Property(course => course.CouponId).HasColumnName("coupon_id");
        builder.Property(course => course.CourseId).HasColumnName("course_id");
        builder.HasIndex(course => course.CourseId).HasDatabaseName("ix_coupon_courses_course_id");
        builder.HasOne<CourseAggregate>().WithMany().HasForeignKey(course => course.CourseId).OnDelete(DeleteBehavior.Cascade)
            .HasConstraintName("fk_coupon_courses_courses_course_id");
    }
}
