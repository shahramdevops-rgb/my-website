using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace PersonalSite.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddCinemaSeatHolds : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "held_until",
                schema: "demo",
                table: "cinema_seats",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "visitor_id",
                schema: "demo",
                table: "cinema_seats",
                type: "character varying(32)",
                maxLength: 32,
                nullable: true);

            migrationBuilder.AddCheckConstraint(
                name: "ck_cinema_seats_held",
                schema: "demo",
                table: "cinema_seats",
                sql: "(status = 'Held') = (held_until IS NOT NULL) AND (status <> 'Held' OR visitor_id IS NOT NULL)");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "ck_cinema_seats_held",
                schema: "demo",
                table: "cinema_seats");

            migrationBuilder.DropColumn(
                name: "held_until",
                schema: "demo",
                table: "cinema_seats");

            migrationBuilder.DropColumn(
                name: "visitor_id",
                schema: "demo",
                table: "cinema_seats");
        }
    }
}
