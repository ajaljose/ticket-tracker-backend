using TicketTracker.Api.DTOs;

namespace TicketTracker.Api.Services.Interfaces;

public interface ITicketService
{
    Task<TicketListResponse> GetTicketsAsync(
        string? status = null,
        string? search = null,
        int page = 1,
        int pageSize = 10,
        CancellationToken cancellationToken = default);

    Task<TicketResponse?> GetTicketByIdAsync(int id, CancellationToken cancellationToken = default);

    Task<TicketResponse> CreateTicketAsync(CreateTicketRequest request, CancellationToken cancellationToken = default);

    Task<TicketResponse?> UpdateTicketAsync(int id, UpdateTicketRequest request, CancellationToken cancellationToken = default);

    Task<bool> DeleteTicketAsync(int id, CancellationToken cancellationToken = default);

    Task<TicketSummaryResponse> GetSummaryAsync(CancellationToken cancellationToken = default);
}
