namespace TicketTracker.Api.Entities;

public static class TicketStatuses
{
    public const string Open = "open";
    public const string InProgress = "in-progress";
    public const string Resolved = "resolved";

    public static readonly IReadOnlyList<string> All = [Open, InProgress, Resolved];

    public static bool TryNormalize(string? value, out string normalized)
    {
        if (!string.IsNullOrWhiteSpace(value))
        {
            var trimmed = value.Trim();
            foreach (var status in All)
            {
                if (string.Equals(trimmed, status, StringComparison.OrdinalIgnoreCase))
                {
                    normalized = status;
                    return true;
                }
            }
        }

        normalized = string.Empty;
        return false;
    }
}

public static class TicketPriorities
{
    public const string Low = "low";
    public const string Medium = "medium";
    public const string High = "high";

    public static readonly IReadOnlyList<string> All = [Low, Medium, High];

    public static bool TryNormalize(string? value, out string normalized)
    {
        if (!string.IsNullOrWhiteSpace(value))
        {
            var trimmed = value.Trim();
            foreach (var priority in All)
            {
                if (string.Equals(trimmed, priority, StringComparison.OrdinalIgnoreCase))
                {
                    normalized = priority;
                    return true;
                }
            }
        }

        normalized = string.Empty;
        return false;
    }
}

public class Ticket
{
    public int Id { get; set; }

    public string Title { get; set; } = string.Empty;

    public string? Description { get; set; }

    public string Status { get; set; } = TicketStatuses.Open;

    public string Priority { get; set; } = TicketPriorities.Medium;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    public bool IsDeleted { get; set; }

    public DateTime? DeletedAt { get; set; }
}
