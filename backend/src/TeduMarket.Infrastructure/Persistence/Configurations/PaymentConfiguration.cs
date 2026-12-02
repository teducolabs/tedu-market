using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OrderAggregate = TeduMarket.Domain.Order.Order;
using PaymentAggregate = TeduMarket.Domain.Payment.Payment;

namespace TeduMarket.Infrastructure.Persistence.Configurations;

internal sealed class PaymentConfiguration : IEntityTypeConfiguration<PaymentAggregate>
{
    public void Configure(EntityTypeBuilder<PaymentAggregate> builder)
    {
        builder.ToTable("payments");
        builder.HasKey(payment => payment.PaymentId);
        builder.Property(payment => payment.PaymentId).HasColumnName("payment_id").ValueGeneratedNever();
        builder.Property(payment => payment.OrderId).HasColumnName("order_id");
        builder.Property(payment => payment.Amount).HasColumnName("amount").HasColumnType("numeric(18,0)");
        builder.Property(payment => payment.TransferContent).HasColumnName("transfer_content").HasMaxLength(OrderAggregate.OrderCodeLength).IsRequired();
        builder.Property(payment => payment.TransactionReference).HasColumnName("transaction_reference").HasMaxLength(PaymentAggregate.TransactionReferenceMaxLength);
        builder.Property(payment => payment.ReceivedAt).HasColumnName("received_at").HasColumnType("timestamptz");
        builder.HasIndex(payment => payment.OrderId).HasDatabaseName("ix_payments_order_id");
        builder.HasOne<OrderAggregate>().WithMany().HasForeignKey(payment => payment.OrderId).OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("fk_payments_orders_order_id");
    }
}
