namespace LaptopShopInventory.DTOs;

public class SaleItemCreateDto
{
    public int ProductId { get; set; }
    public int Qty { get; set; }
    // If omitted, product's current SalePrice is used
    public decimal? UnitPrice { get; set; }
}

public class SaleCreateDto
{
    public int? CustomerId { get; set; }
    public DateTime? SaleDate { get; set; }
    public decimal Discount { get; set; } = 0;
    // 0 Cash, 1 Card, 2 UPI, 3 BankTransfer, 4 Credit
    public int PaymentMethod { get; set; } = 0;
    public string? Notes { get; set; }
    public List<SaleItemCreateDto> Items { get; set; } = new();
}
