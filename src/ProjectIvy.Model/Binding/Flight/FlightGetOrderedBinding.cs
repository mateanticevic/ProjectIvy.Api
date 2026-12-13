namespace ProjectIvy.Model.Binding.Flight;

public class FlightGetOrderedBinding : FlightGetBinding, IOrderable<FlightSort>
{
    public FlightSort OrderBy { get; set; } = FlightSort.Departure;
}
