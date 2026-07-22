using LaptopShopInventory.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace LaptopShopInventory.Controllers;

[ApiController]
[Route("api/[controller]")]
public class StockController : ControllerBase
{
    private readonly AppDbContext _db;
    public StockController(AppDbContext db) => _db = db;

    [HttpGet("ledger")]
    public async Task<IActionResult> GetLedger(
        [FromQuery] int? productId,
        [FromQuery] DateTime? from,
        [FromQuery] DateTime? to,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 50)
    {
        var query = _db.StockTransactions.Include(t => t.Product).AsQueryable();

        if (productId.HasValue) query = query.Where(t => t.ProductId == productId);
        if (from.HasValue) query = query.Where(t => t.CreatedAt >= from.Value.Date);
        if (to.HasValue) query = query.Where(t => t.CreatedAt < to.Value.Date.AddDays(1));

        var total = await query.CountAsync();
        var items = await query
            .OrderByDescending(t => t.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(t => new
            {
                t.Id,
                ProductName = t.Product!.Name,
                ProductSKU = t.Product.SKU,
                Type = t.Type.ToString(),
                RefType = t.RefType.ToString(),
                t.RefNo,
                t.Qty,
                t.BalanceAfter,
                t.UnitCost,
                t.Notes,
                t.CreatedAt
            })
            .ToListAsync();

        return Ok(new { total, page, pageSize, items });
    }
}
