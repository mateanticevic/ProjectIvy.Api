using Microsoft.EntityFrameworkCore;
using ProjectIvy.Data.DbContexts;
using ProjectIvy.Model.Database.Main.Finance;

namespace ProjectIvy.Data.Test.Extensions;

public class ExpenseTests
{
    [Fact]
    public void ExactTimeIsNullableWithMillisecondPrecision()
    {
        using var db = new MainContext("Server=localhost;Database=ModelOnly;Integrated Security=true");
        var property = db.Model.FindEntityType(typeof(Expense))!.FindProperty(nameof(Expense.ExactTime))!;

        Assert.True(property.IsNullable);
        Assert.Equal("datetime2(3)", property.GetColumnType());
    }
}
