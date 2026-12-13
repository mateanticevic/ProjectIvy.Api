using System.Linq;
using ProjectIvy.Data.DbContexts;
using ProjectIvy.Model.Binding.Transaction;
using ProjectIvy.Model.Database.Main.Finance;

namespace ProjectIvy.Data.Extensions.Entities;

public static class TransactionExtensions
{
    public static IQueryable<Transaction> Where(this IQueryable<Transaction> query, TransactionGetBinding binding)
        => query.WhereCreatedInclusive(binding)
                .WhereIf(binding.ExcludeId, x => !binding.ExcludeId.Contains(x.ValueId));

    public static IQueryable<ExpenseTransaction> ExpenseLinksForUser(this MainContext context, int userId)
        => context.ExpenseTransactions.Where(link => link.Expense.UserId == userId)
                                      .OrderBy(link => link.ExpenseId);

    public static IQueryable<Transaction> WhereUnlinked(this IQueryable<Transaction> query, MainContext context)
        => query.Where(x => !context.ExpenseTransactions.Any(link => link.TransactionId == x.Id)
            && !context.IncomeTransactions.Any(link => link.TransactionId == x.Id));
}
