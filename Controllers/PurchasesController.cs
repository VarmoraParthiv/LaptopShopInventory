using LaptopShopInventory.Data;
using LaptopShopInventory.DTOs;
using LaptopShopInventory.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace LaptopShopInventory.Controllers;

[ApiController]
[Route("api/[controller]")]
public class PurchasesController : ControllerBase
{
    private readonly AppDbContext _db;
    private readonly IConfiguration _config;
    public PurchasesController(AppDbContext db, IConfiguration config)
    {
        _db = db;
        _config = config;
    }

    [HttpGet]
    public async Task<IActionResult> GetAll([FromQuery] DateTime? from, [FromQuery] DateTime? to, [FromQuery] int? supplierId)
    {
        var query = _db.Purchases.Include(p => p.Supplier).AsQueryable();
        if (from.HasValue) query = query.Where(p => p.PurchaseDate >= from.Value.Date);
        if (to.HasValue) query = query.Where(p => p.PurchaseDate < to.Value.Date.AddDays(1));
        if (supplierId.HasValue) query = query.Where(p => p.SupplierId == supplierId);

        var results = await query.OrderByDescending(p => p.PurchaseDate).Select(p => new
        {
            p.Id,
            p.PurchaseNo,
            SupplierName = p.Supplier!.Name,
            p.PurchaseDate,
            p.TotalAmount,
            p.PaymentStatus
        }).ToListAsync();

        return Ok(results);
    }

    [HttpGet("{id:int}")]
    public async Task<IActionResult> Get(int id)
    {
        var purchase = await _db.Purchases
            .Include(p => p.Supplier)
            .Include(p => p.Items).ThenInclude(i => i.Product)
            .FirstOrDefaultAsync(p => p.Id == id);

        return purchase is null ? NotFound() : Ok(purchase);
    }

    [HttpPost]
    public async Task<IActionResult> Create(PurchaseCreateDto dto)
    {
        if (dto.Items is null || dto.Items.Count == 0)
            return BadRequest(new { message = "Purchase must contain at least one item." });

        var supplier = await _db.Suppliers.FindAsync(dto.SupplierId);
        if (supplier is null) return BadRequest(new { message = "Supplier not found." });

        using var transaction = await _db.Database.BeginTransactionAsync();

        var purchase = new Purchase
        {
            SupplierId = dto.SupplierId,
            PurchaseDate = dto.PurchaseDate ?? DateTime.UtcNow,
            Discount = dto.Discount,
            Notes = dto.Notes,
            PurchaseNo = await NextNumberAsync("PUR", () => _db.Purchases.CountAsync())
        };

        decimal subTotal = 0, taxTotal = 0;

        foreach (var item in dto.Items)
        {
            var product = await _db.Products.FindAsync(item.ProductId);
            if (product is null)
                return BadRequest(new { message = $"Product id {item.ProductId} not found." });
            if (item.Qty <= 0)
                return BadRequest(new { message = "Item quantity must be greater than zero." });

            var lineTotal = item.Qty * item.UnitCost;
            subTotal += lineTotal;
            taxTotal += lineTotal * (product.TaxPercent / 100m);

            purchase.Items.Add(new PurchaseItem
            {
                ProductId = item.ProductId,
                Qty = item.Qty,
                UnitCost = item.UnitCost,
                LineTotal = lineTotal
            });

            // Increase stock immediately
            product.StockQty += item.Qty;
            // Keep purchase price current with latest cost
            product.PurchasePrice = item.UnitCost;
            product.UpdatedAt = DateTime.UtcNow;

            _db.StockTransactions.Add(new StockTransaction
            {
                ProductId = product.Id,
                Type = StockTransactionType.In,
                Qty = item.Qty,
                RefType = StockRefType.Purchase,
                RefNo = purchase.PurchaseNo,
                Notes = $"Purchase {purchase.PurchaseNo}",
                BalanceAfter = product.StockQty,
                UnitCost = item.UnitCost
            });
        }

        purchase.SubTotal = subTotal;
        purchase.TaxAmount = taxTotal;
        purchase.TotalAmount = subTotal + taxTotal - dto.Discount;

        _db.Purchases.Add(purchase);
        await _db.SaveChangesAsync();
        await transaction.CommitAsync();

        var created = await _db.Purchases
            .Include(p => p.Supplier)
            .Include(p => p.Items).ThenInclude(i => i.Product)
            .FirstAsync(p => p.Id == purchase.Id);

        return CreatedAtAction(nameof(Get), new { id = purchase.Id }, created);
    }

    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(int id, PurchaseCreateDto dto)
    {
        if (dto.Items is null || dto.Items.Count == 0)
            return BadRequest(new { message = "Purchase must contain at least one item." });

        var purchase = await _db.Purchases
            .Include(p => p.Items)
            .FirstOrDefaultAsync(p => p.Id == id);
        if (purchase is null) return NotFound();

        using var transaction = await _db.Database.BeginTransactionAsync();

        // Build dictionaries of old and new quantities per product
        var oldQty = purchase.Items.GroupBy(i => i.ProductId).ToDictionary(g => g.Key, g => g.Sum(i => i.Qty));
        var newQty = dto.Items.GroupBy(i => i.ProductId).ToDictionary(g => g.Key, g => g.Sum(i => i.Qty));

        // Update stock differences
        var productIds = new HashSet<int>(oldQty.Keys.Concat(newQty.Keys));
        foreach (var pid in productIds)
        {
            var oldQ = oldQty.ContainsKey(pid) ? oldQty[pid] : 0;
            var newQ = newQty.ContainsKey(pid) ? newQty[pid] : 0;
            var diff = newQ - oldQ;
            if (diff == 0) continue;

            var product = await _db.Products.FindAsync(pid);
            if (product is null) return BadRequest(new { message = $"Product id {pid} not found." });

            product.StockQty += diff;
            product.UpdatedAt = DateTime.UtcNow;

            _db.StockTransactions.Add(new StockTransaction
            {
                ProductId = product.Id,
                Type = diff > 0 ? StockTransactionType.In : StockTransactionType.Out,
                Qty = Math.Abs(diff),
                RefType = StockRefType.ManualAdjustment,
                RefNo = purchase.PurchaseNo,
                Notes = "Purchase edited",
                BalanceAfter = product.StockQty,
                UnitCost = dto.Items.FirstOrDefault(i => i.ProductId == pid)?.UnitCost ?? product.PurchasePrice
            });
        }

        // Remove old items and add new ones
        _db.RemoveRange(purchase.Items);
        purchase.Items.Clear();

        decimal subTotal = 0, taxTotal = 0;
        foreach (var item in dto.Items)
        {
            var product = await _db.Products.FindAsync(item.ProductId);
            if (product is null)
                return BadRequest(new { message = $"Product id {item.ProductId} not found." });

            var lineTotal = item.Qty * item.UnitCost;
            subTotal += lineTotal;
            taxTotal += lineTotal * (product.TaxPercent / 100m);

            purchase.Items.Add(new PurchaseItem
            {
                ProductId = item.ProductId,
                Qty = item.Qty,
                UnitCost = item.UnitCost,
                LineTotal = lineTotal
            });

            // update purchase price to latest
            product.PurchasePrice = item.UnitCost;
            product.UpdatedAt = DateTime.UtcNow;
        }

        purchase.SupplierId = dto.SupplierId;
        purchase.PurchaseDate = dto.PurchaseDate ?? purchase.PurchaseDate;
        purchase.Discount = dto.Discount;
        purchase.Notes = dto.Notes;
        purchase.SubTotal = subTotal;
        purchase.TaxAmount = taxTotal;
        purchase.TotalAmount = subTotal + taxTotal - dto.Discount;

        await _db.SaveChangesAsync();
        await transaction.CommitAsync();

        var updated = await _db.Purchases
            .Include(p => p.Supplier)
            .Include(p => p.Items).ThenInclude(i => i.Product)
            .FirstAsync(p => p.Id == purchase.Id);

        return Ok(updated);
    }

    private async Task<string> NextNumberAsync(string prefix, Func<Task<int>> countAsync)
    {
        var count = await countAsync();
        return $"{prefix}-{(count + 1):D6}";
    }
}
