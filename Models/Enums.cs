namespace LaptopShopInventory.Models;

public enum StockTransactionType
{
    In = 0,
    Out = 1,
    AdjustmentIn = 2,
    AdjustmentOut = 3
}

public enum StockRefType
{
    Purchase = 0,
    Sale = 1,
    ManualAdjustment = 2,
    SaleReturn = 3,
    PurchaseReturn = 4
}

public enum PaymentMethod
{
    Cash = 0,
    Card = 1,
    UPI = 2,
    BankTransfer = 3,
    Credit = 4
}

public enum PaymentStatus
{
    Paid = 0,
    PartiallyPaid = 1,
    Unpaid = 2
}
