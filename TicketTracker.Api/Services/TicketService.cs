using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;
using TicketTracker.Api.Data;
using TicketTracker.Api.DTOs;
using TicketTracker.Api.Entities;
using TicketTracker.Api.Services.Interfaces;

namespace TicketTracker.Api.Services;

public class TicketService : ITicketService
{
    public const int DefaultPage = 1;
    public const int DefaultPageSize = 10;
    public const int MaxPageSize = 100;
    private const int MaxTitleLength = 120;
    private const int MaxDescriptionLength = 1000;

    private readonly AppDbContext _dbContext;

    public TicketService(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<TicketListResponse> GetTicketsAsync(
        string? status = null,
        string? search = null,
        int page = DefaultPage,
        int pageSize = DefaultPageSize,
        CancellationToken cancellationToken = default)
    {
        if (page < 1)
        {
            throw new ValidationException("Page must be greater than or equal to 1.");
        }

        if (pageSize < 1 || pageSize > MaxPageSize)
        {
            throw new ValidationException($"PageSize must be between 1 and {MaxPageSize}.");
        }

        IQueryable<Ticket> query = _dbContext.Tickets.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(status))
        {
            if (!TicketStatuses.TryNormalize(status, out var normalizedStatus))
            {
                throw new ValidationException(
                    $"Invalid status '{status}'. Allowed values: {string.Join(", ", TicketStatuses.All)}.");
            }

            query = query.Where(t => t.Status == normalizedStatus);
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            var normalizedSearch = search.Trim().ToLowerInvariant();
            query = query.Where(t => t.Title.ToLower().Contains(normalizedSearch));
        }

        var totalCount = await query.CountAsync(cancellationToken);

        var items = await query
            .OrderByDescending(t => t.CreatedAt)
            .ThenByDescending(t => t.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(t => new TicketResponse
            {
                Id = t.Id,
                Title = t.Title,
                Description = t.Description,
                Status = t.Status,
                Priority = t.Priority,
                CreatedAt = t.CreatedAt,
                UpdatedAt = t.UpdatedAt
            })
            .ToListAsync(cancellationToken);

        return new TicketListResponse
        {
            Items = items,
            TotalCount = totalCount,
            Page = page,
            PageSize = pageSize
        };
    }

    public async Task<TicketResponse?> GetTicketByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        if (id <= 0)
        {
            return null;
        }

        return await _dbContext.Tickets
            .AsNoTracking()
            .Where(t => t.Id == id)
            .Select(t => new TicketResponse
            {
                Id = t.Id,
                Title = t.Title,
                Description = t.Description,
                Status = t.Status,
                Priority = t.Priority,
                CreatedAt = t.CreatedAt,
                UpdatedAt = t.UpdatedAt
            })
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<TicketResponse> CreateTicketAsync(
        CreateTicketRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        var normalizedTitle = ValidateAndNormalizeTitle(request.Title);
        var normalizedDescription = ValidateAndNormalizeDescription(request.Description);
        var normalizedPriority = ValidateAndNormalizePriority(request.Priority);

        var utcNow = DateTime.UtcNow;

        var ticket = new Ticket
        {
            Title = normalizedTitle,
            Description = normalizedDescription,
            Status = TicketStatuses.Open,
            Priority = normalizedPriority,
            CreatedAt = utcNow,
            UpdatedAt = utcNow
        };

        _dbContext.Tickets.Add(ticket);
        await _dbContext.SaveChangesAsync(cancellationToken);

        return MapToResponse(ticket);
    }

    public async Task<TicketResponse?> UpdateTicketAsync(
        int id,
        UpdateTicketRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        var normalizedTitle = ValidateAndNormalizeTitle(request.Title);
        var normalizedDescription = ValidateAndNormalizeDescription(request.Description);
        var normalizedStatus = ValidateAndNormalizeStatus(request.Status);
        var normalizedPriority = ValidateAndNormalizePriority(request.Priority);

        if (id <= 0)
        {
            return null;
        }

        var ticket = await _dbContext.Tickets
            .FirstOrDefaultAsync(t => t.Id == id, cancellationToken);

        if (ticket is null)
        {
            return null;
        }

        ticket.Title = normalizedTitle;
        ticket.Description = normalizedDescription;
        ticket.Status = normalizedStatus;
        ticket.Priority = normalizedPriority;
        ticket.UpdatedAt = DateTime.UtcNow;

        await _dbContext.SaveChangesAsync(cancellationToken);

        return MapToResponse(ticket);
    }

    public async Task<bool> DeleteTicketAsync(int id, CancellationToken cancellationToken = default)
    {
        if (id <= 0)
        {
            return false;
        }

        var ticket = await _dbContext.Tickets
            .FirstOrDefaultAsync(t => t.Id == id, cancellationToken);

        if (ticket is null)
        {
            return false;
        }

        var utcNow = DateTime.UtcNow;
        ticket.IsDeleted = true;
        ticket.DeletedAt = utcNow;
        ticket.UpdatedAt = utcNow;

        await _dbContext.SaveChangesAsync(cancellationToken);

        return true;
    }

    public async Task<TicketSummaryResponse> GetSummaryAsync(CancellationToken cancellationToken = default)
    {
        var statusGroups = await _dbContext.Tickets
            .AsNoTracking()
            .GroupBy(t => t.Status)
            .Select(g => new { Status = g.Key, Count = g.Count() })
            .ToListAsync(cancellationToken);

        var priorityGroups = await _dbContext.Tickets
            .AsNoTracking()
            .GroupBy(t => t.Priority)
            .Select(g => new { Priority = g.Key, Count = g.Count() })
            .ToListAsync(cancellationToken);

        var statusCounts = new TicketStatusCounts();
        foreach (var group in statusGroups)
        {
            switch (group.Status)
            {
                case TicketStatuses.Open:
                    statusCounts.Open = group.Count;
                    break;
                case TicketStatuses.InProgress:
                    statusCounts.InProgress = group.Count;
                    break;
                case TicketStatuses.Resolved:
                    statusCounts.Resolved = group.Count;
                    break;
            }
        }

        var priorityCounts = new TicketPriorityCounts();
        foreach (var group in priorityGroups)
        {
            switch (group.Priority)
            {
                case TicketPriorities.Low:
                    priorityCounts.Low = group.Count;
                    break;
                case TicketPriorities.Medium:
                    priorityCounts.Medium = group.Count;
                    break;
                case TicketPriorities.High:
                    priorityCounts.High = group.Count;
                    break;
            }
        }

        return new TicketSummaryResponse
        {
            TotalTickets = statusGroups.Sum(g => g.Count),
            ByStatus = statusCounts,
            ByPriority = priorityCounts
        };
    }

    private static string ValidateAndNormalizeTitle(string? title)
    {
        if (string.IsNullOrWhiteSpace(title))
        {
            throw new ValidationException("Title is required and cannot be empty or whitespace.");
        }

        var trimmed = title.Trim();
        if (trimmed.Length > MaxTitleLength)
        {
            throw new ValidationException($"Title cannot exceed {MaxTitleLength} characters.");
        }

        return trimmed;
    }

    private static string? ValidateAndNormalizeDescription(string? description)
    {
        if (description is null)
        {
            return null;
        }

        var trimmed = description.Trim();
        if (trimmed.Length > MaxDescriptionLength)
        {
            throw new ValidationException($"Description cannot exceed {MaxDescriptionLength} characters.");
        }

        return trimmed.Length == 0 ? null : trimmed;
    }

    private static string ValidateAndNormalizeStatus(string? status)
    {
        if (!TicketStatuses.TryNormalize(status, out var normalized))
        {
            throw new ValidationException(
                $"Invalid status '{status}'. Allowed values: {string.Join(", ", TicketStatuses.All)}.");
        }

        return normalized;
    }

    private static string ValidateAndNormalizePriority(string? priority)
    {
        if (!TicketPriorities.TryNormalize(priority, out var normalized))
        {
            throw new ValidationException(
                $"Invalid priority '{priority}'. Allowed values: {string.Join(", ", TicketPriorities.All)}.");
        }

        return normalized;
    }

    private static TicketResponse MapToResponse(Ticket ticket)
    {
        return new TicketResponse
        {
            Id = ticket.Id,
            Title = ticket.Title,
            Description = ticket.Description,
            Status = ticket.Status,
            Priority = ticket.Priority,
            CreatedAt = ticket.CreatedAt,
            UpdatedAt = ticket.UpdatedAt
        };
    }
}
