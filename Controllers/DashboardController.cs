using LaptopShopInventory.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace LaptopShopInventory.Controllers;

[ApiController]
[Route("api/[controller]")]
public class DashboardController : ControllerBase
{
    private readonly AppDbContext _db;
    public DashboardController(AppDbContext db) => _db = db;

    [HttpGet("summary")]
    public async Task<IActionResult> Summary()
    {
        // Use local time to match typical database DateTime storage
        var today = DateTime.Now.Date;
        var monthStart = new DateTime(today.Year, today.Month, 1);

        var totalProducts = await _db.Products.CountAsync(p => p.IsActive);
        var products = await _db.Products.Where(p => p.IsActive).ToListAsync();
        var lowStockCount = products.Count(p => p.IsLowStock);
        var stockValue = products.Sum(p => p.StockQty * p.PurchasePrice);

        // Materialize small result sets then aggregate in memory to avoid EF translation issues
        var todaySalesList = await _db.Sales.Where(s => s.SaleDate >= today).ToListAsync();
        var todaySales = todaySalesList.Sum(s => s.TotalAmount);
        var todaySalesCount = todaySalesList.Count;

        var monthSalesList = await _db.Sales.Where(s => s.SaleDate >= monthStart).ToListAsync();
        var monthSales = monthSalesList.Sum(s => s.TotalAmount);

        var monthPurchasesList = await _db.Purchases.Where(p => p.PurchaseDate >= monthStart).ToListAsync();
        var monthPurchases = monthPurchasesList.Sum(p => p.TotalAmount);

        // Materialize sale items for the month and aggregate in memory to avoid complex SQL translation
        var saleItemsForMonth = await _db.SaleItems
            .Include(si => si.Product)
            .Where(si => si.Sale != null && si.Sale.SaleDate >= monthStart)
            .ToListAsync();

        var topProducts = saleItemsForMonth
            .GroupBy(si => new { si.ProductId, Name = si.Product?.Name ?? "Unknown" })
            .Select(g => new
            {
                g.Key.Name,
                QtySold = g.Sum(x => x.Qty),
                Revenue = g.Sum(x => x.LineTotal)
            })
            .OrderByDescending(x => x.QtySold)
            .Take(5)
            .ToList();

        return Ok(new
        {
            totalProducts,
            lowStockCount,
            stockValue,
            todaySales,
            todaySalesCount,
            monthSales,
            monthPurchases,
            topProducts
        });
    }

    [HttpGet("sales-report")]
    public async Task<IActionResult> SalesReport([FromQuery] DateTime from, [FromQuery] DateTime to)
    {
        var sales = await _db.Sales
            .Include(s => s.Customer)
            .Where(s => s.SaleDate >= from.Date && s.SaleDate < to.Date.AddDays(1))
            .OrderBy(s => s.SaleDate)
            .Select(s => new
            {
                s.Id,
                s.InvoiceNo,
                CustomerName = s.Customer != null ? s.Customer.Name : "Walk-in",
                s.SaleDate,
                s.SubTotal,
                s.TaxAmount,
                s.Discount,
                s.TotalAmount,
                s.PaymentMethod,
                s.PaymentStatus
            })
            .ToListAsync();

        return Ok(new
        {
            from,
            to,
            count = sales.Count,
            totalRevenue = sales.Sum(s => s.TotalAmount),
            sales
        });
    }

    [HttpGet("purchase-report")]
    public async Task<IActionResult> PurchaseReport([FromQuery] DateTime from, [FromQuery] DateTime to)
    {
        var purchases = await _db.Purchases
            .Include(p => p.Supplier)
            .Where(p => p.PurchaseDate >= from.Date && p.PurchaseDate < to.Date.AddDays(1))
            .OrderBy(p => p.PurchaseDate)
            .Select(p => new
            {
                p.Id,
                p.PurchaseNo,
                SupplierName = p.Supplier!.Name,
                p.PurchaseDate,
                p.SubTotal,
                p.TaxAmount,
                p.Discount,
                p.TotalAmount,
                p.PaymentStatus
            })
            .ToListAsync();

        return Ok(new
        {
            from,
            to,
            count = purchases.Count,
            totalCost = purchases.Sum(p => p.TotalAmount),
            purchases
        });
    }
}
