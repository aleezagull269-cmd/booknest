using BookNest.Web.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace BookNest.Web.Data;

/// <summary>
/// Seeds Identity roles, the Admin account from configuration, and demo catalog data in Development/Docker.
/// Never runs automatic migrations in Production.
/// </summary>
public static class DbInitializer
{
    public const string AdminRole = "Admin";
    public const string CustomerRole = "Customer";

    public static async Task InitializeAsync(WebApplication app)
    {
        using var scope = app.Services.CreateScope();
        var services = scope.ServiceProvider;
        var logger = services.GetRequiredService<ILoggerFactory>().CreateLogger("DbInitializer");
        var db = services.GetRequiredService<ApplicationDbContext>();
        var config = services.GetRequiredService<IConfiguration>();
        var env = app.Environment;

        // Only run migrations automatically in Development or Docker environments
        if (env.IsDevelopment() || env.IsEnvironment("Docker"))
        {
            logger.LogInformation("Applying EF Core migrations for {Environment}...", env.EnvironmentName);
            await db.Database.MigrateAsync();
        }

        // Seed Roles
        var roleManager = services.GetRequiredService<RoleManager<IdentityRole>>();
        foreach (var role in new[] { AdminRole, CustomerRole })
        {
            if (!await roleManager.RoleExistsAsync(role))
            {
                await roleManager.CreateAsync(new IdentityRole(role));
            }
        }

        // Seed Admin account from Admin__Email and Admin__Password (user-secrets or env vars)
        var adminEmail = config["Admin:Email"];
        var adminPassword = config["Admin:Password"];
        if (!string.IsNullOrWhiteSpace(adminEmail) && !string.IsNullOrWhiteSpace(adminPassword))
        {
            var userManager = services.GetRequiredService<UserManager<ApplicationUser>>();
            var existingAdmin = await userManager.FindByEmailAsync(adminEmail);
            if (existingAdmin is null)
            {
                var admin = new ApplicationUser
                {
                    UserName = adminEmail,
                    Email = adminEmail,
                    EmailConfirmed = true
                };

                var result = await userManager.CreateAsync(admin, adminPassword);
                if (result.Succeeded)
                {
                    await userManager.AddToRoleAsync(admin, AdminRole);
                    db.CustomerProfiles.Add(new CustomerProfile
                    {
                        UserId = admin.Id,
                        FullName = "BookNest Administrator"
                    });
                    await db.SaveChangesAsync();
                    logger.LogInformation("Seeded Admin account for {Email}.", adminEmail);
                }
                else
                {
                    logger.LogWarning("Failed to seed Admin account: {Errors}",
                        string.Join(", ", result.Errors.Select(e => e.Description)));
                }
            }
        }
        else
        {
            logger.LogWarning("Admin:Email or Admin:Password is not configured; skipping Admin seeding.");
        }

        // Seed demo categories and 22 Pakistani books & stationery products in Development/Docker
        if ((env.IsDevelopment() || env.IsEnvironment("Docker")) && !await db.Categories.AnyAsync())
        {
            await SeedCatalogAsync(db);
            logger.LogInformation("Seeded demo categories and products.");
        }

        // Seed a demo customer, delivered order, and sample verified reviews in Development/Docker
        if ((env.IsDevelopment() || env.IsEnvironment("Docker")) && !await db.Reviews.AnyAsync())
        {
            var userManager = services.GetRequiredService<UserManager<ApplicationUser>>();
            await SeedDemoReviewsAsync(db, userManager);
            logger.LogInformation("Seeded demo customer and sample product reviews.");
        }
    }

    private static async Task SeedCatalogAsync(ApplicationDbContext db)
    {
        var categories = new List<Category>
        {
            new() { Name = "Urdu Literature", Description = "Classic and modern Urdu novels, poetry, and prose from Pakistan." },
            new() { Name = "English Fiction", Description = "Contemporary and classic English novels by Pakistani and international authors." },
            new() { Name = "Computer Science & IT", Description = "Programming, software engineering, and university textbooks." },
            new() { Name = "Academic & CSS Prep", Description = "O/A Levels, MDCAT, ECAT, and CSS/PMS preparation books." },
            new() { Name = "Notebooks & Journals", Description = "Hardcover journals, spiral registers, and sketchbooks." },
            new() { Name = "Writing & Art Supplies", Description = "Fountain pens, gel pens, markers, geometry sets, and desk accessories." }
        };

        db.Categories.AddRange(categories);
        await db.SaveChangesAsync();

        var catMap = categories.ToDictionary(c => c.Name, c => c.Id);

        var products = new List<Product>
        {
            // Urdu Literature (4)
            new()
            {
                CategoryId = catMap["Urdu Literature"],
                Name = "Peer-e-Kamil (SAW)",
                ProductType = ProductType.Book,
                Author = "Umera Ahmad",
                ISBN = "978-969-35-2101-1",
                Publisher = "Ilm-o-Irfan Publishers, Lahore",
                Price = 1450m,
                StockQuantity = 35,
                Description = "One of Pakistan's best-selling spiritual and social Urdu novels exploring faith, redemption, and purpose."
            },
            new()
            {
                CategoryId = catMap["Urdu Literature"],
                Name = "Jannat Kay Pattay",
                ProductType = ProductType.Book,
                Author = "Nemrah Ahmad",
                ISBN = "978-969-35-2210-0",
                Publisher = "Zanjabeel Press, Lahore",
                Price = 1650m,
                StockQuantity = 28,
                Description = "A gripping Urdu thriller and moral journey set between Islamabad and Istanbul."
            },
            new()
            {
                CategoryId = catMap["Urdu Literature"],
                Name = "Raja Gidh",
                ProductType = ProductType.Book,
                Author = "Bano Qudsia",
                ISBN = "978-969-35-1002-2",
                Publisher = "Sang-e-Meel Publications",
                Price = 1350m,
                StockQuantity = 20,
                Description = "A timeless philosophical Urdu classic examining ethics, love, and human nature."
            },
            new()
            {
                CategoryId = catMap["Urdu Literature"],
                Name = "Kulliyat-e-Iqbal (Urdu)",
                ProductType = ProductType.Book,
                Author = "Allama Muhammad Iqbal",
                ISBN = "978-969-416-001-6",
                Publisher = "Iqbal Academy Pakistan",
                Price = 1800m,
                StockQuantity = 18,
                Description = "Complete Urdu poetic works of Allama Iqbal including Bang-e-Dra, Bal-e-Jibril, and Zarb-e-Kalim."
            },

            // English Fiction (4)
            new()
            {
                CategoryId = catMap["English Fiction"],
                Name = "The Kite Runner",
                ProductType = ProductType.Book,
                Author = "Khaled Hosseini",
                ISBN = "978-1-59463-193-1",
                Publisher = "Riverhead Books",
                Price = 1250m,
                StockQuantity = 40,
                Description = "An unforgettable story of friendship, betrayal, and redemption."
            },
            new()
            {
                CategoryId = catMap["English Fiction"],
                Name = "Moth Smoke",
                ProductType = ProductType.Book,
                Author = "Mohsin Hamid",
                ISBN = "978-0-374-52762-4",
                Publisher = "Farrar, Straus and Giroux",
                Price = 1550m,
                StockQuantity = 15,
                Description = "A sharp contemporary novel set in Lahore during the summer of 1998."
            },
            new()
            {
                CategoryId = catMap["English Fiction"],
                Name = "A Case of Exploding Mangoes",
                ProductType = ProductType.Book,
                Author = "Mohammed Hanif",
                ISBN = "978-0-307-26942-3",
                Publisher = "Vintage",
                Price = 1490m,
                StockQuantity = 22,
                Description = "A darkly comic political satire rooted in Pakistani history."
            },
            new()
            {
                CategoryId = catMap["English Fiction"],
                Name = "The Forty Rules of Love",
                ProductType = ProductType.Book,
                Author = "Elif Shafak",
                ISBN = "978-0-14-312135-0",
                Publisher = "Penguin Books",
                Price = 1390m,
                StockQuantity = 30,
                Description = "A dual-timeline novel weaving together modern life and the bond between Rumi and Shams of Tabriz."
            },

            // Computer Science & IT (4)
            new()
            {
                CategoryId = catMap["Computer Science & IT"],
                Name = "C# 14 and .NET 10 Modern Cross-Platform Development",
                ProductType = ProductType.Book,
                Author = "Mark J. Price",
                ISBN = "978-1-83588-122-4",
                Publisher = "Packt Publishing",
                Price = 4200m,
                StockQuantity = 14,
                Description = "Practical guide to C#, ASP.NET Core MVC, Entity Framework Core, and cloud deployment."
            },
            new()
            {
                CategoryId = catMap["Computer Science & IT"],
                Name = "Clean Code: A Handbook of Agile Software Craftsmanship",
                ProductType = ProductType.Book,
                Author = "Robert C. Martin",
                ISBN = "978-0-13-235088-4",
                Publisher = "Prentice Hall",
                Price = 3400m,
                StockQuantity = 16,
                Description = "Essential principles and patterns for writing readable, maintainable code."
            },
            new()
            {
                CategoryId = catMap["Computer Science & IT"],
                Name = "Introduction to Algorithms (CLRS)",
                ProductType = ProductType.Book,
                Author = "Thomas H. Cormen",
                ISBN = "978-0-262-04630-5",
                Publisher = "MIT Press",
                Price = 5500m,
                StockQuantity = 10,
                Description = "Comprehensive university textbook on data structures and algorithm design."
            },
            new()
            {
                CategoryId = catMap["Computer Science & IT"],
                Name = "Designing Data-Intensive Applications",
                ProductType = ProductType.Book,
                Author = "Martin Kleppmann",
                ISBN = "978-1-4493-7332-0",
                Publisher = "O'Reilly Media",
                Price = 4600m,
                StockQuantity = 12,
                Description = "Deep dive into reliable, scalable, and maintainable distributed systems."
            },

            // Academic & CSS Prep (3)
            new()
            {
                CategoryId = catMap["Academic & CSS Prep"],
                Name = "Pakistan: A Hard Country",
                ProductType = ProductType.Book,
                Author = "Anatol Lieven",
                ISBN = "978-0-14-103824-7",
                Publisher = "Penguin",
                Price = 2100m,
                StockQuantity = 19,
                Description = "Widely recommended reference for CSS Pakistan Affairs and history."
            },
            new()
            {
                CategoryId = catMap["Academic & CSS Prep"],
                Name = "High School English Grammar & Composition",
                ProductType = ProductType.Book,
                Author = "Wren & Martin",
                ISBN = "978-93-5253-014-4",
                Publisher = "S. Chand Publishing",
                Price = 950m,
                StockQuantity = 50,
                Description = "Classic English grammar and précis writing guide for students and competitive exams."
            },
            new()
            {
                CategoryId = catMap["Academic & CSS Prep"],
                Name = "Cambridge O Level Mathematics Coursebook",
                ProductType = ProductType.Book,
                Author = "Dean Chalmers",
                ISBN = "978-1-108-40719-9",
                Publisher = "Cambridge University Press",
                Price = 2650m,
                StockQuantity = 24,
                Description = "Complete syllabus coverage with worked examples and practice exercises."
            },

            // Notebooks & Journals (3)
            new()
            {
                CategoryId = catMap["Notebooks & Journals"],
                Name = "BookNest Classic Hardcover A5 Dotted Journal",
                ProductType = ProductType.Stationery,
                Brand = "BookNest Studio",
                Price = 750m,
                StockQuantity = 60,
                Description = "192 pages of 100gsm ivory acid-free paper with ribbon bookmark and elastic closure."
            },
            new()
            {
                CategoryId = catMap["Notebooks & Journals"],
                Name = "Urdu Calligraphy & Sketch Pad (A4, 140gsm)",
                ProductType = ProductType.Stationery,
                Brand = "QalamCraft Pakistan",
                Price = 620m,
                StockQuantity = 45,
                Description = "Smooth heavyweight sheets ideal for qalam, ink, and pencil sketching."
            },
            new()
            {
                CategoryId = catMap["Notebooks & Journals"],
                Name = "University 5-Subject Spiral Register (300 Pages)",
                ProductType = ProductType.Stationery,
                Brand = "Lucky Star Stationery",
                Price = 480m,
                StockQuantity = 80,
                Description = "Divided into 5 color-coded sections for semester lecture notes."
            },

            // Writing & Art Supplies (4)
            new()
            {
                CategoryId = catMap["Writing & Art Supplies"],
                Name = "Dollar Fountain Pen 717i (Pack of 2 + Ink)",
                ProductType = ProductType.Stationery,
                Brand = "Dollar Industries",
                Price = 350m,
                StockQuantity = 100,
                Description = "Reliable everyday Pakistani fountain pen with smooth iridium nib and blue ink bottle."
            },
            new()
            {
                CategoryId = catMap["Writing & Art Supplies"],
                Name = "Piano Gel Pen 0.5mm Black (Box of 10)",
                ProductType = ProductType.Stationery,
                Brand = "Piano Pakistan",
                Price = 420m,
                StockQuantity = 75,
                Description = "Quick-drying smudge-free gel ink for crisp exam and note writing."
            },
            new()
            {
                CategoryId = catMap["Writing & Art Supplies"],
                Name = "Casio FX-991EX Scientific Calculator",
                ProductType = ProductType.Stationery,
                Brand = "Casio",
                Price = 3850m,
                StockQuantity = 25,
                Description = "552-function non-programmable scientific calculator approved for engineering & university exams."
            },
            new()
            {
                CategoryId = catMap["Writing & Art Supplies"],
                Name = "Faber-Castell Pastel Highlighter Set (6 Colors)",
                ProductType = ProductType.Stationery,
                Brand = "Faber-Castell",
                Price = 890m,
                StockQuantity = 55,
                Description = "Soft pastel chisel-tip highlighters for textbooks and study planners."
            }
        };

        db.Products.AddRange(products);
        await db.SaveChangesAsync();
    }

    private static async Task SeedDemoReviewsAsync(ApplicationDbContext db, UserManager<ApplicationUser> userManager)
    {
        const string demoEmail = "customer@booknest.pk";
        var customer = await userManager.FindByEmailAsync(demoEmail);
        if (customer is null)
        {
            customer = new ApplicationUser
            {
                UserName = demoEmail,
                Email = demoEmail,
                EmailConfirmed = true
            };
            var created = await userManager.CreateAsync(customer, "Customer!2026");
            if (!created.Succeeded) return;

            await userManager.AddToRoleAsync(customer, CustomerRole);
            db.CustomerProfiles.Add(new CustomerProfile
            {
                UserId = customer.Id,
                FullName = "Ayesha Siddiqui",
                Phone = "0300-1234567"
            });
            db.Addresses.Add(new Address
            {
                UserId = customer.Id,
                Label = "Home",
                RecipientName = "Ayesha Siddiqui",
                Phone = "0300-1234567",
                StreetAddress = "House 14, Block H, Gulberg II",
                City = "Lahore",
                PostalCode = "54660",
                IsDefault = true
            });
            await db.SaveChangesAsync();
        }

        var sampleProducts = await db.Products.OrderBy(p => p.Id).Take(3).ToListAsync();
        if (sampleProducts.Count == 0) return;

        var subtotal = sampleProducts.Sum(p => p.Price);
        var order = new Order
        {
            OrderNumber = "BN-20261201-DEMO",
            UserId = customer.Id,
            Status = OrderStatus.Delivered,
            Subtotal = subtotal,
            DeliveryCharge = 0m,
            TotalAmount = subtotal,
            ShippingRecipientName = "Ayesha Siddiqui",
            ShippingPhone = "0300-1234567",
            ShippingStreetAddress = "House 14, Block H, Gulberg II",
            ShippingCity = "Lahore",
            ShippingPostalCode = "54660",
            CreatedAt = DateTime.UtcNow.AddDays(-5),
            Items = sampleProducts.Select(p => new OrderItem
            {
                ProductId = p.Id,
                ProductNameSnapshot = p.Name,
                UnitPrice = p.Price,
                Quantity = 1
            }).ToList(),
            Payment = new Payment
            {
                Method = PaymentMethod.CashOnDelivery,
                Status = PaymentStatus.Paid,
                Amount = subtotal,
                PaidAt = DateTime.UtcNow.AddDays(-2)
            }
        };
        db.Orders.Add(order);

        var comments = new[]
        {
            "Original print quality and fast Cash on Delivery in Lahore. Highly recommended!",
            "Clean binding, crisp pages, and arrived well-packaged without any corner damage.",
            "Great value for the price in PKR. Will definitely order more books from BookNest."
        };

        for (var i = 0; i < sampleProducts.Count; i++)
        {
            db.Reviews.Add(new Review
            {
                ProductId = sampleProducts[i].Id,
                UserId = customer.Id,
                Rating = i == 1 ? 4 : 5,
                Comment = comments[i],
                IsHidden = false,
                CreatedAt = DateTime.UtcNow.AddDays(-1)
            });
        }

        await db.SaveChangesAsync();
    }
}
