using ProjectIvy.Data.Extensions.Entities;
using ProjectIvy.Model.Binding.Transaction;
using ProjectIvy.Model.Database.Main.Finance;

namespace ProjectIvy.Data.Test.Extensions;

public class TransactionTests
{
    [Fact]
    public void HasLinkedTransactionFiltersByLinkedTransactionIdWhenSpecified()
    {
        var linked = new Transaction { LinkedTransactionId = 42 };
        var unlinked = new Transaction();
        var transactions = new[] { linked, unlinked }.AsQueryable();

        Transaction[] Filter(bool? hasLinkedTransaction)
            => transactions.Where(new TransactionGetBinding { HasLinkedTransaction = hasLinkedTransaction }).ToArray();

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
        });

        Assert.Equal("Morning Coffee Shop", Assert.Single(matches).Description);
        Assert.Equal(4, transactions.Where(new TransactionGetBinding { Search = "" }).Count());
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
            }).Select(x => x.Amount).ToArray();

        Assert.Equal(new[] { -1.25m, 0m, 2.50m }, Filter());
        Assert.Equal(new[] { 0m, 2.50m }, Filter(min: 0m));
        Assert.Equal(new[] { -1.25m, 0m }, Filter(max: 0m));
        Assert.Equal(new[] { -1.25m }, Filter(-1.25m, -1.25m));
    }
}
