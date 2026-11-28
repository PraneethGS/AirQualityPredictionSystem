using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AirQualityPredictionSystem.Migrations
{
    /// <inheritdoc />
    public partial class Phase2DatabaseExtensions : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "AlertFrequency",
                table: "UserPreferences",
                type: "nvarchar(30)",
                maxLength: 30,
                nullable: false,
                defaultValue: "Immediate");

            migrationBuilder.AddColumn<bool>(
                name: "EnableNotifications",
                table: "UserPreferences",
                type: "bit",
                nullable: false,
                defaultValue: true);

            migrationBuilder.AddColumn<decimal>(
                name: "PM10AlertThreshold",
                table: "UserPreferences",
                type: "decimal(18,4)",
                precision: 18,
                scale: 4,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "PM25AlertThreshold",
                table: "UserPreferences",
                type: "decimal(18,4)",
                precision: 18,
                scale: 4,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Area",
                table: "AQIStations",
                type: "nvarchar(150)",
                maxLength: 150,
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "CreatedAt",
                table: "AQIStations",
                type: "datetime2",
                nullable: false,
                defaultValueSql: "SYSUTCDATETIME()");

            migrationBuilder.AddColumn<string>(
                name: "StationCode",
                table: "AQIStations",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "NH3",
                table: "AQIRecords",
                type: "decimal(18,4)",
                precision: 18,
                scale: 4,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Severity",
                table: "Alerts",
                type: "nvarchar(30)",
                maxLength: 30,
                nullable: false,
                defaultValue: "Warning");

            migrationBuilder.AddColumn<int>(
                name: "StationId",
                table: "Alerts",
                type: "int",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "SavedRoutes",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    UserId = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    SourceLocation = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: false),
                    DestinationLocation = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: false),
                    RouteName = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    GeometryJson = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    DistanceKilometers = table.Column<double>(type: "float(18)", precision: 18, scale: 3, nullable: false),
                    EstimatedDurationSeconds = table.Column<int>(type: "int", nullable: false),
                    PollutionExposure = table.Column<double>(type: "float(18)", precision: 18, scale: 4, nullable: true),
                    RouteScore = table.Column<double>(type: "float(18)", precision: 18, scale: 4, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SavedRoutes", x => x.Id);
                    table.ForeignKey(
                        name: "FK_SavedRoutes_AspNetUsers_UserId",
                        column: x => x.UserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_AQIStations_StationCode",
                table: "AQIStations",
                column: "StationCode",
                unique: true,
                filter: "[StationCode] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_Alerts_StationId",
                table: "Alerts",
                column: "StationId");

            migrationBuilder.CreateIndex(
                name: "IX_SavedRoutes_UserId_CreatedAt",
                table: "SavedRoutes",
                columns: new[] { "UserId", "CreatedAt" });

            migrationBuilder.AddForeignKey(
                name: "FK_Alerts_AQIStations_StationId",
                table: "Alerts",
                column: "StationId",
                principalTable: "AQIStations",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Alerts_AQIStations_StationId",
                table: "Alerts");

            migrationBuilder.DropTable(
                name: "SavedRoutes");

            migrationBuilder.DropIndex(
                name: "IX_AQIStations_StationCode",
                table: "AQIStations");

            migrationBuilder.DropIndex(
                name: "IX_Alerts_StationId",
                table: "Alerts");

            migrationBuilder.DropColumn(
                name: "AlertFrequency",
                table: "UserPreferences");

            migrationBuilder.DropColumn(
                name: "EnableNotifications",
                table: "UserPreferences");

            migrationBuilder.DropColumn(
                name: "PM10AlertThreshold",
                table: "UserPreferences");

            migrationBuilder.DropColumn(
                name: "PM25AlertThreshold",
                table: "UserPreferences");

            migrationBuilder.DropColumn(
                name: "Area",
                table: "AQIStations");

            migrationBuilder.DropColumn(
                name: "CreatedAt",
                table: "AQIStations");

            migrationBuilder.DropColumn(
                name: "StationCode",
                table: "AQIStations");

            migrationBuilder.DropColumn(
                name: "NH3",
                table: "AQIRecords");

            migrationBuilder.DropColumn(
                name: "Severity",
                table: "Alerts");

            migrationBuilder.DropColumn(
                name: "StationId",
                table: "Alerts");
        }
    }
}
