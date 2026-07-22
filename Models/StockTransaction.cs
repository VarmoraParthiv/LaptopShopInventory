using System.ComponentModel.DataAnnotations.Schema;

namespace LaptopShopInventory.Models;

public class StockTransaction
{
    public int Id { get; set; }

    public int ProductId { get; set; }
    public Product? Product { get; set; }

    public StockTransactionType Type { get; set; }

    public int Qty { get; set; }

    public StockRefType RefType { get; set; }

    // Id of the Purchase / Sale / Adjustment this transaction came from
    public int? RefId { get; set; }

    public string? RefNo { get; set; }

    public string? Notes { get; set; }

    // Product's stock quantity immediately after this transaction was applied
    public int BalanceAfter { get; set; }

    [Column(TypeName = "decimal(18,2)")]
    public decimal? UnitCost { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
