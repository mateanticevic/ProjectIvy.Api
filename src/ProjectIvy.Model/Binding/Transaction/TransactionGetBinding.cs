namespace ProjectIvy.Model.Binding.Transaction;

public class TransactionGetBinding : FilteredPagedBinding
{
    public IEnumerable<string> ExcludeId { get; set; }
}
