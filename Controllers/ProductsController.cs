using LaptopShopInventory.Data;
using LaptopShopInventory.DTOs;
using LaptopShopInventory.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace LaptopShopInventory.Controllers;

[ApiController]
[Route("api/[controller]")]
public class ProductsController : ControllerBase
{
    private readonly AppDbContext _db;
    public ProductsController(AppDbContext db) => _db = db;

    [HttpGet]
    public async Task<IActionResult> GetAll(
        [FromQuery] string? search,
        [FromQuery] int? categoryId,
        [FromQuery] bool? lowStockOnly,
        [FromQuery] bool activeOnly = true)
    {
        var query = _db.Products.Include(p => p.Category).AsQueryable();

        if (activeOnly) query = query.Where(p => p.IsActive);
        if (categoryId.HasValue) query = query.Where(p => p.CategoryId == categoryId);
        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim().ToLower();
            query = query.Where(p =>
                p.Name.ToLower().Contains(term) ||
                p.SKU.ToLower().Contains(term) ||
                (p.Brand != null && p.Brand.ToLower().Contains(term)));
        }

        var list = await query.OrderBy(p => p.Name).ToListAsync();
        if (lowStockOnly == true) list = list.Where(p => p.IsLowStock).ToList();

        return Ok(list.Select(ProductViewDto.FromEntity));
    }

    [HttpGet("{id:int}")]
    public async Task<IActionResult> Get(int id)
    {
        var product = await _db.Products.Include(p => p.Category).FirstOrDefaultAsync(p => p.Id == id);
        return product is null ? NotFound() : Ok(ProductViewDto.FromEntity(product));
    }

    [HttpGet("low-stock")]
    public async Task<IActionResult> GetLowStock()
    {
        var products = await _db.Products.Include(p => p.Category)
            .Where(p => p.IsActive)
            .ToListAsync();
        var low = products.Where(p => p.IsLowStock).Select(ProductViewDto.FromEntity);
        return Ok(low);
    }

    [HttpPost]
    public async Task<IActionResult> Create(ProductCreateDto dto)
    {
        if (await _db.Products.AnyAsync(p => p.SKU == dto.SKU))
            return BadRequest(new { message = $"SKU '{dto.SKU}' already exists." });

        var product = new Product
        {
            Name = dto.Name,
            Brand = dto.Brand,
            ModelNo = dto.ModelNo,
            SKU = dto.SKU,
            SerialNumber = dto.SerialNumber,
            CategoryId = dto.CategoryId,
            PurchasePrice = dto.PurchasePrice,
            SalePrice = dto.SalePrice,
            TaxPercent = dto.TaxPercent,
            StockQty = dto.StockQty,
            ReorderLevel = dto.ReorderLevel,
            Description = dto.Description,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };
        _db.Products.Add(product);
        await _db.SaveChangesAsync();

        if (dto.StockQty > 0)
        {
            _db.StockTransactions.Add(new StockTransaction
            {
                ProductId = product.Id,
                Type = StockTransactionType.In,
                Qty = dto.StockQty,
                RefType = StockRefType.ManualAdjustment,
                Notes = "Opening stock at creation",
                BalanceAfter = product.StockQty,
                UnitCost = product.PurchasePrice
            });
            await _db.SaveChangesAsync();
        }

        await _db.Entry(product).Reference(p => p.Category).LoadAsync();
        return CreatedAtAction(nameof(Get), new { id = product.Id }, ProductViewDto.FromEntity(product));
    }

    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(int id, ProductUpdateDto dto)
    {
        var product = await _db.Products.Include(p => p.Category).FirstOrDefaultAsync(p => p.Id == id);
        if (product is null) return NotFound();

        if (await _db.Products.AnyAsync(p => p.SKU == dto.SKU && p.Id != id))
            return BadRequest(new { message = $"SKU '{dto.SKU}' already used by another product." });

        product.Name = dto.Name;
        product.Brand = dto.Brand;
        product.ModelNo = dto.ModelNo;
        product.SKU = dto.SKU;
        product.SerialNumber = dto.SerialNumber;
        product.CategoryId = dto.CategoryId;
        product.PurchasePrice = dto.PurchasePrice;
        product.SalePrice = dto.SalePrice;
        product.TaxPercent = dto.TaxPercent;
        product.ReorderLevel = dto.ReorderLevel;
        product.Description = dto.Description;
        product.IsActive = dto.IsActive;
        product.UpdatedAt = DateTime.UtcNow;
        // NOTE: StockQty is intentionally NOT editable here directly -
        // use /api/products/adjust-stock so every change is logged in the ledger.

        await _db.SaveChangesAsync();
        return Ok(ProductViewDto.FromEntity(product));
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        var product = await _db.Products.FindAsync(id);
        if (product is null) return NotFound();
        product.IsActive = false; // soft delete - keep history intact
        product.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();
        return NoContent();
    }

    /// <summary>
    /// Manually add or remove stock (damage, correction, return, etc.).
    /// Every adjustment is written to the StockTransaction ledger.
    /// </summary>
    [HttpPost("adjust-stock")]
    public async Task<IActionResult> AdjustStock(StockAdjustDto dto)
    {
        if (dto.Qty <= 0) return BadRequest(new { message = "Qty must be greater than zero." });

        var product = await _db.Products.FindAsync(dto.ProductId);
        if (product is null) return NotFound(new { message = "Product not found." });

        var direction = dto.Direction.Trim().ToLower();
        if (direction != "in" && direction != "out")
            return BadRequest(new { message = "Direction must be 'in' or 'out'." });

        if (direction == "out" && product.StockQty < dto.Qty)
            return BadRequest(new { message = $"Cannot remove {dto.Qty} units - only {product.StockQty} in stock." });

        product.StockQty += direction == "in" ? dto.Qty : -dto.Qty;
        product.UpdatedAt = DateTime.UtcNow;

        _db.StockTransactions.Add(new StockTransaction
        {
            ProductId = product.Id,
            Type = direction == "in" ? StockTransactionType.AdjustmentIn : StockTransactionType.AdjustmentOut,
            Qty = dto.Qty,
            RefType = StockRefType.ManualAdjustment,
            Notes = dto.Notes ?? "Manual stock adjustment",
            BalanceAfter = product.StockQty
        });

        await _db.SaveChangesAsync();
        return Ok(ProductViewDto.FromEntity(product));
    }
}
