namespace LaptopShopInventory.DTOs;

public class PurchaseItemCreateDto
{
    public int ProductId { get; set; }
    public int Qty { get; set; }
    public decimal UnitCost { get; set; }
}

public class PurchaseCreateDto
{
    public int SupplierId { get; set; }
    public DateTime? PurchaseDate { get; set; }
    public decimal Discount { get; set; } = 0;
    public string? Notes { get; set; }
    public List<PurchaseItemCreateDto> Items { get; set; } = new();
}
