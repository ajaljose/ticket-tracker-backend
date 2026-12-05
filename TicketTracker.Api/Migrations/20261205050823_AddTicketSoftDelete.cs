using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TicketTracker.Api.Migrations;

/// <inheritdoc />
public partial class _20261205050823_AddTicketSoftDelete : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<DateTime>(
            name: "DeletedAt",
            table: "Tickets",
            type: "datetime2",
            nullable: true);

        migrationBuilder.AddColumn<bool>(
            name: "IsDeleted",
            table: "Tickets",
            type: "bit",
            nullable: false,
            defaultValue: false);

        migrationBuilder.CreateIndex(
            name: "IX_Tickets_IsDeleted",
            table: "Tickets",
            column: "IsDeleted");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropIndex(
            name: "IX_Tickets_IsDeleted",
            table: "Tickets");

        migrationBuilder.DropColumn(
            name: "DeletedAt",
            table: "Tickets");

        migrationBuilder.DropColumn(
            name: "IsDeleted",
            table: "Tickets");
    }
}
