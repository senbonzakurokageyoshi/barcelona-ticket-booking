using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace CatalogService.Migrations
{
    /// <inheritdoc />
    public partial class SeedBarcelonaData : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.InsertData(
                table: "Venues",
                columns: new[] { "Id", "Address", "City", "Name", "TotalCapacity" },
                values: new object[] { new Guid("a1b2c3d4-e5f6-7890-abcd-ef1234567890"), "C. d'Aristides Maillol, 12", "Barcelona", "Camp Nou", 99354 });

            migrationBuilder.InsertData(
                table: "Events",
                columns: new[] { "Id", "AvailableSeats", "Category", "Description", "EndDate", "IsSoldOut", "StartDate", "TicketPrice", "Title", "TotalSeats", "VenueId" },
                values: new object[,]
                {
                    { new Guid("11111111-0000-0000-0000-000000000001"), 99354, "LaLiga", "La Liga matchday — the biggest rivalry in world football.", new DateTime(2026, 10, 26, 22, 0, 0, 0, DateTimeKind.Utc), false, new DateTime(2026, 10, 26, 20, 0, 0, 0, DateTimeKind.Utc), 150m, "FC Barcelona vs Real Madrid — El Clásico", 99354, new Guid("a1b2c3d4-e5f6-7890-abcd-ef1234567890") },
                    { new Guid("11111111-0000-0000-0000-000000000002"), 99354, "LaLiga", "La Liga top-of-the-table clash at Camp Nou.", new DateTime(2026, 11, 8, 20, 30, 0, 0, DateTimeKind.Utc), false, new DateTime(2026, 11, 8, 18, 30, 0, 0, DateTimeKind.Utc), 95m, "FC Barcelona vs Atletico Madrid", 99354, new Guid("a1b2c3d4-e5f6-7890-abcd-ef1234567890") },
                    { new Guid("11111111-0000-0000-0000-000000000003"), 99354, "ChampionsLeague", "UEFA Champions League group stage match.", new DateTime(2026, 11, 25, 23, 0, 0, 0, DateTimeKind.Utc), false, new DateTime(2026, 11, 25, 21, 0, 0, 0, DateTimeKind.Utc), 200m, "FC Barcelona vs Bayern Munich — UEFA Champions League", 99354, new Guid("a1b2c3d4-e5f6-7890-abcd-ef1234567890") },
                    { new Guid("11111111-0000-0000-0000-000000000004"), 99354, "CopaDelRey", "Copa del Rey round of 16 at Camp Nou.", new DateTime(2026, 12, 10, 21, 0, 0, 0, DateTimeKind.Utc), false, new DateTime(2026, 12, 10, 19, 0, 0, 0, DateTimeKind.Utc), 75m, "FC Barcelona vs Sevilla — Copa del Rey", 99354, new Guid("a1b2c3d4-e5f6-7890-abcd-ef1234567890") },
                    { new Guid("11111111-0000-0000-0000-000000000005"), 99354, "ChampionsLeague", "UEFA Champions League knockout stage.", new DateTime(2027, 2, 18, 23, 0, 0, 0, DateTimeKind.Utc), false, new DateTime(2027, 2, 18, 21, 0, 0, 0, DateTimeKind.Utc), 220m, "FC Barcelona vs Inter Milan — UEFA Champions League", 99354, new Guid("a1b2c3d4-e5f6-7890-abcd-ef1234567890") }
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DeleteData(
                table: "Events",
                keyColumn: "Id",
                keyValue: new Guid("11111111-0000-0000-0000-000000000001"));

            migrationBuilder.DeleteData(
                table: "Events",
                keyColumn: "Id",
                keyValue: new Guid("11111111-0000-0000-0000-000000000002"));

            migrationBuilder.DeleteData(
                table: "Events",
                keyColumn: "Id",
                keyValue: new Guid("11111111-0000-0000-0000-000000000003"));

            migrationBuilder.DeleteData(
                table: "Events",
                keyColumn: "Id",
                keyValue: new Guid("11111111-0000-0000-0000-000000000004"));

            migrationBuilder.DeleteData(
                table: "Events",
                keyColumn: "Id",
                keyValue: new Guid("11111111-0000-0000-0000-000000000005"));

            migrationBuilder.DeleteData(
                table: "Venues",
                keyColumn: "Id",
                keyValue: new Guid("a1b2c3d4-e5f6-7890-abcd-ef1234567890"));
        }
    }
}
