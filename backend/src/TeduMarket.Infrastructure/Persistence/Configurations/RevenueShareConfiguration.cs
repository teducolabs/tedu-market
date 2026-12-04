using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TeduMarket.Domain.Instructor;
using TeduMarket.Domain.Revenue;
using TeduMarket.Infrastructure.Identity;
using CourseAggregate = TeduMarket.Domain.Course.Course;
using OrderAggregate = TeduMarket.Domain.Order.Order;

namespace TeduMarket.Infrastructure.Persistence.Configurations;

internal sealed class RevenueShareConfiguration : IEntityTypeConfiguration<RevenueShare>
{
    public void Configure(EntityTypeBuilder<RevenueShare> builder)
    {
        builder.ToTable("revenue_shares");
        builder.HasKey(share => share.RevenueShareId);
        builder.Property(share => share.RevenueShareId).HasColumnName("revenue_share_id").ValueGeneratedNever();
        builder.Property(share => share.OrderId).HasColumnName("order_id");
        builder.Property(share => share.CourseId).HasColumnName("course_id");
        builder.Property(share => share.InstructorProfileId).HasColumnName("instructor_profile_id");
        builder.Property(share => share.Amount).HasColumnName("amount").HasColumnType("numeric(18,0)");
        builder.Property(share => share.ShareRate).HasColumnName("share_rate");
        builder.Property(share => share.Status).HasColumnName("status").HasConversion<string>().HasMaxLength(32).IsRequired();
        builder.Property(share => share.CreatedAt).HasColumnName("created_at").HasColumnType("timestamptz");
        builder.Property(share => share.ApprovedAt).HasColumnName("approved_at").HasColumnType("timestamptz");
        builder.Property(share => share.ApprovedByUserId).HasColumnName("approved_by_user_id");
        builder.ToTable(table => table.HasCheckConstraint("ck_revenue_shares_share_rate", "share_rate >= 0 AND share_rate <= 100"));
        builder.HasIndex(share => new { share.OrderId, share.CourseId }).IsUnique().HasDatabaseName("ux_revenue_shares_order_id_course_id");
        builder.HasIndex(share => new { share.InstructorProfileId, share.Status }).HasDatabaseName("ix_revenue_shares_instructor_profile_id_status");
        builder.HasOne<OrderAggregate>().WithMany().HasForeignKey(share => share.OrderId).OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("fk_revenue_shares_orders_order_id");
        builder.HasOne<CourseAggregate>().WithMany().HasForeignKey(share => share.CourseId).OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("fk_revenue_shares_courses_course_id");
        builder.HasOne<User>().WithMany().HasForeignKey(share => share.ApprovedByUserId).OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("fk_revenue_shares_users_approved_by_user_id");
        builder.HasOne<InstructorProfile>().WithMany().HasForeignKey(share => share.InstructorProfileId).OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("fk_revenue_shares_instructor_profiles_instructor_profile_id");
    }
}
