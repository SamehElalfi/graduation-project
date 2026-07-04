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
                new() {
                    Title = "جهاز قياس ضغط الدم ( زئبقى ) ماركة البك تو ALPK2 اليابانية مستورد",
                    Description = "المواصفات الرئيسية :\nالعلامة التجارية : البك تو ALPK2 \nبلد الصنع : صنع فى اليابان\nاللون : معدن\nمحتويات العلبة :\nالجهاز , البامب , كف .",
                    Price = 2599.00m,
                    Stock = 50,
                    Condition = ProductCondition.New,
                    CategoryId = diagnostics.Id,
                    SellerId = seller.Id,
                    ImageUrl = "product_images/جهاز قياس ضغط الدم  زئبقى  ماركة البك تو ALPK2 الي.jpg"
                },
                new() {
                    Title = "سماعه طبيب ماركة جرانزيا كلاسيك Granzia Classico الإيطالية مستوردة ضمان سنتين",
                    Description = "المواصفات الرئيسية :\nالعلامة التجارية : جرانزيا Granzia\nالموديل : جرانزيا كلاسيك Granzia Classico\nالضمان : سنتين\nاللون : الوان\nمحتويات العلبة :\nالسماعه ، دليل التعليمات ، الضمان.",
                    Price = 349.00m,
                    Stock = 80,
                    Condition = ProductCondition.New,
                    CategoryId = diagnostics.Id,
                    SellerId = seller.Id,
                    ImageUrl = "product_images/سماعه طبيب ماركة جرانزيا كلاسيك Granzia Classico ا.jpg"
                },
                new() {
                    Title = "سماعه طبيب ماركة ماركة الترا لايف بروفيشنال Ultral life الألمانية مستوردة ضمان 3 سنوات",
                    Description = "سماعه طبيب ماركة ماركة الترا لايف بروفيشنال Ultral life الألمانية مستوردة",
                    Price = 1499.00m,
                    Stock = 30,
                    Condition = ProductCondition.New,
                    CategoryId = diagnostics.Id,
                    SellerId = seller.Id,
                    ImageUrl = "product_images/سماعه طبيب ماركة ماركة الترا لايف بروفيشنال Ultral.jpg"
                },
                new() {
                    Title = "سماعه طبيب ماركة ماركة الترا لايف لايت Ultral life الألمانية مستوردة ضمان 3 سنوات",
                    Description = "سماعه طبيب ماركة ماركة الترا لايف لايت Ultral life الألمانية مستوردة",
                    Price = 449.00m,
                    Stock = 40,
                    Condition = ProductCondition.New,
                    CategoryId = diagnostics.Id,
                    SellerId = seller.Id,
                    ImageUrl = "product_images/سماعه طبيب ماركة ماركة الترا لايف لايت Ultral life.jpg"
                },
                new() {
                    Title = "سماعه طبيب ماركة ماركة روز ماكس Rossmax EB200 السويسرية مستوردة ضمان سنيتن",
                    Description = "سماعه طبيب ماركة ماركة روز ماكس Rossmax EB200 السويسرية مستوردة ضمان سنيتن\nالمميزات :\n\n أغطية‬ ‫لينة‬ ‫للاذن\n‬‫واجهة‬ ‫متبادلة‬ ‫من‬ ‫الالومنيوم\n‬‫أنبوب‬ ‫خالي‬ ‫من‬ ‫الاتكس\n ضمان سنتين",
                    Price = 449.00m,
                    Stock = 60,
                    Condition = ProductCondition.New,
                    CategoryId = diagnostics.Id,
                    SellerId = seller.Id,
                    ImageUrl = "product_images/سماعه طبيب ماركة ماركة روز ماكس Rossmax EB200 السو.jpg"
                },
                new() {
                    Title = "عدة تدريب الخياطه للطلبة كلية طب",
                    Description = "عدة تدريب الخياطه للطلبة كلية طب",
                    Price = 1499.00m,
                    Stock = 25,
                    Condition = ProductCondition.New,
                    CategoryId = instruments.Id,
                    SellerId = seller.Id,
                    ImageUrl = "product_images/عدة تدريب الخياطه للطلبة كلية طب.jpg"
                },
                new() {
                    Title = "اصابع جلد -جولدن-golden-medical-finger",
                    Description = "الأصابع الطبية تستخدم في الرعاية الصحية للقيام بالفحص الطبي وإجراء الإجراءات الطبية.\nتحتوي العلبة على 100 قطعة",
                    Price = 40.00m,
                    Stock = 500,
                    Condition = ProductCondition.New,
                    CategoryId = supplies.Id,
                    SellerId = seller.Id,
                    ImageUrl = "product_images/اصابع جلد -جولدن-golden-medical-finger.jpg"
                },
                new() {
                    Title = "بالطو طبيب فيترو",
                    Description = "No description available",
                    Price = 150.00m,
                    Stock = 120,
                    Condition = ProductCondition.New,
                    CategoryId = personalCare.Id,
                    SellerId = seller.Id,
                    ImageUrl = "product_images/بالطو طبيب فيترو.jpg"
                },
                new() {
                    Title = "حفاضات هولدر 30قطعه مقاس ميديم الموفره",
                    Description = "No description available",
                    Price = 650.00m,
                    Stock = 150,
                    Condition = ProductCondition.New,
                    CategoryId = personalCare.Id,
                    SellerId = seller.Id,
                    ImageUrl = "product_images/حفاضات هولدر 30قطعه مقاس ميديم الموفره.jpg"
                },
                new() {
                    Title = "سماعة برايم Prime",
                    Description = "No description available",
                    Price = 90.00m,
                    Stock = 200,
                    Condition = ProductCondition.New,
                    CategoryId = diagnostics.Id,
                    SellerId = seller.Id,
                    ImageUrl = "product_images/سماعة برايم Prime.jpg"
                },
                new() {
                    Title = "سماعة طبيب جرانزيا كلاسيكو Granzia",
                    Description = "سماعة طبيب جرانزيا كلاسيكو Classico",
                    Price = 180.00m,
                    Stock = 90,
                    Condition = ProductCondition.New,
                    CategoryId = diagnostics.Id,
                    SellerId = seller.Id,
                    ImageUrl = "product_images/سماعة طبيب جرانزيا كلاسيكو Granzia.jpg"
                },
                new() {
                    Title = "سماعة طبية Granzia Classico – الخيار المثالي للطلاب",
                    Description = "تواصل معنا",
                    Price = 310.00m,
                    Stock = 70,
                    Condition = ProductCondition.New,
                    CategoryId = diagnostics.Id,
                    SellerId = seller.Id,
                    ImageUrl = "product_images/سماعة طبية Granzia Classico – الخيار المثالي للطلا.jpg"
                },
                new() {
                    Title = "Mercury Thermometer",
                    Description = "تواصل معنا",
                    Price = 85.00m,
                    Stock = 110,
                    Condition = ProductCondition.New,
                    CategoryId = diagnostics.Id,
                    SellerId = seller.Id,
                    ImageUrl = "product_images/Mercury Thermometer.jpg"
                },
                new() {
                    Title = "جهاز الضغط الزئبقى Alpk2،",
                    Description = "تواصل معنا",
                    Price = 2700.00m,
                    Stock = 35,
                    Condition = ProductCondition.New,
                    CategoryId = diagnostics.Id,
                    SellerId = seller.Id,
                    ImageUrl = "product_images/جهاز الضغط الزئبقى Alpk2،.jpg"
                },
                new() {
                    Title = "الباكدج الطبي المتكامل: Vital Signs & Suture Bundle",
                    Description = "تواصل معنا",
                    Price = 3510.00m,
                    Stock = 15,
                    Condition = ProductCondition.New,
                    CategoryId = equipment.Id,
                    SellerId = seller.Id,
                    ImageUrl = "product_images/الباكدج الطبي المتكامل Vital Signs & Suture Bundle.jpg"
                },
                new() {
                    Title = "باكدج أدوات خياطة الجروح (Suture Kit)",
                    Description = "تواصل معنا",
                    Price = 560.00m,
                    Stock = 45,
                    Condition = ProductCondition.New,
                    CategoryId = supplies.Id,
                    SellerId = seller.Id,
                    ImageUrl = "product_images/باكدج أدوات خياطة الجروح Suture Kit.jpg"
                },
                new() {
                    Title = "بالطو طبي أبيض عالي الجودة - قابل للتخصيص",
                    Description = "تواصل معنا",
                    Price = 380.00m,
                    Stock = 60,
                    Condition = ProductCondition.New,
                    CategoryId = personalCare.Id,
                    SellerId = seller.Id,
                    ImageUrl = "product_images/بالطو طبي أبيض عالي الجودة - قابل للتخصيص.jpg"
                }
            };
            await context.Products.AddRangeAsync(products);
            await context.SaveChangesAsync();
        }

        // ── 4. Resources ─────────────────────────────────────────────────────────
        if (!await context.Resources.AnyAsync())
        {
            var stethoscope = await context.Products.FirstOrDefaultAsync(p => p.Title == "سماعه طبيب ماركة جرانزيا كلاسيك Granzia Classico الإيطالية مستوردة ضمان سنتين");
            var bpMonitor   = await context.Products.FirstOrDefaultAsync(p => p.Title == "جهاز قياس ضغط الدم ( زئبقى ) ماركة البك تو ALPK2 اليابانية مستورد");
            var oximeter    = await context.Products.FirstOrDefaultAsync(p => p.Title == "Mercury Thermometer");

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
            var mask      = await context.Products.FirstOrDefaultAsync(p => p.Title == "اصابع جلد -جولدن-golden-medical-finger");
            var gloves    = await context.Products.FirstOrDefaultAsync(p => p.Title == "حفاضات هولدر 30قطعه مقاس ميديم الموفره");
            var thermom   = await context.Products.FirstOrDefaultAsync(p => p.Title == "Mercury Thermometer");
            var sanitiser = await context.Products.FirstOrDefaultAsync(p => p.Title == "بالطو طبيب فيترو");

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
