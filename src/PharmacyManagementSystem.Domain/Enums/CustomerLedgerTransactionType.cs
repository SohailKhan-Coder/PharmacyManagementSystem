namespace PharmacyManagementSystem.Domain.Enums;

public enum CustomerLedgerTransactionType
{
    OpeningBalance = 0,
    CreditSale = 1,
    SalePayment = 2,
    CustomerPayment = 3,
    SalesReturn = 4,
    Refund = 5,
    Adjustment = 6
}
