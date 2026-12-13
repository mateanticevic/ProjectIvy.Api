namespace ProjectIvy.Model.Binding.Flight;

public class FlightGetBinding : FilteredPagedBinding
{
    public IEnumerable<string> AirlineId { get; set; }

    public string DestinationId { get; set; }

    public string OriginId { get; set; }
}
