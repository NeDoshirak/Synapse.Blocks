using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Synapse.Blocks.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class FactorySeedIdentity : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "SeedKey",
                table: "teacher_cases",
                type: "character varying(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "SeedKey",
                table: "factory_teacher_levels",
                type: "character varying(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.Sql("""
                WITH ranked AS (
                    SELECT "Id",
                        CASE "Title"
                            WHEN 'Первая плавка' THEN 'factory-starter-1'
                            WHEN 'Обходной маршрут' THEN 'factory-starter-2'
                            WHEN 'Сборка шестерён' THEN 'factory-starter-3'
                            WHEN 'Электронная деталь' THEN 'factory-starter-4'
                            WHEN 'Разделительный цех' THEN 'factory-starter-5'
                            WHEN 'Лаборатория материалов' THEN 'factory-starter-6'
                        END AS "SeedKey",
                        ROW_NUMBER() OVER (PARTITION BY "OwnerId", "Title" ORDER BY "CreatedAt", "Id") AS "Rank"
                    FROM "factory_teacher_levels"
                    WHERE "SeedKey" IS NULL
                      AND "Title" IN (
                        'Первая плавка', 'Обходной маршрут', 'Сборка шестерён',
                        'Электронная деталь', 'Разделительный цех', 'Лаборатория материалов')
                )
                UPDATE "factory_teacher_levels" AS level
                SET "SeedKey" = ranked."SeedKey"
                FROM ranked
                WHERE level."Id" = ranked."Id" AND ranked."Rank" = 1;
                """);

            migrationBuilder.Sql("""
                WITH ranked AS (
                    SELECT "Id", 'factory-demo-main' AS "SeedKey",
                        ROW_NUMBER() OVER (PARTITION BY "OwnerId" ORDER BY "CreatedAt", "Id") AS "Rank"
                    FROM "teacher_cases"
                    WHERE "SeedKey" IS NULL
                      AND "CaseType" = 'orderedLevels'
                      AND "Title" = 'Инженерный факультет: производственные цепочки'
                )
                UPDATE "teacher_cases" AS teacher_case
                SET "SeedKey" = ranked."SeedKey"
                FROM ranked
                WHERE teacher_case."Id" = ranked."Id" AND ranked."Rank" = 1;
                """);

            migrationBuilder.Sql("""
                WITH ranked AS (
                    SELECT "Id", 'factory-demo-advanced' AS "SeedKey",
                        ROW_NUMBER() OVER (PARTITION BY "OwnerId" ORDER BY "CreatedAt", "Id") AS "Rank"
                    FROM "teacher_cases"
                    WHERE "SeedKey" IS NULL
                      AND "CaseType" = 'orderedLevels'
                      AND "Title" = 'Инженерный факультет: маршруты и оборудование'
                )
                UPDATE "teacher_cases" AS teacher_case
                SET "SeedKey" = ranked."SeedKey"
                FROM ranked
                WHERE teacher_case."Id" = ranked."Id" AND ranked."Rank" = 1;
                """);

            migrationBuilder.CreateIndex(
                name: "IX_teacher_cases_OwnerId_SeedKey",
                table: "teacher_cases",
                columns: new[] { "OwnerId", "SeedKey" },
                unique: true,
                filter: "\"SeedKey\" IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_factory_teacher_levels_OwnerId_SeedKey",
                table: "factory_teacher_levels",
                columns: new[] { "OwnerId", "SeedKey" },
                unique: true,
                filter: "\"SeedKey\" IS NOT NULL");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_teacher_cases_OwnerId_SeedKey",
                table: "teacher_cases");

            migrationBuilder.DropIndex(
                name: "IX_factory_teacher_levels_OwnerId_SeedKey",
                table: "factory_teacher_levels");

            migrationBuilder.DropColumn(
                name: "SeedKey",
                table: "teacher_cases");

            migrationBuilder.DropColumn(
                name: "SeedKey",
                table: "factory_teacher_levels");
        }
    }
}
