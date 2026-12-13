using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using ProjectIvy.Api.Constants;
using ProjectIvy.Business.Handlers.Flight;
using ProjectIvy.Model.Binding.Flight;
using ProjectIvy.Model.View;

namespace ProjectIvy.Api.Controllers.Flight;

[Authorize(ApiScopes.FlightUser)]
public class FlightController : BaseController<FlightController>
{
    private readonly IFlightHandler _flightHandler;

    public FlightController(ILogger<FlightController> logger, IFlightHandler flightHandler) : base(logger)
    {
        _flightHandler = flightHandler;
    }

    [HttpGet]
    public async Task<PagedView<Model.View.Flight.Flight>> Get([FromQuery] FlightGetOrderedBinding binding) => await _flightHandler.Get(binding);

    [HttpGet("stats")]
    public async Task<Model.View.Flight.FlightStats> GetStats([FromQuery] FlightGetBinding binding)
        => await _flightHandler.GetStats(binding);

    [HttpGet("Count")]
    public async Task<IActionResult> GetCount(FlightGetBinding binding) => Ok(await _flightHandler.Count(binding));

    [HttpGet("Count/ByAirline")]
    public async Task<IEnumerable<KeyValuePair<Model.View.Airline.Airline, int>>> GetCountByAirline(FlightGetBinding binding)
        => await _flightHandler.CountByAirline(binding);

    [HttpGet("Count/ByAirport")]
    public async Task<IActionResult> GetCountByAirport(FlightGetBinding binding) => Ok(await _flightHandler.CountByAirport(binding));

    [HttpGet("Count/ByYear")]
    public async Task<IActionResult> GetCountByYear(FlightGetBinding binding) => Ok(await _flightHandler.CountByYear(binding));

    [HttpGet("Distance/ByYear")]
    public async Task<IEnumerable<KeyValuePair<int, int>>> GetDistanceByYear() => await _flightHandler.GetDistanceByYear();

    [HttpPost]
    public async Task<IActionResult> Post([FromBody] FlightBinding binding)
    {
        await _flightHandler.Create(binding);
        return Ok();
    }

    [HttpPut("{id}")]
    public async Task Put(string id, [FromBody] FlightBinding binding) => await _flightHandler.Update(id, binding);
}
