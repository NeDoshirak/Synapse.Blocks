using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Synapse.Blocks.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class FactoryLevelCatalog : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "factory_level_versions",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    FactoryLevelId = table.Column<Guid>(type: "uuid", nullable: false),
                    Version = table.Column<int>(type: "integer", nullable: false),
                    Title = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    DefinitionJson = table.Column<string>(type: "jsonb", nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_factory_level_versions", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "factory_teacher_levels",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    OwnerId = table.Column<string>(type: "text", nullable: false),
                    Title = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    CurrentVersionId = table.Column<Guid>(type: "uuid", nullable: true),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_factory_teacher_levels", x => x.Id);
                    table.ForeignKey(
                        name: "FK_factory_teacher_levels_AspNetUsers_OwnerId",
                        column: x => x.OwnerId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_factory_teacher_levels_factory_level_versions_CurrentVersio~",
                        column: x => x.CurrentVersionId,
                        principalTable: "factory_level_versions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_factory_level_versions_FactoryLevelId_Version",
                table: "factory_level_versions",
                columns: new[] { "FactoryLevelId", "Version" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_factory_teacher_levels_CurrentVersionId",
                table: "factory_teacher_levels",
                column: "CurrentVersionId");

            migrationBuilder.CreateIndex(
                name: "IX_factory_teacher_levels_OwnerId",
                table: "factory_teacher_levels",
                column: "OwnerId");

            migrationBuilder.AddForeignKey(
                name: "FK_factory_level_versions_factory_teacher_levels_FactoryLevelId",
                table: "factory_level_versions",
                column: "FactoryLevelId",
                principalTable: "factory_teacher_levels",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_factory_level_versions_factory_teacher_levels_FactoryLevelId",
                table: "factory_level_versions");

            migrationBuilder.DropTable(
                name: "factory_teacher_levels");

            migrationBuilder.DropTable(
                name: "factory_level_versions");
        }
    }
}
