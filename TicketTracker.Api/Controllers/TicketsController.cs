using Microsoft.AspNetCore.Mvc;
using TicketTracker.Api.DTOs;
using TicketTracker.Api.Services.Interfaces;

namespace TicketTracker.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[Produces("application/json")]
public class TicketsController : ControllerBase
{
    private readonly ITicketService _ticketService;

    public TicketsController(ITicketService ticketService)
    {
        _ticketService = ticketService;
    }

    [HttpGet]
    [ProducesResponseType(typeof(TicketListResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<TicketListResponse>> GetTickets(
        [FromQuery] string? status = null,
        [FromQuery] string? search = null,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 10,
        CancellationToken cancellationToken = default)
    {
        var result = await _ticketService.GetTicketsAsync(status, search, page, pageSize, cancellationToken);
        return Ok(result);
    }

    [HttpGet("summary")]
    [ProducesResponseType(typeof(TicketSummaryResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<TicketSummaryResponse>> GetSummary(CancellationToken cancellationToken = default)
    {
        var summary = await _ticketService.GetSummaryAsync(cancellationToken);
        return Ok(summary);
    }

    [HttpGet("{id:int}")]
    [ProducesResponseType(typeof(TicketResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<TicketResponse>> GetTicketById(
        int id,
        CancellationToken cancellationToken = default)
    {
        var ticket = await _ticketService.GetTicketByIdAsync(id, cancellationToken);
        if (ticket is null)
        {
            return TicketNotFound(id);
        }

        return Ok(ticket);
    }

    [HttpPost]
    [ProducesResponseType(typeof(TicketResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<TicketResponse>> CreateTicket(
        [FromBody] CreateTicketRequest request,
        CancellationToken cancellationToken = default)
    {
        var created = await _ticketService.CreateTicketAsync(request, cancellationToken);
        return CreatedAtAction(nameof(GetTicketById), new { id = created.Id }, created);
    }

    [HttpPut("{id:int}")]
    [ProducesResponseType(typeof(TicketResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<TicketResponse>> UpdateTicket(
        int id,
        [FromBody] UpdateTicketRequest request,
        CancellationToken cancellationToken = default)
    {
        var updated = await _ticketService.UpdateTicketAsync(id, request, cancellationToken);
        if (updated is null)
        {
            return TicketNotFound(id);
        }

        return Ok(updated);
    }

    [HttpDelete("{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DeleteTicket(
        int id,
        CancellationToken cancellationToken = default)
    {
        var deleted = await _ticketService.DeleteTicketAsync(id, cancellationToken);
        if (!deleted)
        {
            return TicketNotFound(id);
        }

        return NoContent();
    }

    private ObjectResult TicketNotFound(int id)
    {
        return Problem(
            title: "Ticket not found",
            detail: $"Ticket with ID {id} was not found.",
            statusCode: StatusCodes.Status404NotFound);
    }
}
