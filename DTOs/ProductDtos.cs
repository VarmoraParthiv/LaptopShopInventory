using LaptopShopInventory.Models;

namespace LaptopShopInventory.DTOs;

public class ProductCreateDto
{
    public string Name { get; set; } = string.Empty;
    public string? Brand { get; set; }
    public string? ModelNo { get; set; }
    public string SKU { get; set; } = string.Empty;
    public string? SerialNumber { get; set; }
    public int CategoryId { get; set; }
    public decimal PurchasePrice { get; set; }
    public decimal SalePrice { get; set; }
    public decimal TaxPercent { get; set; } = 18;
    public int StockQty { get; set; } = 0;
    public int ReorderLevel { get; set; } = 5;
    public string? Description { get; set; }
}

public class ProductUpdateDto : ProductCreateDto
{
    public bool IsActive { get; set; } = true;
}

public class StockAdjustDto
{
    public int ProductId { get; set; }
    // "in" or "out"
    public string Direction { get; set; } = "in";
    public int Qty { get; set; }
    public string? Notes { get; set; }
}

public class ProductViewDto
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Brand { get; set; }
    public string? ModelNo { get; set; }
    public string SKU { get; set; } = string.Empty;
    public int CategoryId { get; set; }
    public string CategoryName { get; set; } = string.Empty;
    public decimal PurchasePrice { get; set; }
    public decimal SalePrice { get; set; }
    public decimal TaxPercent { get; set; }
    public int StockQty { get; set; }
    public int ReorderLevel { get; set; }
    public bool IsLowStock { get; set; }
    public bool IsActive { get; set; }
    public string? Description { get; set; }

    public static ProductViewDto FromEntity(Product p) => new()
    {
        Id = p.Id,
        Name = p.Name,
        Brand = p.Brand,
        ModelNo = p.ModelNo,
        SKU = p.SKU,
        CategoryId = p.CategoryId,
        CategoryName = p.Category?.Name ?? string.Empty,
        PurchasePrice = p.PurchasePrice,
        SalePrice = p.SalePrice,
        TaxPercent = p.TaxPercent,
        StockQty = p.StockQty,
        ReorderLevel = p.ReorderLevel,
        IsLowStock = p.IsLowStock,
        IsActive = p.IsActive,
        Description = p.Description
    };
}
