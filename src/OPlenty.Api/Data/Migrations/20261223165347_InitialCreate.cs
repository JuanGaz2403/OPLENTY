using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace OPlenty.Api.Data.Migrations;

/// <inheritdoc />
public partial class _20261223165347_InitialCreate : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "Farms",
            columns: table => new
            {
                Id = table.Column<int>(type: "int", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                Name = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
                Location = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                TotalHectares = table.Column<decimal>(type: "decimal(12,2)", precision: 12, scale: 2, nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Farms", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "Users",
            columns: table => new
            {
                Id = table.Column<int>(type: "int", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                FullName = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
                Email = table.Column<string>(type: "nvarchar(160)", maxLength: 160, nullable: false),
                PasswordHash = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: false),
                Role = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Users", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "LandLots",
            columns: table => new
            {
                Id = table.Column<int>(type: "int", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                FarmId = table.Column<int>(type: "int", nullable: false),
                Name = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false),
                AreaHectares = table.Column<decimal>(type: "decimal(12,2)", precision: 12, scale: 2, nullable: false),
                Location = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                BoundaryGeoJson = table.Column<string>(type: "nvarchar(max)", nullable: true),
                HealthStatus = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                MoistureThresholdPct = table.Column<decimal>(type: "decimal(5,2)", precision: 5, scale: 2, nullable: false),
                EstimatedMonthlyProfitUsd = table.Column<decimal>(type: "decimal(12,2)", precision: 12, scale: 2, nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_LandLots", x => x.Id);
                table.ForeignKey(
                    name: "FK_LandLots_Farms_FarmId",
                    column: x => x.FarmId,
                    principalTable: "Farms",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "AlertSettings",
            columns: table => new
            {
                Id = table.Column<int>(type: "int", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                LandLotId = table.Column<int>(type: "int", nullable: false),
                MoistureThresholdPct = table.Column<decimal>(type: "decimal(5,2)", precision: 5, scale: 2, nullable: false),
                SeverityLevel = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                NotifyInApp = table.Column<bool>(type: "bit", nullable: false),
                NotifyEmail = table.Column<bool>(type: "bit", nullable: false),
                RecipientEmail = table.Column<string>(type: "nvarchar(160)", maxLength: 160, nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_AlertSettings", x => x.Id);
                table.ForeignKey(
                    name: "FK_AlertSettings_LandLots_LandLotId",
                    column: x => x.LandLotId,
                    principalTable: "LandLots",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "Crops",
            columns: table => new
            {
                Id = table.Column<int>(type: "int", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                LandLotId = table.Column<int>(type: "int", nullable: false),
                Name = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false),
                Variety = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: true),
                AreaHectares = table.Column<decimal>(type: "decimal(12,2)", precision: 12, scale: 2, nullable: false),
                PlantingDate = table.Column<DateTime>(type: "datetime2", nullable: false),
                PhenologicalStage = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: true),
                RecommendedAction = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Crops", x => x.Id);
                table.ForeignKey(
                    name: "FK_Crops_LandLots_LandLotId",
                    column: x => x.LandLotId,
                    principalTable: "LandLots",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "FieldAlerts",
            columns: table => new
            {
                Id = table.Column<int>(type: "int", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                LandLotId = table.Column<int>(type: "int", nullable: false),
                Title = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                Description = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                Severity = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                Status = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                SoilMoisturePct = table.Column<decimal>(type: "decimal(5,2)", precision: 5, scale: 2, nullable: true),
                TemperatureC = table.Column<decimal>(type: "decimal(5,2)", precision: 5, scale: 2, nullable: true),
                TechnicianNotes = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                ResolvedAt = table.Column<DateTime>(type: "datetime2", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_FieldAlerts", x => x.Id);
                table.ForeignKey(
                    name: "FK_FieldAlerts_LandLots_LandLotId",
                    column: x => x.LandLotId,
                    principalTable: "LandLots",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "IoTNodes",
            columns: table => new
            {
                Id = table.Column<int>(type: "int", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                LandLotId = table.Column<int>(type: "int", nullable: false),
                Code = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                Type = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                Status = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                Latitude = table.Column<double>(type: "float", nullable: false),
                Longitude = table.Column<double>(type: "float", nullable: false),
                SamplingIntervalMinutes = table.Column<int>(type: "int", nullable: false),
                LastSeenAt = table.Column<DateTime>(type: "datetime2", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_IoTNodes", x => x.Id);
                table.ForeignKey(
                    name: "FK_IoTNodes_LandLots_LandLotId",
                    column: x => x.LandLotId,
                    principalTable: "LandLots",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "PhytosanitaryDiagnostics",
            columns: table => new
            {
                Id = table.Column<int>(type: "int", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                LandLotId = table.Column<int>(type: "int", nullable: false),
                CropName = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false),
                ImageUrl = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                SymptomsText = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                DurationText = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                HsvJsonSummary = table.Column<string>(type: "nvarchar(max)", nullable: true),
                SoilMoistureSnapshot = table.Column<decimal>(type: "decimal(5,2)", precision: 5, scale: 2, nullable: true),
                TemperatureSnapshot = table.Column<decimal>(type: "decimal(5,2)", precision: 5, scale: 2, nullable: true),
                AiResultTitle = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                AiResultDetail = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: false),
                OtherPossibleCauses = table.Column<string>(type: "nvarchar(max)", nullable: true),
                RecommendedStepsJson = table.Column<string>(type: "nvarchar(max)", nullable: true),
                Severity = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                ConfidencePct = table.Column<int>(type: "int", nullable: true),
                ModelUsed = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: true),
                UsedFallback = table.Column<bool>(type: "bit", nullable: false),
                LatencyMs = table.Column<long>(type: "bigint", nullable: false),
                EstimatedTokenSavingsPct = table.Column<decimal>(type: "decimal(5,2)", precision: 5, scale: 2, nullable: false),
                CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_PhytosanitaryDiagnostics", x => x.Id);
                table.ForeignKey(
                    name: "FK_PhytosanitaryDiagnostics_LandLots_LandLotId",
                    column: x => x.LandLotId,
                    principalTable: "LandLots",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "CameraCaptures",
            columns: table => new
            {
                Id = table.Column<int>(type: "int", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                IoTNodeId = table.Column<int>(type: "int", nullable: false),
                LandLotId = table.Column<int>(type: "int", nullable: false),
                ImageUrl = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                AiSummaryTitle = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                AiSummaryDetail = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                Severity = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                ReviewStatus = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                CapturedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_CameraCaptures", x => x.Id);
                table.ForeignKey(
                    name: "FK_CameraCaptures_IoTNodes_IoTNodeId",
                    column: x => x.IoTNodeId,
                    principalTable: "IoTNodes",
                    principalColumn: "Id");
                table.ForeignKey(
                    name: "FK_CameraCaptures_LandLots_LandLotId",
                    column: x => x.LandLotId,
                    principalTable: "LandLots",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "SensorReadings",
            columns: table => new
            {
                Id = table.Column<long>(type: "bigint", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                IoTNodeId = table.Column<int>(type: "int", nullable: false),
                LandLotId = table.Column<int>(type: "int", nullable: false),
                SoilMoisturePct = table.Column<decimal>(type: "decimal(5,2)", precision: 5, scale: 2, nullable: false),
                TemperatureC = table.Column<decimal>(type: "decimal(5,2)", precision: 5, scale: 2, nullable: false),
                RecordedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_SensorReadings", x => x.Id);
                table.ForeignKey(
                    name: "FK_SensorReadings_IoTNodes_IoTNodeId",
                    column: x => x.IoTNodeId,
                    principalTable: "IoTNodes",
                    principalColumn: "Id");
                table.ForeignKey(
                    name: "FK_SensorReadings_LandLots_LandLotId",
                    column: x => x.LandLotId,
                    principalTable: "LandLots",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateIndex(
            name: "IX_AlertSettings_LandLotId",
            table: "AlertSettings",
            column: "LandLotId",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_CameraCaptures_IoTNodeId",
            table: "CameraCaptures",
            column: "IoTNodeId");

        migrationBuilder.CreateIndex(
            name: "IX_CameraCaptures_LandLotId",
            table: "CameraCaptures",
            column: "LandLotId");

        migrationBuilder.CreateIndex(
            name: "IX_Crops_LandLotId",
            table: "Crops",
            column: "LandLotId");

        migrationBuilder.CreateIndex(
            name: "IX_FieldAlerts_LandLotId_Status",
            table: "FieldAlerts",
            columns: new[] { "LandLotId", "Status" });

        migrationBuilder.CreateIndex(
            name: "IX_IoTNodes_Code",
            table: "IoTNodes",
            column: "Code",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_IoTNodes_LandLotId",
            table: "IoTNodes",
            column: "LandLotId");

        migrationBuilder.CreateIndex(
            name: "IX_LandLots_FarmId",
            table: "LandLots",
            column: "FarmId");

        migrationBuilder.CreateIndex(
            name: "IX_PhytosanitaryDiagnostics_LandLotId",
            table: "PhytosanitaryDiagnostics",
            column: "LandLotId");

        migrationBuilder.CreateIndex(
            name: "IX_SensorReadings_IoTNodeId",
            table: "SensorReadings",
            column: "IoTNodeId");

        migrationBuilder.CreateIndex(
            name: "IX_SensorReadings_LandLotId_RecordedAt",
            table: "SensorReadings",
            columns: new[] { "LandLotId", "RecordedAt" });

        migrationBuilder.CreateIndex(
            name: "IX_Users_Email",
            table: "Users",
            column: "Email",
            unique: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "AlertSettings");

        migrationBuilder.DropTable(
            name: "CameraCaptures");

        migrationBuilder.DropTable(
            name: "Crops");

        migrationBuilder.DropTable(
            name: "FieldAlerts");

        migrationBuilder.DropTable(
            name: "PhytosanitaryDiagnostics");

        migrationBuilder.DropTable(
            name: "SensorReadings");

        migrationBuilder.DropTable(
            name: "Users");

        migrationBuilder.DropTable(
            name: "IoTNodes");

        migrationBuilder.DropTable(
            name: "LandLots");

        migrationBuilder.DropTable(
            name: "Farms");
    }
}
