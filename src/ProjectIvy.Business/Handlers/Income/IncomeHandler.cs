using System.Data;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using Dapper;
using Microsoft.EntityFrameworkCore;
using ProjectIvy.Business.Exceptions;
using ProjectIvy.Business.MapExtensions;
using ProjectIvy.Common.Extensions;
using ProjectIvy.Data.Databases.Main.Queries;
using ProjectIvy.Data.DbContexts;
using ProjectIvy.Data.Extensions;
using ProjectIvy.Data.Extensions.Entities;
using ProjectIvy.Data.Sql;
using ProjectIvy.Data.Sql.Main.Scripts;
using ProjectIvy.Model.Binding;
using ProjectIvy.Model.Binding.Income;
using ProjectIvy.Model.Database.Main.Finance;
using ProjectIvy.Model.View;
using View = ProjectIvy.Model.View.Income;

namespace ProjectIvy.Business.Handlers.Income;

public class IncomeHandler : Handler<IncomeHandler>, IIncomeHandler
{
    public IncomeHandler(IHandlerContext<IncomeHandler> context) : base(context)
    {
    }

    public async Task Add(IncomeBinding binding)
    {
        using var context = GetMainContext();
        var entity = await binding.ToEntity(context);
        entity.UserId = UserId;

        using var transaction = await context.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        var date = binding.Date.Date;
        var nextDate = date.AddDays(1);
        int number = await context.Incomes.WhereUser(UserId)
                                  .CountAsync(x => x.Date >= date && x.Date < nextDate) + 1;
        string prefix = date.ToString("yyyy-MM-dd-", CultureInfo.InvariantCulture);
        string valueId;
        do
        {
            valueId = prefix + number.ToString(CultureInfo.InvariantCulture);
            number++;
        }
        while (await context.Incomes.WhereUser(UserId).AnyAsync(x => x.ValueId == valueId));
        entity.ValueId = valueId;

        await context.Incomes.AddAsync(entity);
        await context.SaveChangesAsync();
        if (binding.TransactionIds is not null)
            await SaveTransactions(context, entity.Id, binding.TransactionIds);
        await transaction.CommitAsync();
    }

    public async Task<PagedView<View.Income>> Get(IncomeGetBinding binding)
    {
        using var context = GetMainContext();
        var result = await context.Incomes.WhereUser(UserId)
                                    .Include(x => x.Currency)
                                    .Include(x => x.IncomeSource)
                                    .Include(x => x.IncomeType)
                                    .Include(x => x.Salary)
                                        .ThenInclude(x => x.Company)
                                    .Include(x => x.Salary)
                                        .ThenInclude(x => x.Currency)
                                    .Include(x => x.Salary)
                                        .ThenInclude(x => x.SalaryFiles.Where(link => link.File.UserId == UserId))
                                            .ThenInclude(x => x.File)
                                                .ThenInclude(x => x.FileType)
                                    .Where(binding, context)
                                    .OrderBy(binding)
                                    .Select(x => new View.Income(x))
                                    .ToPagedViewAsync(binding);

        var incomeIds = result.Items.Select(x => x.Id).ToList();
        if (incomeIds.Count == 0)
            return result;

        var expenseLinks = context.ExpenseLinksForUser(UserId);
        var links = await context.IncomeTransactions
                                 .Where(x => x.IncomeId != null && x.TransactionId != null)
                                 .Where(x => x.Income.UserId == UserId && incomeIds.Contains(x.Income.ValueId))
                                 .Where(x => x.Transaction.Account.UserId == UserId)
                                 .Select(x => new
                                 {
                                     IncomeId = x.Income.ValueId,
                                     Transaction = new ProjectIvy.Model.View.Account.Transaction(x.Transaction,
                                         x.Transaction.LinkedTransaction != null ? x.Transaction.LinkedTransaction.ValueId : null,
                                         expenseLinks.Where(link => link.TransactionId == x.TransactionId)
                                                     .Select(link => link.Expense.ValueId).FirstOrDefault())
                                 })
                                 .ToListAsync();

        var transactions = links.ToLookup(x => x.IncomeId, x => x.Transaction);
        foreach (var income in result.Items)
            income.Transactions = transactions[income.Id];

        return result;
    }

    public async Task<int> GetCount(FilteredBinding binding)
    {
        using var db = GetMainContext();
        return await db.Incomes.WhereUser(UserId)
                               .Where(x => x.Date >= binding.From && x.Date <= binding.To)
                               .CountAsync();
    }

    public async Task<IEnumerable<View.IncomeSource>> GetSources()
    {
        using var context = GetMainContext();
        return await context.IncomeSources.WhereUser(UserId)
                                          .OrderBy(x => x.Name)
                                          .Select(x => new View.IncomeSource(x))
                                          .ToListAsync();
    }

    public async Task<decimal> GetSum(IncomeGetSumBinding binding)
    {
        using var context = GetMainContext();
        int targetCurrencyId = await context.GetCurrencyIdAsync(binding.TargetCurrencyId, UserId);

        var incomeIds = await context.Incomes.WhereUser(UserId)
                                       .Where(binding, context)
                                       .Select(x => x.Id)
                                       .ToListAsync();

        if (incomeIds.Count == 0)
            return 0;

        using var sql = GetSqlConnection();
        var parameters = new GetIncomeSumQuery()
        {
            IncomeIds = incomeIds,
            TargetCurrencyId = targetCurrencyId,
            UserId = UserId
        };

        return Math.Round(await sql.ExecuteScalarAsync<decimal>(SqlLoader.Load(SqlScripts.GetIncomeSum), parameters), 2);
    }

    public async Task<IEnumerable<KeyValuePair<DateTime, decimal>>> GetSumByMonthOfYear(IncomeGetSumBinding binding)
    {
        using var context = GetMainContext();
        var from = binding.From ?? (await context.Incomes.WhereUser(UserId).OrderBy(x => x.Date).FirstOrDefaultAsync()).Date;
        var to = binding.To ?? DateTime.Now;

        var periods = from.RangeMonthsClosed(to)
                          .Select(x => new FilteredBinding(x.from, x.to))
                          .ToList();

        var tasks = periods.Select(x => new KeyValuePair<FilteredBinding, Task<decimal>>(x, GetSum(binding.OverrideFromTo<IncomeGetSumBinding>(x.From, x.To)))).ToList();

        await Task.WhenAll(tasks.Select(x => x.Value));

        return tasks.Select(x => new KeyValuePair<DateTime, decimal>(new DateTime(x.Key.From.Value.Year, x.Key.From.Value.Month, 1), x.Value.Result));
    }

    public async Task<IEnumerable<KeyValuePair<int, decimal>>> GetSumByYear(IncomeGetSumBinding binding)
    {
        using var context = GetMainContext();
        int startYear = binding.From?.Year ?? (await context.Incomes.WhereUser(UserId).OrderBy(x => x.Date).FirstOrDefaultAsync()).Date.Year;
        int endYear = binding.To?.Year ?? DateTime.Now.Year;

        var years = Enumerable.Range(startYear, endYear - startYear + 1);

        var periods = years.Select(x => new FilteredBinding(new DateTime(x, 1, 1), new DateTime(x, 12, 31)));

        var tasks = periods.Select(x => new KeyValuePair<int, Task<decimal>>(x.From.Value.Year, GetSum(binding.OverrideFromTo<IncomeGetSumBinding>(x.From, x.To)))).ToList();

        await Task.WhenAll(tasks.Select(x => x.Value));

        return tasks.Select(x => new KeyValuePair<int, decimal>(x.Key, x.Value.Result));
    }

    public async Task<IEnumerable<View.IncomeType>> GetTypes()
    {
        using var context = GetMainContext();
        return await context.IncomeTypes.OrderBy(x => x.Name)
                                        .Select(x => new View.IncomeType(x))
                                        .ToListAsync();
    }

    public async Task Update(string valueId, IncomeBinding binding)
    {
        using var context = GetMainContext();
        using var transaction = await context.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        var entity = await context.Incomes.WhereUser(UserId)
                                  .SingleOrDefaultAsync(x => x.ValueId == valueId) ?? throw new ResourceNotFoundException();

        await binding.ToEntity(context, entity);
        await context.SaveChangesAsync();
        if (binding.TransactionIds is not null)
            await SaveTransactions(context, entity.Id, binding.TransactionIds);
        await transaction.CommitAsync();
    }

    private async Task SaveTransactions(MainContext context, int incomeId, IEnumerable<string> valueIds)
    {
        var distinctValueIds = valueIds.Distinct().ToArray();
        var transactionIds = await context.Transactions
            .Where(x => x.Account.UserId == UserId && EF.Parameter(distinctValueIds).Contains(x.ValueId))
            .Select(x => x.Id)
            .ToListAsync();

        if (transactionIds.Count != distinctValueIds.Length)
            throw new ResourceNotFoundException();

        var links = context.IncomeTransactions;
        await links.Where(x => x.IncomeId == incomeId).ExecuteDeleteAsync();

        links.AddRange(transactionIds.Select(transactionId => new IncomeTransaction
        {
            IncomeId = incomeId,
            TransactionId = transactionId
        }));
        await context.SaveChangesAsync();
    }
}
