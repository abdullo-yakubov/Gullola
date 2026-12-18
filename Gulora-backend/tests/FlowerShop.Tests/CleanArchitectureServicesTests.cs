using FlowerShop.Application.Interfaces;
using FlowerShop.Domain.Entities;
using FlowerShop.Infrastructure.Persistence;
using FlowerShop.Infrastructure.Services;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace FlowerShop.Tests;

public class CleanArchitectureServicesTests
{
    private static AppDbContext CreateInMemoryDb()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        return new InMemoryAppDbContext(options);
    }

    [Fact]
    public async Task InventoryService_reserves_fefo_order_and_skips_expired_batches()
    {
        using var db = CreateInMemoryDb();
        var now = DateTime.UtcNow;

        db.InventoryBatches.AddRange(
            new InventoryBatch { Sku = "ROSE-RED", QuantityAvailable = 10, ExpiresAtUtc = now.AddDays(-1) }, // expired
            new InventoryBatch { Sku = "ROSE-RED", QuantityAvailable = 3, ExpiresAtUtc = now.AddDays(1) },   // earliest valid
            new InventoryBatch { Sku = "ROSE-RED", QuantityAvailable = 5, ExpiresAtUtc = now.AddDays(3) }    // later valid
        );
        await db.SaveChangesAsync();

        var service = new InventoryService(db);
        var result = await service.ReserveFefoAsync("ROSE-RED", 6);

        Assert.True(result.Success);
        Assert.Equal(2, result.Allocations.Count);
        Assert.Equal(3, result.Allocations[0].Quantity);
        Assert.Equal(3, result.Allocations[1].Quantity);
        Assert.Equal(2, await service.GetAvailableStockAsync("ROSE-RED"));
    }

    [Fact]
    public async Task InventoryService_prevents_overselling()
    {
        using var db = CreateInMemoryDb();
        db.InventoryBatches.Add(new InventoryBatch
        {
            Sku = "PEONY-PINK",
            QuantityAvailable = 2,
            ExpiresAtUtc = DateTime.UtcNow.AddDays(2)
        });
        await db.SaveChangesAsync();

        var service = new InventoryService(db);
        var result = await service.ReserveFefoAsync("PEONY-PINK", 5);

        Assert.False(result.Success);
        Assert.Empty(result.Allocations);
    }

    [Fact]
    public async Task SandboxPaymentGateway_and_DeterministicAi_work_without_external_keys()
    {
        var gateway = new SandboxPaymentGateway();
        var pay = await gateway.CreatePaymentAsync(new PaymentIntentRequest(Guid.NewGuid(), 250m, "Alif", "idem-1234567890"));
        Assert.True(pay.Success);
        Assert.Equal("Sandbox", pay.ProviderMode);
        Assert.Equal("Captured", pay.Status);

        var ai = new DeterministicAiAssistantService();
        var msg = await ai.GenerateGreetingMessageAsync("День рождения", "Амина", "ru");
        Assert.Contains("Амина", msg);
        Assert.Contains("GULORA", msg);
    }
}
