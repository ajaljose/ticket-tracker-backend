using System.Text.Json.Serialization;

namespace TicketTracker.Api.DTOs;

public class TicketStatusCounts
{
    [JsonPropertyName("open")]
    public int Open { get; set; }

    [JsonPropertyName("in-progress")]
    public int InProgress { get; set; }

    [JsonPropertyName("resolved")]
    public int Resolved { get; set; }
}

public class TicketPriorityCounts
{
    [JsonPropertyName("low")]
    public int Low { get; set; }

    [JsonPropertyName("medium")]
    public int Medium { get; set; }

    [JsonPropertyName("high")]
    public int High { get; set; }
}

public class TicketSummaryResponse
{
    public int TotalTickets { get; set; }

    public TicketStatusCounts ByStatus { get; set; } = new();

    public TicketPriorityCounts ByPriority { get; set; } = new();
}
