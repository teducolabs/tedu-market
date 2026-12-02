using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TeduMarket.Domain.Payment;
using OrderAggregate = TeduMarket.Domain.Order.Order;
using PaymentAggregate = TeduMarket.Domain.Payment.Payment;

namespace TeduMarket.Infrastructure.Persistence.Configurations;

internal sealed class AmountDiscrepancyConfiguration : IEntityTypeConfiguration<AmountDiscrepancy>
{
    public void Configure(EntityTypeBuilder<AmountDiscrepancy> builder)
    {
        builder.ToTable("amount_discrepancies");
        builder.HasKey(discrepancy => discrepancy.AmountDiscrepancyId);
        builder.Property(discrepancy => discrepancy.AmountDiscrepancyId).HasColumnName("amount_discrepancy_id").ValueGeneratedNever();
        builder.Property(discrepancy => discrepancy.OrderId).HasColumnName("order_id");
        builder.Property(discrepancy => discrepancy.PaymentId).HasColumnName("payment_id");
        builder.Property(discrepancy => discrepancy.ExpectedAmount).HasColumnName("expected_amount").HasColumnType("numeric(18,0)");
        builder.Property(discrepancy => discrepancy.ReceivedAmount).HasColumnName("received_amount").HasColumnType("numeric(18,0)");
        builder.Property(discrepancy => discrepancy.Amount).HasColumnName("amount").HasColumnType("numeric(18,0)");
        builder.Property(discrepancy => discrepancy.RecordedAt).HasColumnName("recorded_at").HasColumnType("timestamptz");
        builder.HasIndex(discrepancy => discrepancy.OrderId).HasDatabaseName("ix_amount_discrepancies_order_id");
        builder.HasIndex(discrepancy => discrepancy.PaymentId).IsUnique().HasDatabaseName("ux_amount_discrepancies_payment_id");
        builder.HasOne<OrderAggregate>().WithMany().HasForeignKey(discrepancy => discrepancy.OrderId).OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("fk_amount_discrepancies_orders_order_id");
        builder.HasOne<PaymentAggregate>().WithMany().HasForeignKey(discrepancy => discrepancy.PaymentId).OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("fk_amount_discrepancies_payments_payment_id");
    }
}
