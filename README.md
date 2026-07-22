# Laptop Shop Inventory — .NET Core Inventory & Billing System

A complete, ready-to-run inventory management system for a laptop/electronics
shop: **ASP.NET Core 8 Web API** backend + a built-in **HTML/JS admin web app**
(no separate frontend build step — it's served straight from the same project).

## What it covers

- **Products** — full catalog (brand, model, SKU, category, purchase/sale price, GST%, reorder level)
- **Stock In / Stock Out** — automatic via Purchases and Sales, plus manual adjustment (damage, correction, returns)
- **Purchases** — multi-line purchase entry from a supplier → stock increases automatically
- **Sales / Billing** — POS-style cart → stock decreases automatically, generates an invoice
- **Invoice printing** — clean printable invoice page (`invoice.html`) with a Print/Save-as-PDF button
- **Stock Ledger** — full audit trail of every single stock movement (in, out, adjustments) with running balance
- **Reports** — sales & purchase reports for any date range
- **Dashboard** — KPIs: active products, low stock count, today's sales, stock value, top-selling products
- **Master data** — Suppliers, Customers, Categories management

## Tech stack

| Layer | Technology |
|---|---|
| API | ASP.NET Core 8 Web API (C#) |
| Database | SQLite (file-based — zero setup, `laptopshop.db` is created automatically) |
| ORM | Entity Framework Core 8 |
| API docs | Swagger / OpenAPI at `/swagger` |
| Frontend | Static HTML + Bootstrap 5 + vanilla JS (in `wwwroot/`) — served by the same API project |

## Prerequisites

Install the **.NET 8 SDK**: https://dotnet.microsoft.com/download/dotnet/8.0

## Run it

```bash
cd LaptopShopInventory
dotnet restore
dotnet run
```

Then open the URL shown in the console (typically `http://localhost:5000` or
`https://localhost:5001`). The web app loads at `/`, and Swagger API docs at `/swagger`.

The SQLite database (`laptopshop.db`) and demo seed data (a few sample
categories/products/a supplier/a customer) are created automatically the
first time you run the app — no migrations to run manually.

## Project structure

```
LaptopShopInventory/
├── Program.cs                 # App startup, EF Core, Swagger, static files
├── appsettings.json           # Connection string & shop settings
├── Models/                    # EF Core entities (Product, Purchase, Sale, StockTransaction, ...)
├── DTOs/                      # Request/response shapes for the API
├── Data/
│   ├── AppDbContext.cs        # EF Core DbContext + relationships
│   └── DbSeeder.cs            # First-run demo data
├── Controllers/
│   ├── ProductsController.cs      # Catalog CRUD + manual stock adjustment
│   ├── PurchasesController.cs     # Purchases → stock in
│   ├── SalesController.cs         # Sales/billing → stock out + invoice
│   ├── StockController.cs         # Stock movement ledger
│   ├── DashboardController.cs     # KPIs + sales/purchase reports
│   └── MasterDataControllers.cs   # Categories, Suppliers, Customers
└── wwwroot/                   # The web application (HTML/CSS/JS)
    ├── index.html              # Dashboard
    ├── products.html           # Product catalog + stock adjust
    ├── purchases.html          # Purchase entry (stock in)
    ├── sales.html              # Billing / POS cart (stock out)
    ├── invoice.html            # Printable invoice
    ├── stock-ledger.html       # Full stock movement audit trail
    ├── reports.html            # Date-range sales/purchase reports
    └── master-data.html        # Suppliers / Customers / Categories
```

## Key design decisions

- **Every stock change is logged.** Purchases, sales, and manual adjustments
  all write to `StockTransaction` — a full, queryable audit trail with a
  running balance, so `StockQty` on `Product` is never the *only* source of truth.
- **Stock is validated before it's touched.** A sale checks availability for
  every line item before deducting anything, so a partial/inconsistent sale
  can't happen.
- **SQLite + `EnsureCreated`** was chosen over full EF migrations to keep
  first-run setup to a single `dotnet run` — no `dotnet ef database update`
  step required. If you outgrow SQLite (multi-user, remote DB), swap the
  connection string and `UseSqlite(...)` → `UseSqlServer(...)` in `Program.cs`
  and switch to proper EF Core migrations.
- **Soft deletes** on Product/Supplier/Customer (`IsActive` flag) so historical
  purchases/sales/invoices never lose their references.

## Extending it

- Add authentication (ASP.NET Core Identity or JWT) before deploying this
  beyond your local network — there is currently no login.
- Add a PDF invoice export (e.g. QuestPDF) if you need emailed invoices
  instead of browser print-to-PDF.
- Swap SQLite → SQL Server/PostgreSQL for multi-device / networked use across
  the shop counter and back office.
