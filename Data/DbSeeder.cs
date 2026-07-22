using LaptopShopInventory.Models;

namespace LaptopShopInventory.Data;

public static class DbSeeder
{
    public static void Seed(AppDbContext db)
    {
        db.Database.EnsureCreated();

        if (!db.Categories.Any())
        {
            var categories = new List<Category>
            {
                new() { Name = "Laptops", Description = "Notebook computers" },
                new() { Name = "Accessories", Description = "Bags, mice, keyboards, chargers" },
                new() { Name = "Components", Description = "RAM, SSD, HDD, batteries" },
                new() { Name = "Monitors", Description = "External displays" },
                new() { Name = "Software & Licenses", Description = "OS, antivirus, office licenses" }
            };
            db.Categories.AddRange(categories);
            db.SaveChanges();
        }

        if (!db.Suppliers.Any())
        {
            db.Suppliers.Add(new Supplier
            {
                Name = "Local Distributor",
                Phone = "9999900000",
                Email = "supplier@example.com",
                Address = "Surat, Gujarat",
                IsActive = true
            });
            db.SaveChanges();
        }

        if (!db.Customers.Any())
        {
            db.Customers.Add(new Customer
            {
                Name = "Walk-in Customer",
                Phone = "-",
                IsActive = true
            });
            db.SaveChanges();
        }

        if (!db.Products.Any())
        {
            var laptopCat = db.Categories.First(c => c.Name == "Laptops");
            var accCat = db.Categories.First(c => c.Name == "Accessories");

            var products = new List<Product>
            {
                new()
                {
                    Name = "Dell Vostro 15",
                    Brand = "Dell",
                    ModelNo = "Vostro-3520",
                    SKU = "DELL-VOS-3520",
                    CategoryId = laptopCat.Id,
                    PurchasePrice = 38000,
                    SalePrice = 44500,
                    TaxPercent = 18,
                    StockQty = 8,
                    ReorderLevel = 3
                },
                new()
                {
                    Name = "HP Pavilion 14",
                    Brand = "HP",
                    ModelNo = "Pavilion-14-ec",
                    SKU = "HP-PAV-14EC",
                    CategoryId = laptopCat.Id,
                    PurchasePrice = 42000,
                    SalePrice = 49900,
                    TaxPercent = 18,
                    StockQty = 5,
                    ReorderLevel = 2
                },
                new()
                {
                    Name = "Wireless Mouse",
                    Brand = "Logitech",
                    ModelNo = "M221",
                    SKU = "LOGI-M221",
                    CategoryId = accCat.Id,
                    PurchasePrice = 350,
                    SalePrice = 599,
                    TaxPercent = 18,
                    StockQty = 40,
                    ReorderLevel = 10
                },
                new()
                {
                    Name = "Laptop Bag 15.6\"",
                    Brand = "Generic",
                    ModelNo = "BAG-156",
                    SKU = "BAG-156-BLK",
                    CategoryId = accCat.Id,
                    PurchasePrice = 400,
                    SalePrice = 799,
                    TaxPercent = 12,
                    StockQty = 25,
                    ReorderLevel = 5
                }
            };

            db.Products.AddRange(products);
            db.SaveChanges();

            // Log opening stock as stock-in transactions so the ledger has history
            foreach (var p in products)
            {
                db.StockTransactions.Add(new StockTransaction
                {
                    ProductId = p.Id,
                    Type = StockTransactionType.In,
                    Qty = p.StockQty,
                    RefType = StockRefType.ManualAdjustment,
                    Notes = "Opening stock",
                    BalanceAfter = p.StockQty,
                    UnitCost = p.PurchasePrice
                });
            }
            db.SaveChanges();
        }
    }
}
