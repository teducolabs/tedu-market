using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TeduMarket.Domain.Instructor;
using TeduMarket.Domain.Revenue;
using TeduMarket.Infrastructure.Identity;

namespace TeduMarket.Infrastructure.Persistence.Configurations;

internal sealed class PayoutConfiguration : IEntityTypeConfiguration<Payout>
{
    public void Configure(EntityTypeBuilder<Payout> builder)
    {
        builder.ToTable("payouts");
        builder.HasKey(payout => payout.PayoutId);
        builder.Property(payout => payout.PayoutId).HasColumnName("payout_id").ValueGeneratedNever();
        builder.Property(payout => payout.InstructorProfileId).HasColumnName("instructor_profile_id");
        builder.Property(payout => payout.Amount).HasColumnName("amount").HasColumnType("numeric(18,0)");
        builder.Property(payout => payout.CreatedByUserId).HasColumnName("created_by_user_id");
        builder.Property(payout => payout.CreatedAt).HasColumnName("created_at").HasColumnType("timestamptz");
        builder.ToTable(table => table.HasCheckConstraint("ck_payouts_amount", "amount > 0"));
        builder.HasIndex(payout => new { payout.InstructorProfileId, payout.CreatedAt }).HasDatabaseName("ix_payouts_instructor_profile_id_created_at");
        builder.HasOne<InstructorProfile>().WithMany().HasForeignKey(payout => payout.InstructorProfileId).OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("fk_payouts_instructor_profiles_instructor_profile_id");
        builder.HasOne<User>().WithMany().HasForeignKey(payout => payout.CreatedByUserId).OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("fk_payouts_users_created_by_user_id");
    }
}
