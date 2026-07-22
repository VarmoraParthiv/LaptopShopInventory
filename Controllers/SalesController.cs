using LaptopShopInventory.Data;
using LaptopShopInventory.DTOs;
using LaptopShopInventory.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace LaptopShopInventory.Controllers;

[ApiController]
[Route("api/[controller]")]
public class SalesController : ControllerBase
{
    private readonly AppDbContext _db;
    public SalesController(AppDbContext db) => _db = db;

    [HttpGet]
    public async Task<IActionResult> GetAll([FromQuery] DateTime? from, [FromQuery] DateTime? to, [FromQuery] int? customerId)
    {
        var query = _db.Sales.Include(s => s.Customer).AsQueryable();
        if (from.HasValue) query = query.Where(s => s.SaleDate >= from.Value.Date);
        if (to.HasValue) query = query.Where(s => s.SaleDate < to.Value.Date.AddDays(1));
        if (customerId.HasValue) query = query.Where(s => s.CustomerId == customerId);

        var results = await query.OrderByDescending(s => s.SaleDate).Select(s => new
        {
            s.Id,
            s.InvoiceNo,
            CustomerName = s.Customer != null ? s.Customer.Name : "Walk-in",
            s.SaleDate,
            s.TotalAmount,
            s.PaymentMethod,
            s.PaymentStatus
        }).ToListAsync();

        return Ok(results);
    }

    [HttpGet("{id:int}")]
    public async Task<IActionResult> Get(int id)
    {
        var sale = await _db.Sales
            .Include(s => s.Customer)
            .Include(s => s.Items).ThenInclude(i => i.Product)
            .FirstOrDefaultAsync(s => s.Id == id);

        return sale is null ? NotFound() : Ok(sale);
    }

    [HttpPost]
    public async Task<IActionResult> Create(SaleCreateDto dto)
    {
        if (dto.Items is null || dto.Items.Count == 0)
            return BadRequest(new { message = "Sale must contain at least one item." });

        using var transaction = await _db.Database.BeginTransactionAsync();

        var sale = new Sale
        {
            CustomerId = dto.CustomerId,
            SaleDate = dto.SaleDate ?? DateTime.UtcNow,
            Discount = dto.Discount,
            PaymentMethod = (PaymentMethod)dto.PaymentMethod,
            Notes = dto.Notes,
            InvoiceNo = await NextInvoiceNoAsync()
        };

        decimal subTotal = 0, taxTotal = 0;

        // First pass: validate stock availability for every line before touching anything
        var productsById = new Dictionary<int, Product>();
        foreach (var item in dto.Items)
        {
            if (item.Qty <= 0)
                return BadRequest(new { message = "Item quantity must be greater than zero." });

            var product = await _db.Products.FindAsync(item.ProductId);
            if (product is null)
                return BadRequest(new { message = $"Product id {item.ProductId} not found." });
            if (!product.IsActive)
                return BadRequest(new { message = $"Product '{product.Name}' is inactive." });
            if (product.StockQty < item.Qty)
                return BadRequest(new { message = $"Insufficient stock for '{product.Name}'. Available: {product.StockQty}, requested: {item.Qty}." });

            productsById[item.ProductId] = product;
        }

        foreach (var item in dto.Items)
        {
            var product = productsById[item.ProductId];
            var unitPrice = item.UnitPrice ?? product.SalePrice;
            var lineTotal = item.Qty * unitPrice;

            subTotal += lineTotal;
            taxTotal += lineTotal * (product.TaxPercent / 100m);

            sale.Items.Add(new SaleItem
            {
                ProductId = product.Id,
                Qty = item.Qty,
                UnitPrice = unitPrice,
                TaxPercent = product.TaxPercent,
                LineTotal = lineTotal
            });

            product.StockQty -= item.Qty;
            product.UpdatedAt = DateTime.UtcNow;

            _db.StockTransactions.Add(new StockTransaction
            {
                ProductId = product.Id,
                Type = StockTransactionType.Out,
                Qty = item.Qty,
                RefType = StockRefType.Sale,
                RefNo = sale.InvoiceNo,
                Notes = $"Sale {sale.InvoiceNo}",
                BalanceAfter = product.StockQty,
                UnitCost = product.PurchasePrice
            });
        }

        sale.SubTotal = subTotal;
        sale.TaxAmount = taxTotal;
        sale.TotalAmount = subTotal + taxTotal - dto.Discount;
        sale.PaymentStatus = dto.PaymentMethod == (int)PaymentMethod.Credit
            ? PaymentStatus.Unpaid
            : PaymentStatus.Paid;

        _db.Sales.Add(sale);
        await _db.SaveChangesAsync();
        await transaction.CommitAsync();

        var created = await _db.Sales
            .Include(s => s.Customer)
            .Include(s => s.Items).ThenInclude(i => i.Product)
            .FirstAsync(s => s.Id == sale.Id);

        return CreatedAtAction(nameof(Get), new { id = sale.Id }, created);
    }

    private async Task<string> NextInvoiceNoAsync()
    {
        var count = await _db.Sales.CountAsync();
        return $"INV-{(count + 1):D6}";
    }
}
