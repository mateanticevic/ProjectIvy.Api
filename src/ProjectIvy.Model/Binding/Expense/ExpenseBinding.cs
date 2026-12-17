namespace ProjectIvy.Model.Binding.Expense;

public class ExpenseBinding
{
    public decimal Amount { get; set; }

    public string CardId { get; set; }

    public string Comment { get; set; }

    public string CurrencyId { get; set; }

    public DateTime Date { get; set; }

    public DateTime? DatePaid { get; set; }

    public DateTime? ExactTime { get; set; }

    public string ExpenseTypeId { get; set; }

    public string ExternalId { get; set; }

    public string Id { get; set; }

    public string InstallmentRef { get; set; }

    public bool NeedsReview { get; set; }

    public decimal? ParentAmount { get; set; }

    public decimal? ParentCurrencyExchangeRate { get; set; }

    public string ParentCurrencyId { get; set; }

    public string PaymentTypeId { get; set; }

    public string PoiId { get; set; }

    /// <summary>
    /// Public transaction IDs. On update, null preserves existing links and an empty list clears them.
    /// </summary>
    public IEnumerable<string> TransactionIds { get; set; }

    public string VendorId { get; set; }

    public string VendorName { get; set; }
}
