using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace PersonalSite.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddDemoSandbox : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "demo");

            migrationBuilder.CreateTable(
                name: "cinema_seats",
                schema: "demo",
                columns: table => new
                {
                    row = table.Column<int>(type: "integer", nullable: false),
                    number = table.Column<int>(type: "integer", nullable: false),
                    status = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_cinema_seats", x => new { x.row, x.number });
                });

            migrationBuilder.CreateTable(
                name: "gym_lockers",
                schema: "demo",
                columns: table => new
                {
                    number = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_gym_lockers", x => x.number);
                });

            migrationBuilder.CreateTable(
                name: "gym_members",
                schema: "demo",
                columns: table => new
                {
                    number = table.Column<int>(type: "integer", nullable: false),
                    name_fa = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: false),
                    name_en = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_gym_members", x => x.number);
                });

            migrationBuilder.CreateTable(
                name: "sandboxes",
                schema: "demo",
                columns: table => new
                {
                    key = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    last_reset_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_sandboxes", x => x.key);
                });

            migrationBuilder.CreateTable(
                name: "gym_checkins",
                schema: "demo",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    member_number = table.Column<int>(type: "integer", nullable: false),
                    locker_number = table.Column<int>(type: "integer", nullable: false),
                    checked_in_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_gym_checkins", x => x.id);
                    table.ForeignKey(
                        name: "fk_gym_checkins_gym_lockers_locker_number",
                        column: x => x.locker_number,
                        principalSchema: "demo",
                        principalTable: "gym_lockers",
                        principalColumn: "number",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_gym_checkins_gym_members_member_number",
                        column: x => x.member_number,
                        principalSchema: "demo",
                        principalTable: "gym_members",
                        principalColumn: "number",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.InsertData(
                schema: "demo",
                table: "sandboxes",
                columns: new[] { "key", "last_reset_at" },
                values: new object[,]
                {
                    { "Cinema", null },
                    { "Gym", null }
                });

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

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "cinema_seats",
                schema: "demo");

            migrationBuilder.DropTable(
                name: "gym_checkins",
                schema: "demo");

            migrationBuilder.DropTable(
                name: "sandboxes",
                schema: "demo");

            migrationBuilder.DropTable(
                name: "gym_lockers",
                schema: "demo");

            migrationBuilder.DropTable(
                name: "gym_members",
                schema: "demo");
        }
    }
}
