using System.ComponentModel.DataAnnotations;
using TicketTracker.Api.Entities;

namespace TicketTracker.Api.DTOs;

public sealed class AllowedTicketStatusAttribute : ValidationAttribute
{
    protected override ValidationResult? IsValid(object? value, ValidationContext validationContext)
    {
        if (value is string status && TicketStatuses.TryNormalize(status, out _))
        {
            return ValidationResult.Success;
        }

        return new ValidationResult(
            ErrorMessage ?? $"Status must be one of: {string.Join(", ", TicketStatuses.All)}.",
            [validationContext.MemberName ?? validationContext.DisplayName]);
    }
}

public class UpdateTicketRequest
{
    [Required(AllowEmptyStrings = false, ErrorMessage = "Title is required.")]
    [NotWhiteSpace(ErrorMessage = "Title cannot be empty or whitespace.")]
    [MaxLength(120, ErrorMessage = "Title cannot exceed 120 characters.")]
    public string Title { get; set; } = string.Empty;

    [MaxLength(1000, ErrorMessage = "Description cannot exceed 1000 characters.")]
    public string? Description { get; set; }

    [Required(AllowEmptyStrings = false, ErrorMessage = "Status is required.")]
    [AllowedTicketStatus]
    public string Status { get; set; } = TicketStatuses.Open;

    [Required(AllowEmptyStrings = false, ErrorMessage = "Priority is required.")]
    [AllowedTicketPriority]
    public string Priority { get; set; } = TicketPriorities.Medium;
}
