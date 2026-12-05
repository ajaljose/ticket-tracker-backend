using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;
using TicketTracker.Api.Data;
using TicketTracker.Api.DTOs;
using TicketTracker.Api.Entities;
using TicketTracker.Api.Services;

namespace TicketTracker.Tests;

public class TicketServiceTests
{
    private static AppDbContext CreateInMemoryContext()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(databaseName: $"TicketTrackerTests_{Guid.NewGuid()}")
            .Options;

        return new AppDbContext(options);
    }

    [Fact]
    public async Task CreateTicketAsync_WithValidRequest_CreatesTicketWithOpenStatusAndUtcTimestamps()
    {
        await using var context = CreateInMemoryContext();
        var service = new TicketService(context);

        var before = DateTime.UtcNow;
        var request = new CreateTicketRequest
        {
            Title = "  Fix login redirect loop  ",
            Description = "  Users see repeated redirects after sign-in.  ",
            Priority = "High"
        };

        var created = await service.CreateTicketAsync(request);
        var after = DateTime.UtcNow;

        Assert.True(created.Id > 0);
        Assert.Equal("Fix login redirect loop", created.Title);
        Assert.Equal("Users see repeated redirects after sign-in.", created.Description);
        Assert.Equal(TicketStatuses.Open, created.Status);
        Assert.Equal(TicketPriorities.High, created.Priority);
        Assert.Equal(DateTimeKind.Utc, created.CreatedAt.Kind);
        Assert.Equal(DateTimeKind.Utc, created.UpdatedAt.Kind);
        Assert.InRange(created.CreatedAt, before, after);
        Assert.Equal(created.CreatedAt, created.UpdatedAt);

        var persisted = await context.Tickets.SingleAsync();
        Assert.Equal(created.Id, persisted.Id);
    }

    [Fact]
    public async Task GetTicketByIdAsync_WhenTicketExists_ReturnsTicket()
    {
        await using var context = CreateInMemoryContext();
        var service = new TicketService(context);

        var created = await service.CreateTicketAsync(new CreateTicketRequest
        {
            Title = "Database timeout on dashboard",
            Description = "Occurs during peak load.",
            Priority = TicketPriorities.Medium
        });

        var fetched = await service.GetTicketByIdAsync(created.Id);

        Assert.NotNull(fetched);
        Assert.Equal(created.Id, fetched.Id);
        Assert.Equal("Database timeout on dashboard", fetched.Title);
        Assert.Equal("Occurs during peak load.", fetched.Description);
        Assert.Equal(TicketStatuses.Open, fetched.Status);
        Assert.Equal(TicketPriorities.Medium, fetched.Priority);
    }

    [Theory]
    [InlineData(999)]
    [InlineData(0)]
    [InlineData(-5)]
    public async Task GetTicketByIdAsync_WhenTicketDoesNotExist_ReturnsNull(int ticketId)
    {
        await using var context = CreateInMemoryContext();
        var service = new TicketService(context);

        var result = await service.GetTicketByIdAsync(ticketId);

        Assert.Null(result);
    }

    [Fact]
    public async Task UpdateTicketAsync_WithValidRequest_UpdatesTicketDetailsStatusAndTimestamp()
    {
        await using var context = CreateInMemoryContext();
        var service = new TicketService(context);

        var created = await service.CreateTicketAsync(new CreateTicketRequest
        {
            Title = "Broken export button",
            Description = "CSV download does not start.",
            Priority = TicketPriorities.Low
        });

        await Task.Delay(15);

        var updateRequest = new UpdateTicketRequest
        {
            Title = "Broken CSV export button",
            Description = "Fixed MIME header and verified download.",
            Status = TicketStatuses.Resolved,
            Priority = TicketPriorities.High
        };

        var updated = await service.UpdateTicketAsync(created.Id, updateRequest);

        Assert.NotNull(updated);
        Assert.Equal(created.Id, updated.Id);
        Assert.Equal("Broken CSV export button", updated.Title);
        Assert.Equal("Fixed MIME header and verified download.", updated.Description);
        Assert.Equal(TicketStatuses.Resolved, updated.Status);
        Assert.Equal(TicketPriorities.High, updated.Priority);
        Assert.Equal(created.CreatedAt, updated.CreatedAt);
        Assert.True(updated.UpdatedAt > created.UpdatedAt);
    }

    [Fact]
    public async Task UpdateTicketAsync_WhenTicketDoesNotExist_ReturnsNull()
    {
        await using var context = CreateInMemoryContext();
        var service = new TicketService(context);

        var result = await service.UpdateTicketAsync(404, new UpdateTicketRequest
        {
            Title = "Missing ticket",
            Status = TicketStatuses.InProgress,
            Priority = TicketPriorities.Medium
        });

        Assert.Null(result);
    }

    [Fact]
    public async Task DeleteTicketAsync_WhenTicketExists_SoftDeletesTicketAndExcludesFromQueries()
    {
        await using var context = CreateInMemoryContext();
        var service = new TicketService(context);

        var created = await service.CreateTicketAsync(new CreateTicketRequest
        {
            Title = "Temporary test ticket",
            Priority = TicketPriorities.Low
        });

        await Task.Delay(15);

        var deleted = await service.DeleteTicketAsync(created.Id);
        var fetchedAfterDelete = await service.GetTicketByIdAsync(created.Id);
        var listAfterDelete = await service.GetTicketsAsync();
        var summaryAfterDelete = await service.GetSummaryAsync();
        var deleteAgain = await service.DeleteTicketAsync(created.Id);
        var updateAfterDelete = await service.UpdateTicketAsync(created.Id, new UpdateTicketRequest
        {
            Title = "Updated after delete",
            Status = TicketStatuses.Resolved,
            Priority = TicketPriorities.High
        });

        Assert.True(deleted);
        Assert.Null(fetchedAfterDelete);
        Assert.Equal(0, listAfterDelete.TotalCount);
        Assert.Empty(listAfterDelete.Items);
        Assert.Equal(0, summaryAfterDelete.TotalTickets);
        Assert.False(deleteAgain);
        Assert.Null(updateAfterDelete);
        Assert.Empty(context.Tickets);

        var persisted = await context.Tickets.IgnoreQueryFilters().SingleAsync(t => t.Id == created.Id);
        Assert.True(persisted.IsDeleted);
        Assert.NotNull(persisted.DeletedAt);
        Assert.Equal(DateTimeKind.Utc, persisted.DeletedAt.Value.Kind);
        Assert.True(persisted.UpdatedAt > created.UpdatedAt);
    }

    [Fact]
    public async Task DeleteTicketAsync_WhenTicketDoesNotExist_ReturnsFalse()
    {
        await using var context = CreateInMemoryContext();
        var service = new TicketService(context);

        var deleted = await service.DeleteTicketAsync(999);

        Assert.False(deleted);
    }

    [Fact]
    public async Task GetTicketsAsync_WithStatusFilter_ReturnsOnlyMatchingTickets()
    {
        await using var context = CreateInMemoryContext();
        await SeedSampleTicketsAsync(context);
        var service = new TicketService(context);

        var result = await service.GetTicketsAsync(status: TicketStatuses.InProgress);

        Assert.Equal(2, result.TotalCount);
        Assert.Equal(2, result.Items.Count);
        Assert.All(result.Items, item => Assert.Equal(TicketStatuses.InProgress, item.Status));
    }

    [Fact]
    public async Task GetTicketsAsync_WithTitleSearch_MatchesCaseInsensitively()
    {
        await using var context = CreateInMemoryContext();
        await SeedSampleTicketsAsync(context);
        var service = new TicketService(context);

        var result = await service.GetTicketsAsync(search: "LOGIN");

        Assert.Equal(2, result.TotalCount);
        Assert.Equal(2, result.Items.Count);
        Assert.All(result.Items, item => Assert.Contains("login", item.Title, StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public async Task GetTicketsAsync_WithPagination_ReturnsRequestedPageAndMetadata()
    {
        await using var context = CreateInMemoryContext();
        var baseTime = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);
        for (var i = 1; i <= 15; i++)
        {
            context.Tickets.Add(new Ticket
            {
                Title = $"Ticket {i:D2}",
                Status = TicketStatuses.Open,
                Priority = TicketPriorities.Medium,
                CreatedAt = baseTime.AddMinutes(i),
                UpdatedAt = baseTime.AddMinutes(i)
            });
        }
        await context.SaveChangesAsync();

        var service = new TicketService(context);

        var pageTwo = await service.GetTicketsAsync(page: 2, pageSize: 6);

        Assert.Equal(15, pageTwo.TotalCount);
        Assert.Equal(2, pageTwo.Page);
        Assert.Equal(6, pageTwo.PageSize);
        Assert.Equal(3, pageTwo.TotalPages);
        Assert.Equal(6, pageTwo.Items.Count);
        Assert.Equal("Ticket 09", pageTwo.Items[0].Title);
        Assert.Equal("Ticket 04", pageTwo.Items[^1].Title);
    }

    [Fact]
    public async Task GetSummaryAsync_ReturnsCorrectTotalsAndGroupedCounts()
    {
        await using var context = CreateInMemoryContext();
        await SeedSampleTicketsAsync(context);
        var service = new TicketService(context);

        var summary = await service.GetSummaryAsync();

        Assert.Equal(6, summary.TotalTickets);
        Assert.Equal(3, summary.ByStatus.Open);
        Assert.Equal(2, summary.ByStatus.InProgress);
        Assert.Equal(1, summary.ByStatus.Resolved);
        Assert.Equal(2, summary.ByPriority.Low);
        Assert.Equal(2, summary.ByPriority.Medium);
        Assert.Equal(2, summary.ByPriority.High);
    }

    [Fact]
    public async Task GetSummaryAsync_WhenNoTicketsExist_ReturnsZeroCounts()
    {
        await using var context = CreateInMemoryContext();
        var service = new TicketService(context);

        var summary = await service.GetSummaryAsync();

        Assert.Equal(0, summary.TotalTickets);
        Assert.Equal(0, summary.ByStatus.Open);
        Assert.Equal(0, summary.ByStatus.InProgress);
        Assert.Equal(0, summary.ByStatus.Resolved);
        Assert.Equal(0, summary.ByPriority.Low);
        Assert.Equal(0, summary.ByPriority.Medium);
        Assert.Equal(0, summary.ByPriority.High);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public async Task CreateTicketAsync_WithBlankTitle_ThrowsValidationException(string title)
    {
        await using var context = CreateInMemoryContext();
        var service = new TicketService(context);

        var request = new CreateTicketRequest
        {
            Title = title,
            Priority = TicketPriorities.Medium
        };

        await Assert.ThrowsAsync<ValidationException>(() => service.CreateTicketAsync(request));
        Assert.False(TryValidateModel(request));
    }

    [Fact]
    public async Task CreateTicketAsync_WithTooLongTitleOrDescription_ThrowsValidationException()
    {
        await using var context = CreateInMemoryContext();
        var service = new TicketService(context);

        var longTitleRequest = new CreateTicketRequest
        {
            Title = new string('a', 121),
            Priority = TicketPriorities.Medium
        };

        var longDescriptionRequest = new CreateTicketRequest
        {
            Title = "Valid title",
            Description = new string('b', 1001),
            Priority = TicketPriorities.Medium
        };

        await Assert.ThrowsAsync<ValidationException>(() => service.CreateTicketAsync(longTitleRequest));
        await Assert.ThrowsAsync<ValidationException>(() => service.CreateTicketAsync(longDescriptionRequest));
        Assert.False(TryValidateModel(longTitleRequest));
        Assert.False(TryValidateModel(longDescriptionRequest));
    }

    [Theory]
    [InlineData("urgent")]
    [InlineData("critical")]
    [InlineData("")]
    public async Task CreateTicketAsync_WithInvalidPriority_ThrowsValidationException(string priority)
    {
        await using var context = CreateInMemoryContext();
        var service = new TicketService(context);

        var request = new CreateTicketRequest
        {
            Title = "Valid title",
            Priority = priority
        };

        await Assert.ThrowsAsync<ValidationException>(() => service.CreateTicketAsync(request));
        Assert.False(TryValidateModel(request));
    }

    [Theory]
    [InlineData("closed")]
    [InlineData("archived")]
    [InlineData("")]
    public async Task UpdateTicketAsync_WithInvalidStatus_ThrowsValidationException(string status)
    {
        await using var context = CreateInMemoryContext();
        var service = new TicketService(context);

        var created = await service.CreateTicketAsync(new CreateTicketRequest
        {
            Title = "Initial title",
            Priority = TicketPriorities.Medium
        });

        var request = new UpdateTicketRequest
        {
            Title = "Updated title",
            Status = status,
            Priority = TicketPriorities.Medium
        };

        await Assert.ThrowsAsync<ValidationException>(() => service.UpdateTicketAsync(created.Id, request));
        Assert.False(TryValidateModel(request));
    }

    [Theory]
    [InlineData("invalid", 1, 10)]
    [InlineData(null, 0, 10)]
    [InlineData(null, -1, 10)]
    [InlineData(null, 1, 0)]
    [InlineData(null, 1, 101)]
    public async Task GetTicketsAsync_WithInvalidQueryParameters_ThrowsValidationException(
        string? status,
        int page,
        int pageSize)
    {
        await using var context = CreateInMemoryContext();
        var service = new TicketService(context);

        await Assert.ThrowsAsync<ValidationException>(() =>
            service.GetTicketsAsync(status: status, page: page, pageSize: pageSize));
    }

    private static bool TryValidateModel(object model)
    {
        var validationResults = new List<ValidationResult>();
        var context = new ValidationContext(model);
        return Validator.TryValidateObject(model, context, validationResults, validateAllProperties: true);
    }

    private static async Task SeedSampleTicketsAsync(AppDbContext context)
    {
        var baseTime = new DateTime(2026, 1, 1, 12, 0, 0, DateTimeKind.Utc);

        context.Tickets.AddRange(
            new Ticket
            {
                Title = "Login page throws 500",
                Description = "Happens with special characters in password.",
                Status = TicketStatuses.Open,
                Priority = TicketPriorities.High,
                CreatedAt = baseTime.AddMinutes(1),
                UpdatedAt = baseTime.AddMinutes(1)
            },
            new Ticket
            {
                Title = "Update footer copyright",
                Status = TicketStatuses.Open,
                Priority = TicketPriorities.Low,
                CreatedAt = baseTime.AddMinutes(2),
                UpdatedAt = baseTime.AddMinutes(2)
            },
            new Ticket
            {
                Title = "SSO login callback fails",
                Status = TicketStatuses.InProgress,
                Priority = TicketPriorities.High,
                CreatedAt = baseTime.AddMinutes(3),
                UpdatedAt = baseTime.AddMinutes(3)
            },
            new Ticket
            {
                Title = "Add filter chips to dashboard",
                Status = TicketStatuses.InProgress,
                Priority = TicketPriorities.Medium,
                CreatedAt = baseTime.AddMinutes(4),
                UpdatedAt = baseTime.AddMinutes(4)
            },
            new Ticket
            {
                Title = "Optimize summary SQL query",
                Status = TicketStatuses.Resolved,
                Priority = TicketPriorities.Medium,
                CreatedAt = baseTime.AddMinutes(5),
                UpdatedAt = baseTime.AddMinutes(5)
            },
            new Ticket
            {
                Title = "Fix typo in onboarding email",
                Status = TicketStatuses.Open,
                Priority = TicketPriorities.Low,
                CreatedAt = baseTime.AddMinutes(6),
                UpdatedAt = baseTime.AddMinutes(6)
            });

        await context.SaveChangesAsync();
    }
}
