using ProjectIvy.Model.Binding.Route;

namespace ProjectIvy.Model.Binding.Transaction;

public class TransactionGetBinding : FilteredPagedBinding, ISearchable
{
    public decimal? AmountGreaterThanOrEqual { get; set; }

    public decimal? AmountLessThanOrEqual { get; set; }

    public IEnumerable<string> ExcludeId { get; set; }

    public bool? HasLinkedExpense { get; set; }

    public bool? HasLinkedTransaction { get; set; }

    public string Search { get; set; }
}
