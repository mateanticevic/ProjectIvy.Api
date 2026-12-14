using System.Linq;
using ProjectIvy.Data.DbContexts;
using ProjectIvy.Model.Binding.Transaction;
using ProjectIvy.Model.Database.Main.Finance;

namespace ProjectIvy.Data.Extensions.Entities;

public static class TransactionExtensions
{
    public static IQueryable<Transaction> Where(this IQueryable<Transaction> query, TransactionGetBinding binding,
        IQueryable<ExpenseTransaction> expenseLinks)
        => query.WhereCreatedInclusive(binding)
                .WhereIf(binding.AmountGreaterThanOrEqual.HasValue, x => x.Amount >= binding.AmountGreaterThanOrEqual)
                .WhereIf(binding.AmountLessThanOrEqual.HasValue, x => x.Amount <= binding.AmountLessThanOrEqual)
                .WhereIf(binding.ExcludeId, x => !binding.ExcludeId.Contains(x.ValueId))
                .WhereIf(binding.HasLinkedExpense.HasValue,
                    x => expenseLinks.Any(link => link.TransactionId == x.Id) == binding.HasLinkedExpense.Value)
                .WhereIf(binding.HasLinkedTransaction.HasValue, x => x.LinkedTransactionId.HasValue == binding.HasLinkedTransaction.Value)
                .WhereIf(!string.IsNullOrEmpty(binding.Search),
                    x => x.Description != null && x.Description.ToLower().Contains(binding.Search.ToLower()));

    public static IQueryable<ExpenseTransaction> ExpenseLinksForUser(this MainContext context, int userId)
        => context.ExpenseTransactions.Where(link => link.Expense.UserId == userId)
                                      .OrderBy(link => link.ExpenseId);

    public static IQueryable<Transaction> WhereUnlinked(this IQueryable<Transaction> query, MainContext context)
        => query.Where(x => !context.ExpenseTransactions.Any(link => link.TransactionId == x.Id)
            && !context.IncomeTransactions.Any(link => link.TransactionId == x.Id));
}
