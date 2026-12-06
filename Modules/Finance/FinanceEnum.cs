namespace NarrpratyApi.Modules.Finance;

public enum PaymentStatus
{
    Pending = 0,
    Paid = 1,
    Overdue = 2,
    Cancelled = 3,
    Refunded = 4
}

public enum PaymentMethod
{
    AchTransfer = 0,
    CreditCard = 1,
    DebitCard = 2,
    BankTransfer = 3,
    Cash = 4,
    Check = 5,
    Other = 6
}

public enum ExpenseCategory
{
    Maintenance = 0,
    Utilities = 1,
    Insurance = 2,
    PropertyTax = 3,
    ManagementFee = 4,
    Mortgage = 5,
    Repairs = 6,
    Other = 7
}
