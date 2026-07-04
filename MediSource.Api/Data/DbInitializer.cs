using MediSource.Api.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace MediSource.Api.Data;

public static class DbInitializer
{
    public static async Task SeedAsync(AppDbContext context, UserManager<AppUser> userManager)
    {
        await context.Database.MigrateAsync();

        // ── 1. Users ────────────────────────────────────────────────────────────
        var admin  = await EnsureUser(userManager, "System Admin",    "admin@medisource.com",  "Admin123!",  UserRole.Admin);
        var seller = await EnsureUser(userManager, "Demo Seller",     "seller@medisource.com", "Seller123!", UserRole.Seller);
        var seller2 = await EnsureUser(userManager, "Demo Seller 2",   "seller2@medisource.com", "Seller123!", UserRole.Seller);

        var buyer  = await EnsureUser(userManager, "Demo Buyer",      "buyer@medisource.com",  "Buyer123!",  UserRole.Buyer);
        var buyer2  = await EnsureUser(userManager, "Demo Buyer 2",    "buyer2@medisource.com",  "Buyer123!",  UserRole.Buyer);

        // ── 2. Categories ────────────────────────────────────────────────────────
        var categoryNames = new[] { "Equipment", "Diagnostics", "Supplies", "Instruments", "Personal Care" };
        foreach (var name in categoryNames)
        {
            if (!await context.Categories.AnyAsync(c => c.Name == name))
                context.Categories.Add(new Category { Name = name });
        }
        await context.SaveChangesAsync();

        var equipment   = await context.Categories.FirstAsync(c => c.Name == "Equipment");
        var diagnostics = await context.Categories.FirstAsync(c => c.Name == "Diagnostics");
        var supplies    = await context.Categories.FirstAsync(c => c.Name == "Supplies");
        var instruments = await context.Categories.FirstAsync(c => c.Name == "Instruments");
        var personalCare = await context.Categories.FirstAsync(c => c.Name == "Personal Care");

        // ── 3. Products ──────────────────────────────────────────────────────────
        if (!await context.Products.AnyAsync())
        {
            var products = new Product[]
            {
                new() { Title = "Stethoscope Pro",         Description = "High-quality dual-head acoustic stethoscope for general practice.",    Price =  120.00m, Stock =  50, Condition = ProductCondition.New,  CategoryId = equipment.Id,    SellerId = seller.Id },
                new() { Title = "Digital Thermometer",     Description = "Non-contact infrared thermometer with memory and fever alert.",        Price =   45.00m, Stock = 100, Condition = ProductCondition.New,  CategoryId = diagnostics.Id,  SellerId = seller.Id },
                new() { Title = "Blood Pressure Monitor",  Description = "Automatic upper-arm BP monitor with arrhythmia detection.",            Price =   85.00m, Stock =  30, Condition = ProductCondition.Used, CategoryId = diagnostics.Id,  SellerId = seller.Id },
                new() { Title = "Surgical Masks (Box/50)", Description = "3-ply fluid-resistant disposable surgical masks, 50 per box.",         Price =   15.00m, Stock = 500, Condition = ProductCondition.New,  CategoryId = supplies.Id,     SellerId = seller.Id },
                new() { Title = "First Aid Kit — Standard",Description = "80-piece kit covering cuts, burns, sprains, and emergency response.",   Price =   55.00m, Stock =  40, Condition = ProductCondition.New,  CategoryId = supplies.Id,     SellerId = seller.Id },
                new() { Title = "Otoscope Set",            Description = "Fibre-optic otoscope with 5 specula sizes, halogen bulb included.",    Price =   98.00m, Stock =  20, Condition = ProductCondition.New,  CategoryId = instruments.Id,  SellerId = seller.Id },
                new() { Title = "Pulse Oximeter",          Description = "Clip-on fingertip SpO2 and pulse-rate monitor with OLED display.",     Price =   32.00m, Stock =  75, Condition = ProductCondition.New,  CategoryId = diagnostics.Id,  SellerId = seller.Id },
                new() { Title = "Latex-Free Gloves (M)",   Description = "Powder-free nitrile examination gloves, box of 100, medium size.",     Price =   18.00m, Stock = 300, Condition = ProductCondition.New,  CategoryId = supplies.Id,     SellerId = seller.Id },
                new() { Title = "Reflex Hammer",           Description = "Classic Taylor percussion hammer with chrome handle.",                 Price =   22.00m, Stock =  60, Condition = ProductCondition.New,  CategoryId = instruments.Id,  SellerId = seller.Id },
                new() { Title = "Hand Sanitiser 500 ml",   Description = "70 % ethanol gel sanitiser with moisturiser, pump dispenser.",        Price =    9.00m, Stock = 200, Condition = ProductCondition.New,  CategoryId = personalCare.Id, SellerId = seller.Id },
            };
            await context.Products.AddRangeAsync(products);
            await context.SaveChangesAsync();
        }

        // ── 4. Resources ─────────────────────────────────────────────────────────
        if (!await context.Resources.AnyAsync())
        {
            var stethoscope = await context.Products.FirstOrDefaultAsync(p => p.Title == "Stethoscope Pro");
            var bpMonitor   = await context.Products.FirstOrDefaultAsync(p => p.Title == "Blood Pressure Monitor");
            var oximeter    = await context.Products.FirstOrDefaultAsync(p => p.Title == "Pulse Oximeter");

            var resources = new List<Resource>();

            if (stethoscope != null)
            {
                resources.Add(new Resource { Type = ResourceType.Pdf,  Url = "https://example.com/docs/stethoscope-pro-manual.pdf", ProductId = stethoscope.Id });
                resources.Add(new Resource { Type = ResourceType.Link, Url = "https://example.com/products/stethoscope-pro",        ProductId = stethoscope.Id });
            }
            if (bpMonitor != null)
            {
                resources.Add(new Resource { Type = ResourceType.Pdf,  Url = "https://example.com/docs/bp-monitor-user-guide.pdf",  ProductId = bpMonitor.Id });
            }
            if (oximeter != null)
            {
                resources.Add(new Resource { Type = ResourceType.Link, Url = "https://example.com/products/pulse-oximeter",         ProductId = oximeter.Id });
                resources.Add(new Resource { Type = ResourceType.Pdf,  Url = "https://example.com/docs/oximeter-quick-start.pdf",   ProductId = oximeter.Id });
            }

            if (resources.Count > 0)
            {
                await context.Resources.AddRangeAsync(resources);
                await context.SaveChangesAsync();
            }
        }

        // ── 5. Orders ────────────────────────────────────────────────────────────
        if (!await context.Orders.AnyAsync())
        {
            var mask      = await context.Products.FirstOrDefaultAsync(p => p.Title == "Surgical Masks (Box/50)");
            var gloves    = await context.Products.FirstOrDefaultAsync(p => p.Title == "Latex-Free Gloves (M)");
            var thermom   = await context.Products.FirstOrDefaultAsync(p => p.Title == "Digital Thermometer");
            var sanitiser = await context.Products.FirstOrDefaultAsync(p => p.Title == "Hand Sanitiser 500 ml");

            var orders = new List<Order>();

            if (mask != null && gloves != null)
            {
                // Completed order — two items, both already delivered
                var qty1 = 2; var qty2 = 3;
                orders.Add(new Order
                {
                    BuyerId     = buyer.Id,
                    Status      = OrderStatus.Confirmed,
                    TotalAmount = mask.Price * qty1 + gloves.Price * qty2,
                    CreatedAt   = DateTime.UtcNow.AddDays(-10),
                    Items       =
                    [
                        new OrderItem { ProductId = mask.Id,   Quantity = qty1, UnitPrice = mask.Price   },
                        new OrderItem { ProductId = gloves.Id, Quantity = qty2, UnitPrice = gloves.Price },
                    ]
                });

                // Deduct stock
                mask.Stock   -= qty1;
                gloves.Stock -= qty2;
            }

            if (thermom != null)
            {
                // Pending order — still open, can be cancelled
                var qty = 1;
                orders.Add(new Order
                {
                    BuyerId     = buyer.Id,
                    Status      = OrderStatus.Pending,
                    TotalAmount = thermom.Price * qty,
                    CreatedAt   = DateTime.UtcNow.AddDays(-1),
                    Items       = [ new OrderItem { ProductId = thermom.Id, Quantity = qty, UnitPrice = thermom.Price } ]
                });
                thermom.Stock -= qty;
            }

            if (sanitiser != null)
            {
                // Cancelled order — stock restored (seeded at full so no change needed)
                var qty = 5;
                orders.Add(new Order
                {
                    BuyerId     = buyer.Id,
                    Status      = OrderStatus.Cancelled,
                    TotalAmount = sanitiser.Price * qty,
                    CreatedAt   = DateTime.UtcNow.AddDays(-5),
                    Items       = [ new OrderItem { ProductId = sanitiser.Id, Quantity = qty, UnitPrice = sanitiser.Price } ]
                });
                // Stock not decremented — order was cancelled
            }

            if (orders.Count > 0)
            {
                await context.Orders.AddRangeAsync(orders);
                await context.SaveChangesAsync();
            }
        }
    }

    // ── Helpers ──────────────────────────────────────────────────────────────────

    private static async Task<AppUser> EnsureUser(
        UserManager<AppUser> userManager,
        string fullName, string email, string password, UserRole role)
    {
        var user = await userManager.FindByEmailAsync(email);
        if (user != null) return user;

        user = new AppUser
        {
            FullName  = fullName,
            Email     = email,
            UserName  = email,
            Role      = role,
            CreatedAt = DateTime.UtcNow
        };

        var result = await userManager.CreateAsync(user, password);
        if (!result.Succeeded)
            throw new InvalidOperationException(
                $"Failed to seed user {email}: {string.Join(", ", result.Errors.Select(e => e.Description))}");

        // Seeded demo accounts are pre-confirmed so they can log in without email verification
        var token = await userManager.GenerateEmailConfirmationTokenAsync(user);
        await userManager.ConfirmEmailAsync(user, token);

        return user;
    }
}
