using Microsoft.EntityFrameworkCore;
using ProjectIvy.Data.DbContexts;
using ProjectIvy.Data.Extensions.Entities;
using ProjectIvy.Model.Binding.Expense;

namespace ProjectIvy.Data.Test.Extensions;

public class ExpenseFilterTests
{
    [Fact]
    public void LargeExternalIdFilterUsesOneJsonParameter()
    {
        using var db = new MainContext("Server=localhost;Database=ModelOnly;Integrated Security=true");
        var binding = new ExpenseGetBinding
        {
            ExternalId = Enumerable.Range(0, 2201).Select(i => $"external-{i}")
        };

        var sql = db.Expenses.Where(binding, db).ToQueryString();

        Assert.Contains("OPENJSON", sql);
        Assert.Contains("[ExternalId]", sql);
        Assert.Single(sql.Split('\n').Where(line => line.StartsWith("DECLARE ", StringComparison.Ordinal)));
    }
}
