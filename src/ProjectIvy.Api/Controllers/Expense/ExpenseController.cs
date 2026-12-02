using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using ProjectIvy.Api.Constants;
using ProjectIvy.Business.Handlers.Expense;
using ProjectIvy.Model.Binding.Expense;
using ProjectIvy.Model.Binding.File;
using ProjectIvy.Model.View;
using View = ProjectIvy.Model.View.Expense;

namespace ProjectIvy.Api.Controllers.Expense;

[Authorize(ApiScopes.ExpenseUser)]
public class ExpenseController : BaseController<ExpenseController>
{
    private readonly IExpenseHandler _expenseHandler;

    public ExpenseController(ILogger<ExpenseController> logger, IExpenseHandler expenseHandler) : base(logger)
    {
        _expenseHandler = expenseHandler;
    }

    [HttpDelete("{valueId}")]
    public async Task Delete(string valueId)
        => await _expenseHandler.Delete(valueId);

    [HttpGet("{expenseId}")]
    public async Task<View.Expense> Get(string expenseId)
        => await _expenseHandler.Get(expenseId);

    [HttpGet]
    public async Task<PagedView<View.Expense>> Get(ExpenseGetBinding binding)
        => await _expenseHandler.Get(binding);

    [HttpPost("Search")]
    public async Task<ActionResult<PagedView<View.Expense>>> Search([FromBody] ExpenseGetBinding binding)
    {
        if (!ModelState.IsValid || binding == null)
            return BadRequest(ModelState);

        return await _expenseHandler.Get(binding);
    }

    [HttpGet("Count")]
    public async Task<int> GetCount([FromQuery] ExpenseGetBinding binding)
        => await _expenseHandler.Count(binding);

    [HttpGet("Count/ByDay")]
    public async Task<IEnumerable<KeyValuePair<string, int>>> GetCountByDay([FromQuery] ExpenseGetBinding binding)
        => await _expenseHandler.CountByDay(binding);

    [HttpGet("Count/ByDayOfWeek")]
    public async Task<IEnumerable<KeyValuePair<int, int>>> GetCountByDayOfWekk([FromQuery] ExpenseGetBinding binding)
        => await _expenseHandler.CountByDayOfWeek(binding);

    [HttpGet("Count/ByMonth")]
    public async Task<IActionResult> GetCountByMonth([FromQuery] ExpenseGetBinding binding)
        => Ok(await _expenseHandler.CountByMonth(binding));

    [HttpGet("Count/ByMonthOfYear")]
    public async Task<IEnumerable<KeyValuePair<string, int>>> GetCountByMonthOfYear([FromQuery] ExpenseGetBinding binding)
        => await _expenseHandler.CountByMonthOfYear(binding);

    [HttpGet("Count/ByType")]
    public async Task<PagedView<KeyValuePair<Model.View.ExpenseType.ExpenseType, int>>> GetCountByType([FromQuery] ExpenseGetBinding binding)
        => await _expenseHandler.CountByType(binding);

    [HttpGet("Count/ByVendor")]
    public async Task<PagedView<KeyValuePair<Model.View.Vendor.Vendor, int>>> GetCountByVendor([FromQuery] ExpenseGetBinding binding)
        => await _expenseHandler.CountByVendor(binding);

    [HttpGet("Count/ByYear")]
    public async Task<IEnumerable<KeyValuePair<int, int>>> GetCountByYear([FromQuery] ExpenseGetBinding binding)
        => await _expenseHandler.CountByYear(binding);

    [HttpGet("{expenseId}/File")]
    public async Task<IEnumerable<View.ExpenseFile>> GetFiles(string expenseId) =>
        await _expenseHandler.GetFiles(expenseId);

    [HttpGet("Sum/ByType")]
    public async Task<IEnumerable<KeyValuePair<string, decimal>>> GetGroupedByTypeSum([FromQuery] ExpenseSumGetBinding binding)
        => await _expenseHandler.SumByType(binding);

    [HttpGet("Sum")]
    public async Task<decimal> GetSum([FromQuery] ExpenseSumGetBinding binding) =>
        await _expenseHandler.SumAmount(binding);

    [HttpGet("Sum/ByCurrency")]
    public async Task<IEnumerable<KeyValuePair<Model.View.Currency.Currency, decimal>>> GetSumByCurrency([FromQuery] ExpenseSumGetBinding binding)
        => await _expenseHandler.SumByCurrency(binding);

    [HttpGet("Sum/ByDay")]
    public async Task<IEnumerable<KeyValuePair<DateTime, decimal>>> GetSumByDay([FromQuery] ExpenseSumGetBinding binding)
        => await _expenseHandler.SumAmountByDay(binding);

    [HttpGet("Sum/ByDayOfWeek")]
    public async Task<IEnumerable<KeyValuePair<int, decimal>>> GetSumByDayOfWeek([FromQuery] ExpenseSumGetBinding binding)
        => await _expenseHandler.SumAmountByDayOfWeek(binding);

    [HttpGet("Sum/ByMonth")]
    public async Task<IEnumerable<KeyValuePair<int, decimal>>> GetSumByMonth([FromQuery] ExpenseSumGetBinding binding)
        => await _expenseHandler.SumAmountByMonth(binding);

    [HttpGet("Sum/ByMonthOfYear")]
    public async Task<IEnumerable<KeyValuePair<string, decimal>>> GetSumByMonthOfYear([FromQuery] ExpenseSumGetBinding binding)
        => await _expenseHandler.SumAmountByMonthOfYear(binding);

    [HttpGet("Sum/ByMonthOfYear/ByType")]
    public async Task<IEnumerable<KeyValuePair<string, IEnumerable<KeyValuePair<string, decimal>>>>> GetSumByMonthOfYearByType([FromQuery] ExpenseSumGetBinding binding)
        => await _expenseHandler.SumByMonthOfYearByType(binding);

    [HttpGet("Sum/ByYear")]
    public async Task<IEnumerable<KeyValuePair<int, decimal>>> GetSumByYear([FromQuery] ExpenseSumGetBinding binding)
        => await _expenseHandler.SumAmountByYear(binding);

    [HttpGet("Sum/ByYear/ByType")]
    public async Task<IEnumerable<KeyValuePair<short, IEnumerable<KeyValuePair<string, decimal>>>>> GetSumByYearByType([FromQuery] ExpenseSumGetBinding binding)
        => await _expenseHandler.SumByYearByType(binding);

    [HttpGet("Top/Description")]
    public async Task<IEnumerable<string>> GetTopDescriptions([FromQuery] ExpenseGetBinding binding)
        => await _expenseHandler.GetTopDescriptions(binding);

    [HttpGet("Type/Count")]
    public async Task<int> GetTypesCount([FromQuery] ExpenseGetBinding binding)
        => await _expenseHandler.CountTypes(binding);

    [HttpGet("Vendor/Count")]
    public async Task<int> GetVendorsCount([FromQuery] ExpenseGetBinding binding)
        => await _expenseHandler.CountVendors(binding);

    [HttpPost]
    public async Task<string> Post([FromBody] ExpenseBinding binding)
        => await _expenseHandler.Create(binding);

    [HttpPost("{valueId}/Split")]
    public async Task<IActionResult> Split(string valueId, [FromBody] ExpenseSplitBinding binding)
    {
        if (!ModelState.IsValid)
            return BadRequest(ModelState);

        return Ok(await _expenseHandler.Split(valueId, binding));
    }

    [HttpPost("{expenseId}/File/{fileId}")]
    public async Task<IActionResult> PostExpenseFile(string expenseId, string fileId, [FromBody] ExpenseFileBinding binding)
    {
        await _expenseHandler.AddFile(expenseId, fileId, binding);

        return Ok();
    }

    [HttpPost("FromFile")]
    public async Task PostFromFile()
    {
        var bytes = new byte[HttpContext.Request.ContentLength.Value];

        using var ms = new System.IO.MemoryStream(bytes.Length);
        await HttpContext.Request.Body.CopyToAsync(ms);
        bytes = ms.ToArray();
        await _expenseHandler.CreateFromFile(new FileBinding() { Data = bytes, MimeType = HttpContext.Request.ContentType });
    }

    [HttpPut("{id}")]
    public async Task<bool> Put(string id, [FromBody] ExpenseBinding binding)
    {
        binding.Id = id;
        return await _expenseHandler.Update(binding);
    }
}
