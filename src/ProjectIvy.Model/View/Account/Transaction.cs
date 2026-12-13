namespace ProjectIvy.Model.View.Account;

public class Transaction(Database.Main.Finance.Transaction t, string linkedTransactionId, string linkedExpenseId)
{
    public decimal Amount { get; set; } = t.Amount;

    public DateTime Created { get; set; } = t.Created;

    public string Description { get; set; } = t.Description;

    public string Id { get; set; } = t.ValueId;

    public string LinkedExpenseId { get; set; } = linkedExpenseId;

    public string LinkedTransactionId { get; set; } = linkedTransactionId;
}
