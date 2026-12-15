using System.Data;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using ProjectIvy.Business.Exceptions;
using ProjectIvy.Business.Handlers.Expense;
using ProjectIvy.Business.MapExtensions;
using ProjectIvy.Data.DbContexts;
using ProjectIvy.Data.Extensions;
using ProjectIvy.Data.Extensions.Entities;
using ProjectIvy.Model.Binding.Account;
using ProjectIvy.Model.Binding.Transaction;
using ProjectIvy.Model.Database.Main.Finance;
using ProjectIvy.Model.View;
using View = ProjectIvy.Model.View.Account;

namespace ProjectIvy.Business.Handlers.Account;

public class AccountHandler : Handler<AccountHandler>, IAccountHandler
{
    public AccountHandler(IHandlerContext<AccountHandler> context, IMemoryCache memoryCache)
        : base(context, memoryCache, nameof(ExpenseHandler))
    {
    }

    public async Task<string> Create(AccountBinding binding)
    {
        using var context = GetMainContext();

        var entity = await binding.ToEntity(context);
        entity.UserId = UserId;
        entity.ValueId = (await context.Accounts.NextValueIdAsync(UserId)).ToString();

        await context.Accounts.AddAsync(entity);
        await context.SaveChangesAsync();

        return entity.ValueId;
    }

    public async Task CreateTransaction(string accountValueId, TransactionBinding binding)
    {
        using var context = GetMainContext();

        int accountId = (await context.Accounts.WhereUser(UserId)
                                        .GetIdAsync(accountValueId)).Value;
        var lastTransaction = await context.Transactions.Where(x => x.AccountId == accountId)
                                                        .OrderByDescending(x => x.Created)
                                                        .FirstOrDefaultAsync();

        var entity = new Transaction()
        {
            AccountId = accountId,
            Amount = binding.Amount,
            Balance = lastTransaction is not null ? (lastTransaction.Balance is null ? null : lastTransaction.Balance + binding.Amount) : 0,
            Created = binding.Created,
            Description = binding.Description
        };

        await context.Transactions.AddAsync(entity);
        await context.SaveChangesAsync();
    }

    public async Task<PagedView<View.Account>> Get(AccountGetBinding b)
    {
        using var context = GetMainContext();
        const int baseCurrencyId = 3;
        int defaultCurrencyId = (await context.Users.SingleOrDefaultAsync(x => x.Id == UserId))!.DefaultCurrencyId;

        var accountsQuery = context.Accounts.WhereUser(UserId)
                                     .Include(x => x.Bank)
                                     .Include(x => x.Currency)
                                     .Where(b)
                                     .Select(x => new
                                     {
                                         Account = x,
                                         Balance = x.Transactions.Sum(t => t.Amount),
                                         RateToBase = x.CurrencyId == baseCurrencyId ? (decimal?)1 : context.CurrencyRates
                                             .Where(r => r.FromCurrencyId == baseCurrencyId
                                                      && r.ToCurrencyId == x.CurrencyId)
                                             .OrderByDescending(r => r.Timestamp)
                                             .Select(r => (decimal?)r.Rate)
                                             .FirstOrDefault(),
                                         RateFromBase = defaultCurrencyId == baseCurrencyId ? (decimal?)1 : context.CurrencyRates
                                             .Where(r => r.FromCurrencyId == baseCurrencyId
                                                      && r.ToCurrencyId == defaultCurrencyId)
                                             .OrderByDescending(r => r.Timestamp)
                                             .Select(r => (decimal?)r.Rate)
                                             .FirstOrDefault()
                                     });

        var totalCount = await accountsQuery.CountAsync();
        var accounts = await accountsQuery
                                     .Skip(b.Page * b.PageSize)
                                     .Take(b.PageSize)
                                     .ToListAsync();

        var items = accounts.Select(x =>
        {
            var balance = x.Balance;
            decimal balanceInDefaultCurrency = x.RateToBase.HasValue && x.RateFromBase.HasValue
                    ? balance / x.RateToBase.Value * x.RateFromBase.Value
                    : 0;

            return new View.Account(x.Account)
            {
                Balance = balance,
                BalanceInDefaultCurrency = Math.Round(balanceInDefaultCurrency, 3)
            };
        }).ToList();

        return new PagedView<View.Account>
        {
            Items = items,
            Count = totalCount
        };
    }

    public async Task<decimal> GetNetWorth()
    {
        using var context = GetMainContext();
        int targetCurrencyId = await context.Users.Where(x => x.Id == UserId)
                                            .Select(x => x.DefaultCurrencyId)
                                            .SingleAsync();

        var accountBalances = await context.Accounts.WhereUser(UserId)
                                .Include(x => x.Transactions)
                                .Select(x => new
                                {
                                    x.CurrencyId,
                                    Balance = x.Transactions.Sum(x => x.Amount)
                                })
                                .ToListAsync();

        decimal total = 0;
        foreach (var x in accountBalances)
        {
            if (x.CurrencyId == targetCurrencyId)
            {
                total += x.Balance;
                continue;
            }

            decimal? rate = await context.CurrencyRates.Where(y => y.FromCurrencyId == x.CurrencyId
                                                        && y.ToCurrencyId == targetCurrencyId)
                                                .OrderByDescending(r => r.Timestamp)
                                                .Select(r => (decimal?)r.Rate)
                                                .FirstOrDefaultAsync();

            if (rate is null)
                continue;

            total += x.Balance * rate.Value;
        }

        return total;
    }

    public async Task<View.AccountOverview> GetOverview(string accountValueId)
    {
        using var context = GetMainContext();
        int accountId = (await context.Accounts.WhereUser(UserId)
                                        .GetIdAsync(accountValueId)).Value;
        decimal sumIn = await context.Transactions.Where(x => x.AccountId == accountId && x.Amount > 0)
                                                  .SumAsync(x => x.Amount);

        decimal sumOut = await context.Transactions.Where(x => x.AccountId == accountId && x.Amount < 0)
                                                   .SumAsync(x => x.Amount);

        return new View.AccountOverview()
        {
            SumIn = sumIn,
            SumOut = sumOut
        };
    }

    public async Task<View.TransactionWithAccount> GetTransaction(string valueId)
    {
        if (!Guid.TryParse(valueId, out var transactionId))
            throw new InvalidRequestException("Transaction ID must be a GUID.");

        using var context = GetMainContext();
        var id = transactionId.ToString();
        return await context.TransactionsForUser(UserId)
                            .Where(x => x.ValueId == id)
                            .SelectWithAccount(context.ExpenseLinksForUser(UserId))
                            .SingleOrDefaultAsync()
            ?? throw new ResourceNotFoundException();
    }

    public async Task<PagedView<View.TransactionWithAccount>> GetTransactions(TransactionGetBinding binding)
    {
        using var context = GetMainContext();

        var expenseLinks = context.ExpenseLinksForUser(UserId);
        return await context.TransactionsForUser(UserId)
                            .Where(binding, expenseLinks)
                            .OrderBy(binding.OrderAscending, x => x.Created)
                            .ThenBy(x => x.Id)
                            .SelectWithAccount(expenseLinks)
                            .ToPagedViewAsync(binding);
    }

    public async Task<PagedView<View.Transaction>> GetTransactions(string accountValueId, TransactionGetBinding binding)
    {
        using var context = GetMainContext();
        int accountId = (await context.Accounts.WhereUser(UserId)
                                        .GetIdAsync(accountValueId)).Value;

        var expenseLinks = context.ExpenseLinksForUser(UserId);
        return await context.Transactions.Where(x => x.AccountId == accountId)
                                         .Where(binding, expenseLinks)
                                         .OrderBy(binding.OrderAscending, x => x.Created)
                                         .ThenBy(x => x.Id)
                                         .Select(x => new View.Transaction(x,
                                             x.LinkedTransaction != null ? x.LinkedTransaction.ValueId : null,
                                             expenseLinks.Where(link => link.TransactionId == x.Id)
                                                         .Select(link => link.Expense.ValueId).FirstOrDefault()))
                                         .ToPagedViewAsync(binding);
    }

    public async Task LinkTransaction(string transactionId, string linkedTransactionId)
    {
        if (!Guid.TryParse(transactionId, out var firstValueId) || !Guid.TryParse(linkedTransactionId, out var secondValueId))
            throw new InvalidRequestException("Transaction IDs must be GUIDs.");

        if (firstValueId == secondValueId)
            throw new InvalidRequestException("A transaction cannot link to itself.");

        using var context = GetMainContext();
        using var link = await context.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        var firstId = firstValueId.ToString();
        var secondId = secondValueId.ToString();
        var pair = await context.Transactions
            .Where(x => x.Account.UserId == UserId && (x.ValueId == firstId || x.ValueId == secondId))
            .OrderBy(x => x.Id)
            .ToListAsync();

        if (pair.Count != 2)
            throw new ResourceNotFoundException();

        var first = pair[0];
        var second = pair[1];
        if ((first.LinkedTransactionId is not null && first.LinkedTransactionId != second.Id)
            || (second.LinkedTransactionId is not null && second.LinkedTransactionId != first.Id))
            throw new ResourceExistsException("Transaction link");

        first.LinkedTransactionId = second.Id;
        second.LinkedTransactionId = first.Id;
        await context.SaveChangesAsync();
        await link.CommitAsync();
        ClearCache();
    }

    public async Task UnlinkTransaction(string transactionId)
    {
        if (!Guid.TryParse(transactionId, out var valueId))
            throw new InvalidRequestException("Transaction ID must be a GUID.");

        using var context = GetMainContext();
        using var unlink = await context.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        var id = valueId.ToString();
        var transaction = await context.Transactions
            .Include(x => x.LinkedTransaction)
            .SingleOrDefaultAsync(x => x.ValueId == id && x.Account.UserId == UserId
                && (x.LinkedTransactionId == null || x.LinkedTransaction.Account.UserId == UserId))
            ?? throw new ResourceNotFoundException();

        if (transaction.LinkedTransactionId is null)
            return;

        if (transaction.LinkedTransaction.LinkedTransactionId == transaction.Id)
            transaction.LinkedTransaction.LinkedTransactionId = null;

        transaction.LinkedTransactionId = null;
        await context.SaveChangesAsync();
        await unlink.CommitAsync();
        ClearCache();
    }

    public async Task<View.TransactionLinkResult> LinkTransactions(string accountValueId)
    {
        using var context = GetMainContext();
        using var transaction = await context.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        var account = await context.Accounts.WhereUser(UserId)
            .Where(x => x.ValueId == accountValueId)
            .Select(x => new { x.Id, x.CurrencyId, x.DiscountPercentage })
            .SingleOrDefaultAsync() ?? throw new ResourceNotFoundException();

        var accountTransactions = context.Transactions.Where(x => x.AccountId == account.Id);
        var totalTransactionCount = await accountTransactions.CountAsync();
        var unlinked = accountTransactions.WhereUnlinked(context);
        var unlinkedCount = await unlinked.CountAsync();
        var debits = await unlinked.Where(x => x.Amount < 0).AsTracking().ToListAsync();
        var links = await MatchExpenses(context, account.CurrencyId, account.DiscountPercentage, debits);

        context.ExpenseTransactions.AddRange(links);
        await context.SaveChangesAsync();
        await transaction.CommitAsync();

        if (links.Count > 0)
            ClearCache();

        return new View.TransactionLinkResult(links.Count, unlinkedCount - links.Count, totalTransactionCount);
    }

    private IEnumerable<string> ParseCsvLine(string line, char separator = ',')
    {
        var sb = new StringBuilder();
        bool insideQuotes = false;

        for (int i = 0; i < line.Length; i++)
        {
            char c = line[i];

            if (c == '"')
                insideQuotes = !insideQuotes;
            else if (c == separator && !insideQuotes)
            {
                if (sb.Length == 0)
                    yield return string.Empty;
                else
                {
                    string field = sb.ToString();
                    sb.Clear();
                    yield return field;
                }

                if (line.Length == i + 1)
                    yield return string.Empty;
            }
            else
                sb.Append(c);
        }

        yield return sb.ToString();
    }

    public Task ProcessHacTransactions(string accountKey, string csv)
        => ImportTransactions(accountKey, csv, ReadHacTransactions);

    public Task ProcessOtpBankTransactions(string accountKey, string csv)
        => ImportTransactions(accountKey, csv, ReadOtpBankTransactions);

    public Task ProcessZabaBankTransactions(string accountKey, string csv)
        => ImportTransactions(accountKey, csv, ReadZabaBankTransactions);

    public Task ProcessRevolutTransactions(string accountKey, string csv)
        => ImportTransactions(accountKey, csv, ReadRevolutTransactions);

    private async Task ImportTransactions(string accountKey, string csv,
        Func<MainContext, int, string, Task<List<Transaction>>> readTransactions)
    {
        using var context = GetMainContext();
        using var import = await context.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        var account = await context.Accounts.WhereUser(UserId)
            .Where(x => x.ValueId == accountKey)
            .Select(x => new { x.Id, x.CurrencyId, x.DiscountPercentage })
            .SingleAsync();

        var transactions = await readTransactions(context, account.Id, csv);
        var links = await MatchExpenses(context, account.CurrencyId, account.DiscountPercentage, transactions);

        context.Transactions.AddRange(transactions);
        context.ExpenseTransactions.AddRange(links);
        await context.SaveChangesAsync();
        await import.CommitAsync();

        if (links.Count > 0)
            ClearCache();
    }

    private async Task<List<ExpenseTransaction>> MatchExpenses(MainContext context, int currencyId, decimal discountPercentage,
        List<Transaction> transactions)
    {
        var debitsByKey = transactions.Where(x => x.Amount < 0)
            .ToLookup(x => (
                Day: x.Created.Date,
                Amount: discountPercentage > 0m ? Math.Round(-x.Amount * (1m - discountPercentage), 2) : -x.Amount));
        if (debitsByKey.Count == 0)
            return [];

        var firstDay = debitsByKey.Min(x => x.Key.Day);
        var lastDayEnd = debitsByKey.Max(x => x.Key.Day).AddTicks(TimeSpan.TicksPerDay - 1);
        var expenses = await context.Expenses.WhereUser(UserId)
            .WhereUnlinked(currencyId, firstDay, lastDayEnd)
            .Select(x => new { x.Id, x.Date, x.CurrencyId, x.Amount, x.ParentCurrencyId, x.ParentAmount })
            .ToListAsync();

        var directKeys = expenses.Where(x => x.CurrencyId == currencyId)
            .Select(x => (x.Id, Key: (Day: x.Date.Date, x.Amount)));
        var parentKeys = expenses.Where(x => x.ParentCurrencyId == currencyId && x.ParentAmount.HasValue)
            .Select(x => (x.Id, Key: (Day: x.Date.Date, Amount: x.ParentAmount.Value)));
        var matchingKeys = directKeys.Union(parentKeys)
            .Where(x => debitsByKey.Contains(x.Key))
            .ToList();
        var keysByExpense = matchingKeys.ToLookup(x => x.Id, x => x.Key);

        return matchingKeys.GroupBy(x => x.Key)
            .Where(x => x.Count() == 1 && debitsByKey[x.Key].Count() == 1)
            .Select(x => x.Single())
            .Where(x => keysByExpense[x.Id].Count() == 1)
            .Select(x => new ExpenseTransaction { ExpenseId = x.Id, Transaction = debitsByKey[x.Key].Single() })
            .ToList();
    }

    private async Task<List<Transaction>> ReadHacTransactions(MainContext context, int accountId, string csv)
    {
        var transactions = new List<Transaction>();
        foreach (string item in csv.Split("\r\n").Skip(1).Reverse().Skip(1))
        {
            if (string.IsNullOrWhiteSpace(item))
                continue;

            string[] parts = ParseCsvLine(item, ';').ToArray();

            decimal amountIn = Convert.ToDecimal(parts[9].Replace(",", "."));
            decimal amountOut = Convert.ToDecimal(parts[10].Replace(",", "."));
            decimal balance = Convert.ToDecimal(parts[11].Replace(",", ".").Replace(" ", string.Empty));

            decimal amount = amountIn > 0 ? amountIn : amountOut * -1;

            string dateTimeFormat = "dd.MM.yyyy HH:mm:ss";

            var transaction = new Transaction()
            {
                AccountId = accountId,
                Amount = amount,
                Balance = balance,
                Created = amount < 0 ? DateTime.ParseExact(parts[4], dateTimeFormat, CultureInfo.InvariantCulture) : DateTime.ParseExact(parts[3], dateTimeFormat, CultureInfo.InvariantCulture)
            };

            if (amount < 0)
            {
                transaction.Completed = DateTime.ParseExact(parts[3], dateTimeFormat, CultureInfo.InvariantCulture);
                transaction.Description = $"{parts[1]} [{parts[7]}]";
            }

            if (await context.Transactions.AnyAsync(x => x.Created == transaction.Created
                                            && x.Amount == transaction.Amount
                                            && x.AccountId == accountId))
                continue;
            transactions.Add(transaction);
        }

        return transactions;
    }

    private async Task<List<Transaction>> ReadOtpBankTransactions(MainContext context, int accountId, string csv)
    {
        var transactions = new List<Transaction>();
        foreach (string item in csv.Split("\r\n").Skip(1))
        {
            if (string.IsNullOrWhiteSpace(item))
                continue;

            string[] parts = ParseCsvLine(item, ',').ToArray();

            string descritpion = parts[2];
            var dateTimeRe = new Regex("[0-9]{2}/[0-9]{2}/[0-9]{4} [0-9]{2}:[0-9]{2}");
            var match = dateTimeRe.Match(descritpion);

            decimal amount = Convert.ToDecimal(parts[3].Replace(",", string.Empty));
            if (amount == 0)
                continue;

            var transaction = new Transaction()
            {
                AccountId = accountId,
                Amount = amount,
                Description = descritpion,
                Created = match.Success ? DateTime.ParseExact(match.Value, "dd/MM/yyyy HH:mm", CultureInfo.InvariantCulture) : DateTime.ParseExact(parts[1], "dd.MM.yyyy", CultureInfo.InvariantCulture)
            };

            if (decimal.TryParse(parts[4].Replace(",", string.Empty), out decimal balance))
                transaction.Balance = balance;

            if (match.Success)
                transaction.Completed = DateTime.ParseExact(parts[1], "dd.MM.yyyy", CultureInfo.InvariantCulture);

            if (await context.Transactions.AnyAsync(x => x.Created == transaction.Created
                                            && x.Description == transaction.Description
                                            && x.AccountId == accountId))
                continue;
            transactions.Add(transaction);
        }

        return transactions;
    }

    private async Task<List<Transaction>> ReadZabaBankTransactions(MainContext context, int accountId, string csv)
    {
        var transactions = new List<Transaction>();
        // Columns: Datum, Referencija, Opis, Uplata, Isplata, Saldo, Valuta.
        foreach (string item in csv.Split('\n').Skip(1))
        {
            if (string.IsNullOrWhiteSpace(item))
                continue;

            string[] parts = ParseCsvLine(item.TrimEnd('\r'), ',').ToArray();
            decimal amount = decimal.Parse(parts[3], NumberStyles.Number, CultureInfo.InvariantCulture)
                           - decimal.Parse(parts[4], NumberStyles.Number, CultureInfo.InvariantCulture);
            if (amount == 0)
                continue;

            var transaction = new Transaction()
            {
                AccountId = accountId,
                Amount = amount,
                Description = parts[2],
                Created = DateTime.ParseExact(parts[0], "dd.MM.yyyy", CultureInfo.InvariantCulture),
                Balance = decimal.Parse(parts[5], NumberStyles.Number, CultureInfo.InvariantCulture)
            };

            if (transactions.Any(x => x.Created == transaction.Created
                                  && x.Description == transaction.Description
                                  && x.Amount == transaction.Amount))
                continue;

            if (await context.Transactions.AnyAsync(x => x.AccountId == accountId
                                                     && x.Created == transaction.Created
                                                     && x.Description == transaction.Description
                                                     && x.Amount == transaction.Amount))
                continue;

            transactions.Add(transaction);
        }

        return transactions;
    }

    private async Task<List<Transaction>> ReadRevolutTransactions(MainContext context, int accountId, string csv)
    {
        var transactions = new List<Transaction>();
        var existingTimestamps = await context.Transactions.Where(x => x.AccountId == accountId)
                                                           .Select(x => x.Created)
                                                           .ToListAsync();

        string[] lines = csv.Split('\n');
        char separator = lines[0].Contains(';') ? ';' : ',';

        foreach (string item in lines.Skip(1))
        {
            if (string.IsNullOrWhiteSpace(item))
                continue;

            string[] parts = ParseCsvLine(item.TrimEnd('\r'), separator).ToArray();
            if (!string.Equals(parts[8].Trim(), "COMPLETED", StringComparison.OrdinalIgnoreCase))
                continue;

            var transaction = new Transaction()
            {
                AccountId = accountId,
                Amount = decimal.Parse(parts[5], CultureInfo.InvariantCulture)
                       - decimal.Parse(parts[6], CultureInfo.InvariantCulture),
                Description = parts[4],
                Created = DateTime.Parse(parts[2], CultureInfo.InvariantCulture),
                Type = parts[0]
            };

            if (existingTimestamps.Contains(transaction.Created))
                continue;

            if (decimal.TryParse(parts[9], CultureInfo.InvariantCulture, out decimal balance))
                transaction.Balance = balance;

            if (DateTime.TryParse(parts[3], CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime completed))
                transaction.Completed = completed;

            transactions.Add(transaction);
        }

        return transactions;
    }

    public async Task Update(string accountValueId, AccountBinding binding)
    {
        using var context = GetMainContext();

        var entity = await context.Accounts.WhereUser(UserId)
                                           .SingleOrDefaultAsync(x => x.ValueId == accountValueId) ?? throw new ResourceNotFoundException();
        await binding.ToEntity(context, entity);
        await context.SaveChangesAsync();
    }
}
