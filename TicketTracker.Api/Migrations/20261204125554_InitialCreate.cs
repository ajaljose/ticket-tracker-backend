using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TicketTracker.Api.Migrations;

/// <inheritdoc />
public partial class _20261204125554_InitialCreate : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "Tickets",
            columns: table => new
            {
                Id = table.Column<int>(type: "int", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                Title = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
                Description = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                Status = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false, defaultValue: "open"),
                Priority = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false, defaultValue: "medium"),
                CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Tickets", x => x.Id);
                table.CheckConstraint("CK_Tickets_Priority", "[Priority] IN ('low', 'medium', 'high')");
                table.CheckConstraint("CK_Tickets_Status", "[Status] IN ('open', 'in-progress', 'resolved')");
            });

        migrationBuilder.CreateIndex(
            name: "IX_Tickets_CreatedAt",
            table: "Tickets",
            column: "CreatedAt");

        migrationBuilder.CreateIndex(
            name: "IX_Tickets_Priority",
            table: "Tickets",
            column: "Priority");

        migrationBuilder.CreateIndex(
            name: "IX_Tickets_Status",
            table: "Tickets",
            column: "Status");

        migrationBuilder.CreateIndex(
            name: "IX_Tickets_Status_CreatedAt",
            table: "Tickets",
            columns: new[] { "Status", "CreatedAt" });
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "Tickets");
    }
}
