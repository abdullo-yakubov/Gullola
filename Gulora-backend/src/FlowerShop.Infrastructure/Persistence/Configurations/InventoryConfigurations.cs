using FlowerShop.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FlowerShop.Infrastructure.Persistence.Configurations;

public class InventoryBatchConfiguration : IEntityTypeConfiguration<InventoryBatch>
{
    public void Configure(EntityTypeBuilder<InventoryBatch> b)
    {
        b.ToTable("InventoryBatches", t =>
        {
            t.HasCheckConstraint("CK_InventoryBatches_QuantityAvailable_NonNegative", "\"QuantityAvailable\" >= 0");
            t.HasCheckConstraint("CK_InventoryBatches_QuantityReserved_NonNegative", "\"QuantityReserved\" >= 0");
            t.HasCheckConstraint("CK_InventoryBatches_UnitCost_NonNegative", "\"UnitCostTjs\" >= 0");
        });
        b.HasKey(x => x.Id);
        b.Property(x => x.Sku).HasMaxLength(64).IsRequired();
        b.Property(x => x.BatchCode).HasMaxLength(64).IsRequired();
        b.Property(x => x.BranchCode).HasMaxLength(64).IsRequired();
        b.Property(x => x.NameRu).HasMaxLength(200);
        b.Property(x => x.NameEn).HasMaxLength(200);
        b.Property(x => x.NameTg).HasMaxLength(200);
        b.Property(x => x.UnitCostTjs).HasPrecision(18, 2);
        // PostgreSQL xmin as optimistic concurrency token: concurrent reservations cannot both succeed.
        b.Property(x => x.RowVersion).HasColumnName("xmin").HasColumnType("xid").ValueGeneratedOnAddOrUpdate().IsConcurrencyToken();
        b.HasIndex(x => new { x.BranchCode, x.Sku, x.BatchCode }).IsUnique();
        b.HasIndex(x => new { x.BranchCode, x.Sku, x.ExpiresAtUtc });
    }
}

public class InventoryMovementConfiguration : IEntityTypeConfiguration<InventoryMovement>
{
    public void Configure(EntityTypeBuilder<InventoryMovement> b)
    {
        b.ToTable("InventoryMovements", t => t.HasCheckConstraint("CK_InventoryMovements_Quantity_Positive", "\"Quantity\" > 0"));
        b.HasKey(x => x.Id);
        b.Property(x => x.Sku).HasMaxLength(64).IsRequired();
        b.Property(x => x.BranchCode).HasMaxLength(64).IsRequired();
        b.Property(x => x.Type).HasConversion<string>().HasMaxLength(32);
        b.Property(x => x.Reference).HasMaxLength(128);
        b.Property(x => x.Reason).HasMaxLength(500);
        b.HasOne<InventoryBatch>().WithMany().HasForeignKey(x => x.BatchId).OnDelete(DeleteBehavior.Restrict);
        b.HasIndex(x => new { x.BatchId, x.OccurredAtUtc });
        b.HasIndex(x => x.Reference);
    }
}

public class OutboxMessageConfiguration : IEntityTypeConfiguration<OutboxMessage>
{
    public void Configure(EntityTypeBuilder<OutboxMessage> b)
    {
        b.ToTable("OutboxMessages");
        b.HasKey(x => x.Id);
        b.Property(x => x.EventType).HasMaxLength(200).IsRequired();
        b.Property(x => x.PayloadJson).HasColumnType("jsonb");
        b.Property(x => x.CorrelationId).HasMaxLength(100);
        b.Property(x => x.LastError).HasMaxLength(2000);
        b.HasIndex(x => x.NextAttemptAtUtc).HasFilter("\"ProcessedAtUtc\" IS NULL AND NOT \"IsDeadLetter\"");
    }
}

public class PaymentTransactionConfiguration : IEntityTypeConfiguration<PaymentTransaction>
{
    public void Configure(EntityTypeBuilder<PaymentTransaction> b)
    {
        b.ToTable("PaymentTransactions", t =>
        {
            t.HasCheckConstraint("CK_PaymentTransactions_Amount_NonNegative", "\"AmountTjs\" >= 0");
            t.HasCheckConstraint("CK_PaymentTransactions_Refund_Bounds", "\"RefundedAmountTjs\" >= 0 AND \"RefundedAmountTjs\" <= \"AmountTjs\"");
        });
        b.HasKey(x => x.Id);
        b.Property(x => x.IdempotencyKey).HasMaxLength(128).IsRequired();
        b.Property(x => x.Provider).HasMaxLength(32).IsRequired();
        b.Property(x => x.ProviderMode).HasMaxLength(16).IsRequired();
        b.Property(x => x.ExternalTransactionId).HasMaxLength(128);
        b.Property(x => x.Currency).HasMaxLength(3).IsRequired();
        b.Property(x => x.Status).HasMaxLength(32).IsRequired();
        b.Property(x => x.AmountTjs).HasPrecision(18, 2);
        b.Property(x => x.RefundedAmountTjs).HasPrecision(18, 2);
        b.HasOne<Order>().WithMany().HasForeignKey(x => x.OrderId).OnDelete(DeleteBehavior.Restrict);
        b.HasIndex(x => x.IdempotencyKey).IsUnique();
        b.HasIndex(x => new { x.Provider, x.ExternalTransactionId }).IsUnique().HasFilter("\"ExternalTransactionId\" IS NOT NULL");
        b.HasIndex(x => x.OrderId);
    }
}

public class CustomBouquetDesignConfiguration : IEntityTypeConfiguration<CustomBouquetDesign>
{
    public void Configure(EntityTypeBuilder<CustomBouquetDesign> b)
    {
        b.ToTable("CustomBouquetDesigns");
        b.HasKey(x => x.Id);
        b.Property(x => x.Title).HasMaxLength(200).IsRequired();
        b.Property(x => x.CompositionJson).HasColumnType("jsonb");
        b.Property(x => x.PackagingCode).HasMaxLength(64);
        b.Property(x => x.RibbonColor).HasMaxLength(64);
        b.Property(x => x.GreetingMessage).HasMaxLength(1000);
        b.Property(x => x.EstimatedPriceTjs).HasPrecision(18, 2);
        b.HasOne<User>().WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Cascade);
        b.HasIndex(x => x.UserId);
    }
}

public class InventoryReservationConfiguration : IEntityTypeConfiguration<InventoryReservation>
{
    public void Configure(EntityTypeBuilder<InventoryReservation> b)
    {
        b.ToTable("InventoryReservations", t => t.HasCheckConstraint("CK_InventoryReservations_Quantity_Positive", "\"Quantity\" > 0"));
        b.HasKey(x => x.Id);
        b.Property(x => x.Reference).HasMaxLength(128).IsRequired();
        b.Property(x => x.Status).HasConversion<string>().HasMaxLength(16);
        b.HasOne<InventoryBatch>().WithMany().HasForeignKey(x => x.BatchId).OnDelete(DeleteBehavior.Restrict);
        b.HasIndex(x => x.Reference);
        b.HasIndex(x => x.ExpiresAtUtc).HasFilter("\"Status\" = 'Active'");
    }
}
