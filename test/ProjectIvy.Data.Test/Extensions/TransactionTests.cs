using Microsoft.EntityFrameworkCore;
using ProjectIvy.Data.DbContexts;
using ProjectIvy.Data.Extensions.Entities;
using ProjectIvy.Model.Binding.Transaction;
using ProjectIvy.Model.Database.Main.Finance;

namespace ProjectIvy.Data.Test.Extensions;

public class TransactionTests
{
    private static readonly IQueryable<ExpenseTransaction> NoExpenseLinks = Array.Empty<ExpenseTransaction>().AsQueryable();

    [Fact]
    public void SingleTransactionFiltersByOwnerAndValueIdInSql()
    {
        using var db = new MainContext("Server=localhost;Database=ModelOnly;Integrated Security=true");
        var id = Guid.NewGuid().ToString();

        var sql = db.TransactionsForUser(2)
                    .Where(x => x.ValueId == id)
                    .SelectWithAccount(db.ExpenseLinksForUser(2))
                    .ToQueryString();

        Assert.Contains("[a].[UserId] = @", sql);
        Assert.Contains("[t].[ValueId] =", sql);
        Assert.Contains("[Finance].[ExpenseTransaction]", sql);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void HasLinkedExpenseChecksExpenseOwnershipInSql(bool hasLinkedExpense)
    {
        using var db = new MainContext("Server=localhost;Database=ModelOnly;Integrated Security=true");
        var binding = new TransactionGetBinding { HasLinkedExpense = hasLinkedExpense };

        var sql = db.Transactions.Where(binding, db.ExpenseLinksForUser(2)).ToQueryString();

        Assert.Contains("EXISTS", sql);
        Assert.Contains("[Finance].[ExpenseTransaction]", sql);
        Assert.Contains("[UserId]", sql);
    }

    [Fact]
    public void HasLinkedExpenseFiltersIndependentlyOfLinkedTransaction()
    {
        var linked = new Transaction { Id = 1 };
        var unlinked = new Transaction { Id = 2, LinkedTransactionId = 3 };
        var transactions = new[] { linked, unlinked }.AsQueryable();
        var links = new[]
        {
            new ExpenseTransaction { TransactionId = 1, ExpenseId = 10 },
            new ExpenseTransaction { TransactionId = 1, ExpenseId = 11 }
        }.AsQueryable();

        Transaction[] Filter(bool? hasLinkedExpense, bool? hasLinkedTransaction = null)
            => transactions.Where(new TransactionGetBinding
            {
                HasLinkedExpense = hasLinkedExpense,
                HasLinkedTransaction = hasLinkedTransaction
            }, links).ToArray();

        Assert.Equal(new[] { linked, unlinked }, Filter(null));
        Assert.Same(linked, Assert.Single(Filter(true)));
        Assert.Same(unlinked, Assert.Single(Filter(false)));
        Assert.Empty(Filter(true, true));
    }

    [Fact]
    public void HasLinkedTransactionFiltersByLinkedTransactionIdWhenSpecified()
    {
        var linked = new Transaction { LinkedTransactionId = 42 };
        var unlinked = new Transaction();
        var transactions = new[] { linked, unlinked }.AsQueryable();

        Transaction[] Filter(bool? hasLinkedTransaction)
            => transactions.Where(new TransactionGetBinding { HasLinkedTransaction = hasLinkedTransaction }, NoExpenseLinks).ToArray();

        Assert.Equal(new[] { linked, unlinked }, Filter(null));
        Assert.Same(linked, Assert.Single(Filter(true)));
        Assert.Same(unlinked, Assert.Single(Filter(false)));
    }

    [Fact]
    public void SearchMatchesDescriptionSubstringIgnoringCaseAndRespectsAmountBounds()
    {
        var transactions = new[]
        {
            new Transaction { Description = "Morning Coffee Shop", Amount = 3m },
            new Transaction { Description = "Coffee beans", Amount = 12m },
            new Transaction { Description = "Tea", Amount = 2m },
            new Transaction { Amount = 1m }
        }.AsQueryable();

        var matches = transactions.Where(new TransactionGetBinding
        {
            Search = "oFFe",
            AmountLessThanOrEqual = 3m
        }, NoExpenseLinks);

        Assert.Equal("Morning Coffee Shop", Assert.Single(matches).Description);
        Assert.Equal(4, transactions.Where(new TransactionGetBinding { Search = "" }, NoExpenseLinks).Count());
    }

    [Fact]
    public void AmountBoundsAreOptionalAndInclusive()
    {
        var transactions = new[] { -1.25m, 0m, 2.50m }
            .Select(amount => new Transaction { Amount = amount }).AsQueryable();

        decimal[] Filter(decimal? min = null, decimal? max = null)
            => transactions.Where(new TransactionGetBinding
            {
                AmountGreaterThanOrEqual = min,
                AmountLessThanOrEqual = max
            }, NoExpenseLinks).Select(x => x.Amount).ToArray();

        Assert.Equal(new[] { -1.25m, 0m, 2.50m }, Filter());
        Assert.Equal(new[] { 0m, 2.50m }, Filter(min: 0m));
        Assert.Equal(new[] { -1.25m, 0m }, Filter(max: 0m));
        Assert.Equal(new[] { -1.25m }, Filter(-1.25m, -1.25m));
    }
}
