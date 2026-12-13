using Finance = ProjectIvy.Model.Database.Main.Finance;

namespace ProjectIvy.Model.View.Account;

public class TransactionWithAccount(Finance.Transaction transaction, string linkedExpenseId)
    : Transaction(transaction, transaction.LinkedTransaction?.ValueId, linkedExpenseId)
{
    public TransactionAccount Account { get; } = new(transaction.Account);
}
