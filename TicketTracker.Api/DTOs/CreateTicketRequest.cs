using System.ComponentModel.DataAnnotations;
using TicketTracker.Api.Entities;

namespace TicketTracker.Api.DTOs;

public sealed class NotWhiteSpaceAttribute : ValidationAttribute
{
    protected override ValidationResult? IsValid(object? value, ValidationContext validationContext)
    {
        if (value is string str && string.IsNullOrWhiteSpace(str))
        {
            return new ValidationResult(
                ErrorMessage ?? $"{validationContext.DisplayName} cannot be empty or whitespace.",
                [validationContext.MemberName ?? validationContext.DisplayName]);
        }

        return ValidationResult.Success;
    }
}

public sealed class AllowedTicketPriorityAttribute : ValidationAttribute
{
    protected override ValidationResult? IsValid(object? value, ValidationContext validationContext)
    {
        if (value is string priority && TicketPriorities.TryNormalize(priority, out _))
        {
            return ValidationResult.Success;
        }

        return new ValidationResult(
            ErrorMessage ?? $"Priority must be one of: {string.Join(", ", TicketPriorities.All)}.",
            [validationContext.MemberName ?? validationContext.DisplayName]);
    }
}

public class CreateTicketRequest
{
    [Required(AllowEmptyStrings = false, ErrorMessage = "Title is required.")]
    [NotWhiteSpace(ErrorMessage = "Title cannot be empty or whitespace.")]
    [MaxLength(120, ErrorMessage = "Title cannot exceed 120 characters.")]
    public string Title { get; set; } = string.Empty;

    [MaxLength(1000, ErrorMessage = "Description cannot exceed 1000 characters.")]
    public string? Description { get; set; }

    [Required(AllowEmptyStrings = false, ErrorMessage = "Priority is required.")]
    [AllowedTicketPriority]
    public string Priority { get; set; } = TicketPriorities.Medium;
}
