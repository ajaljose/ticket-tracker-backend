using Microsoft.EntityFrameworkCore;
using TicketTracker.Api.Entities;

namespace TicketTracker.Api.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options)
        : base(options)
    {
    }

    public DbSet<Ticket> Tickets => Set<Ticket>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<Ticket>(entity =>
        {
            entity.ToTable("Tickets", tableBuilder =>
            {
                tableBuilder.HasCheckConstraint(
                    "CK_Tickets_Status",
                    $"[Status] IN ('{TicketStatuses.Open}', '{TicketStatuses.InProgress}', '{TicketStatuses.Resolved}')");

                tableBuilder.HasCheckConstraint(
                    "CK_Tickets_Priority",
                    $"[Priority] IN ('{TicketPriorities.Low}', '{TicketPriorities.Medium}', '{TicketPriorities.High}')");
            });

            entity.HasKey(t => t.Id);

            entity.Property(t => t.Id)
                .ValueGeneratedOnAdd();

            entity.Property(t => t.Title)
                .IsRequired()
                .HasMaxLength(120);

            entity.Property(t => t.Description)
                .HasMaxLength(1000);

            entity.Property(t => t.Status)
                .IsRequired()
                .HasMaxLength(20)
                .HasDefaultValue(TicketStatuses.Open);

            entity.Property(t => t.Priority)
                .IsRequired()
                .HasMaxLength(20)
                .HasDefaultValue(TicketPriorities.Medium);

            entity.Property(t => t.CreatedAt)
                .IsRequired();

            entity.Property(t => t.UpdatedAt)
                .IsRequired();

            entity.Property(t => t.IsDeleted)
                .IsRequired()
                .HasDefaultValue(false);

            entity.Property(t => t.DeletedAt)
                .IsRequired(false);

            entity.HasQueryFilter(t => !t.IsDeleted);

            entity.HasIndex(t => t.IsDeleted)
                .HasDatabaseName("IX_Tickets_IsDeleted");

            entity.HasIndex(t => t.Status)
                .HasDatabaseName("IX_Tickets_Status");

            entity.HasIndex(t => t.Priority)
                .HasDatabaseName("IX_Tickets_Priority");

            entity.HasIndex(t => t.CreatedAt)
                .HasDatabaseName("IX_Tickets_CreatedAt");

            entity.HasIndex(t => new { t.Status, t.CreatedAt })
                .HasDatabaseName("IX_Tickets_Status_CreatedAt");
        });
    }
}
