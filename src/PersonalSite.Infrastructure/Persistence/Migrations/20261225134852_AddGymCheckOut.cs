using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace PersonalSite.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddGymCheckOut : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "ix_gym_checkins_locker_number",
                schema: "demo",
                table: "gym_checkins");

            migrationBuilder.DropIndex(
                name: "ix_gym_checkins_member_number",
                schema: "demo",
                table: "gym_checkins");

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "checked_out_at",
                schema: "demo",
                table: "gym_checkins",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "ix_gym_checkins_checked_in_at",
                schema: "demo",
                table: "gym_checkins",
                column: "checked_in_at");

            migrationBuilder.CreateIndex(
                name: "ix_gym_checkins_checked_out_at",
                schema: "demo",
                table: "gym_checkins",
                column: "checked_out_at");

            migrationBuilder.CreateIndex(
                name: "ix_gym_checkins_locker_number",
                schema: "demo",
                table: "gym_checkins",
                column: "locker_number",
                unique: true,
                filter: "checked_out_at IS NULL");

            migrationBuilder.CreateIndex(
                name: "ix_gym_checkins_member_number",
                schema: "demo",
                table: "gym_checkins",
                column: "member_number",
                unique: true,
                filter: "checked_out_at IS NULL");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "ix_gym_checkins_checked_in_at",
                schema: "demo",
                table: "gym_checkins");

            migrationBuilder.DropIndex(
                name: "ix_gym_checkins_checked_out_at",
                schema: "demo",
                table: "gym_checkins");

            migrationBuilder.DropIndex(
                name: "ix_gym_checkins_locker_number",
                schema: "demo",
                table: "gym_checkins");

            migrationBuilder.DropIndex(
                name: "ix_gym_checkins_member_number",
                schema: "demo",
                table: "gym_checkins");

            migrationBuilder.DropColumn(
                name: "checked_out_at",
                schema: "demo",
                table: "gym_checkins");

            migrationBuilder.CreateIndex(
                name: "ix_gym_checkins_locker_number",
                schema: "demo",
                table: "gym_checkins",
                column: "locker_number",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_gym_checkins_member_number",
                schema: "demo",
                table: "gym_checkins",
                column: "member_number",
                unique: true);
        }
    }
}
