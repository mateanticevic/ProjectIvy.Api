using System.Threading.Tasks;
using ProjectIvy.Model.Binding.Account;
using ProjectIvy.Model.Binding.Transaction;
using ProjectIvy.Model.View;
using View = ProjectIvy.Model.View.Account;

namespace ProjectIvy.Business.Handlers.Account;

public interface IAccountHandler
{
    Task<string> Create(AccountBinding binding);

    Task CreateTransaction(string accountValueId, TransactionBinding binding);

    Task<PagedView<View.Account>> Get(AccountGetBinding b);

    Task<decimal> GetNetWorth();

    Task<View.AccountOverview> GetOverview(string accountValueId);

    Task<View.TransactionWithAccount> GetTransaction(string valueId);

    Task<PagedView<View.TransactionWithAccount>> GetTransactions(TransactionGetBinding binding);

    Task<PagedView<View.Transaction>> GetTransactions(string accountValueId, TransactionGetBinding binding);

    Task LinkTransaction(string transactionId, string linkedTransactionId);

    Task UnlinkTransaction(string transactionId);

    Task<View.TransactionLinkResult> LinkTransactions(string accountValueId);

    Task ProcessHacTransactions(string accountKey, string csv);

    Task ProcessOtpBankTransactions(string accountKey, string csv);

    Task ProcessZabaBankTransactions(string accountKey, string csv);

    Task ProcessRevolutTransactions(string accountKey, string csv);

    Task Update(string accountValueId, AccountBinding binding);
}
