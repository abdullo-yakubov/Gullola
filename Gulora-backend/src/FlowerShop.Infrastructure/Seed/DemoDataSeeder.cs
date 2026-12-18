using FlowerShop.Domain.Entities;
using FlowerShop.Domain.Enums;
using FlowerShop.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace FlowerShop.Infrastructure.Seed;

/// <summary>
/// Development-only demo data: one account per role (OTP login with the Mock SMS provider)
/// and FEFO inventory batches for every product (SKU = product slug). Idempotent.
/// </summary>
public static class DemoDataSeeder
{
    public static readonly (string Phone, string Name, UserRole Role)[] DemoUsers =
    [
        ("+992900000000", "Demo Customer", UserRole.Customer),
        ("+992900000001", "Demo Florist", UserRole.Florist),
        ("+992900000002", "Demo Courier", UserRole.Courier),
        ("+992900000003", "Demo Storekeeper", UserRole.Storekeeper),
        ("+992900000004", "Demo Sales Manager", UserRole.SalesManager),
        ("+992900000005", "Demo Support Agent", UserRole.SupportAgent),
        ("+992900000006", "Demo Accountant", UserRole.Accountant),
        ("+992900000007", "Demo Marketer", UserRole.Marketer),
        ("+992900000008", "Demo Partner", UserRole.Partner),
        ("+992900000009", "Demo Branch Manager", UserRole.BranchManager),
        ("+992900000010", "Demo Administrator", UserRole.Administrator),
        ("+992900000011", "Demo Super Admin", UserRole.SuperAdmin),
    ];

    public static async Task SeedAsync(AppDbContext db, CancellationToken ct = default)
    {
        var now = DateTimeOffset.UtcNow;
        var phones = DemoUsers.Select(u => u.Phone).ToList();
        var existing = await db.Users.Where(u => phones.Contains(u.Phone)).Select(u => u.Phone).ToListAsync(ct);
        foreach (var (phone, name, role) in DemoUsers.Where(u => !existing.Contains(u.Phone)))
        {
            var id = Guid.NewGuid();
            db.Users.Add(new User { Id = id, Phone = phone, Name = name, Role = role, CreatedAt = now, UpdatedAt = now });
            db.LoyaltyAccounts.Add(new LoyaltyAccount { Id = Guid.NewGuid(), UserId = id, UpdatedAt = now });
        }

        var slugs = await db.Products.Select(p => p.Slug).ToListAsync(ct);
        var haveStock = await db.InventoryBatches.Select(b => b.Sku).Distinct().ToListAsync(ct);
        foreach (var slug in slugs.Except(haveStock))
        {
            db.InventoryBatches.Add(new InventoryBatch { Sku = slug, BatchCode = "DEMO-OLD", QuantityAvailable = 10, ExpiresAtUtc = DateTime.UtcNow.AddDays(2) });
            db.InventoryBatches.Add(new InventoryBatch { Sku = slug, BatchCode = "DEMO-NEW", QuantityAvailable = 30, ExpiresAtUtc = DateTime.UtcNow.AddDays(7) });
        }

        // Repair rows seeded earlier with unrelated external stock photos.
        var stale = await db.ProductImages.Include(i => i.Product)
            .Where(i => i.Url.StartsWith("https://images.unsplash.com")).ToListAsync(ct);
        foreach (var img in stale)
            if (DatabaseSeeder.LocalImages.TryGetValue(img.Product.Slug, out var local))
                img.Url = local[Math.Clamp(img.SortOrder - 1, 0, local.Length - 1)];
        await db.SaveChangesAsync(ct);
    }
}
