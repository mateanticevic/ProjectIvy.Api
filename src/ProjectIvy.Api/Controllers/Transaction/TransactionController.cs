using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using ProjectIvy.Business.Handlers.Account;
using ProjectIvy.Model.Binding.Transaction;
using ProjectIvy.Model.View;
using ProjectIvy.Model.View.Account;

namespace ProjectIvy.Api.Controllers.Transaction;

public class TransactionController : BaseController<TransactionController>
{
    private readonly IAccountHandler _accountHandler;

    public TransactionController(ILogger<TransactionController> logger, IAccountHandler accountHandler) : base(logger)
    {
        _accountHandler = accountHandler;
    }

    [HttpGet]
    public Task<PagedView<TransactionWithAccount>> Get([FromQuery] TransactionGetBinding binding)
        => _accountHandler.GetTransactions(binding);

    [HttpGet("{valueId}")]
    public Task<TransactionWithAccount> Get(string valueId)
        => _accountHandler.GetTransaction(valueId);

    [HttpPut("{transactionId}/link/{linkedTransactionId}")]
    public async Task<IActionResult> Link(string transactionId, string linkedTransactionId)
    {
        await _accountHandler.LinkTransaction(transactionId, linkedTransactionId);
        return NoContent();
    }

    [HttpDelete("{transactionId}/link")]
    public async Task<IActionResult> Unlink(string transactionId)
    {
        await _accountHandler.UnlinkTransaction(transactionId);
        return NoContent();
    }
}
