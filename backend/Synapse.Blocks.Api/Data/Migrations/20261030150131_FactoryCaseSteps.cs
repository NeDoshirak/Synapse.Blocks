using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Synapse.Blocks.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class FactoryCaseSteps : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_case_content_items_kind_reference",
                table: "case_content_items");

            migrationBuilder.DropCheckConstraint(
                name: "CK_attempt_steps_kind_reference",
                table: "attempt_steps");

            migrationBuilder.AddColumn<Guid>(
                name: "FactoryLevelVersionId",
                table: "case_content_items",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "FactoryLevelVersionId",
                table: "attempt_steps",
                type: "uuid",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_case_content_items_CaseId_FactoryLevelVersionId",
                table: "case_content_items",
                columns: new[] { "CaseId", "FactoryLevelVersionId" },
                unique: true,
                filter: "\"Kind\" = 'factory'");

            migrationBuilder.CreateIndex(
                name: "IX_case_content_items_FactoryLevelVersionId",
                table: "case_content_items",
                column: "FactoryLevelVersionId");

            migrationBuilder.AddCheckConstraint(
                name: "CK_case_content_items_kind_reference",
                table: "case_content_items",
                sql: "(\"Kind\" = 'level' AND \"LevelVersionId\" IS NOT NULL AND \"FactoryLevelVersionId\" IS NULL AND \"MarkdownPageVersionId\" IS NULL) OR (\"Kind\" = 'factory' AND \"LevelVersionId\" IS NULL AND \"FactoryLevelVersionId\" IS NOT NULL AND \"MarkdownPageVersionId\" IS NULL) OR (\"Kind\" = 'markdown' AND \"LevelVersionId\" IS NULL AND \"FactoryLevelVersionId\" IS NULL AND \"MarkdownPageVersionId\" IS NOT NULL)");

            migrationBuilder.CreateIndex(
                name: "IX_attempt_steps_FactoryLevelVersionId",
                table: "attempt_steps",
                column: "FactoryLevelVersionId");

            migrationBuilder.AddCheckConstraint(
                name: "CK_attempt_steps_kind_reference",
                table: "attempt_steps",
                sql: "(\"Kind\" = 'level' AND \"LevelVersionId\" IS NOT NULL AND \"FactoryLevelVersionId\" IS NULL AND \"MarkdownPageVersionId\" IS NULL AND \"Markdown\" IS NULL) OR (\"Kind\" = 'factory' AND \"LevelVersionId\" IS NULL AND \"FactoryLevelVersionId\" IS NOT NULL AND \"MarkdownPageVersionId\" IS NULL AND \"Markdown\" IS NULL) OR (\"Kind\" = 'markdown' AND \"LevelVersionId\" IS NULL AND \"FactoryLevelVersionId\" IS NULL AND \"MarkdownPageVersionId\" IS NOT NULL AND \"Markdown\" IS NOT NULL)");

            migrationBuilder.AddForeignKey(
                name: "FK_attempt_steps_factory_level_versions_FactoryLevelVersionId",
                table: "attempt_steps",
                column: "FactoryLevelVersionId",
                principalTable: "factory_level_versions",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_case_content_items_factory_level_versions_FactoryLevelVersi~",
                table: "case_content_items",
                column: "FactoryLevelVersionId",
                principalTable: "factory_level_versions",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_attempt_steps_factory_level_versions_FactoryLevelVersionId",
                table: "attempt_steps");

            migrationBuilder.DropForeignKey(
                name: "FK_case_content_items_factory_level_versions_FactoryLevelVersi~",
                table: "case_content_items");

            migrationBuilder.DropIndex(
                name: "IX_case_content_items_CaseId_FactoryLevelVersionId",
                table: "case_content_items");

            migrationBuilder.DropIndex(
                name: "IX_case_content_items_FactoryLevelVersionId",
                table: "case_content_items");

            migrationBuilder.DropCheckConstraint(
                name: "CK_case_content_items_kind_reference",
                table: "case_content_items");

            migrationBuilder.DropIndex(
                name: "IX_attempt_steps_FactoryLevelVersionId",
                table: "attempt_steps");

            migrationBuilder.DropCheckConstraint(
                name: "CK_attempt_steps_kind_reference",
                table: "attempt_steps");

            migrationBuilder.DropColumn(
                name: "FactoryLevelVersionId",
                table: "case_content_items");

            migrationBuilder.DropColumn(
                name: "FactoryLevelVersionId",
                table: "attempt_steps");

            migrationBuilder.AddCheckConstraint(
                name: "CK_case_content_items_kind_reference",
                table: "case_content_items",
                sql: "(\"Kind\" = 'level' AND \"LevelVersionId\" IS NOT NULL AND \"MarkdownPageVersionId\" IS NULL) OR (\"Kind\" = 'markdown' AND \"LevelVersionId\" IS NULL AND \"MarkdownPageVersionId\" IS NOT NULL)");

            migrationBuilder.AddCheckConstraint(
                name: "CK_attempt_steps_kind_reference",
                table: "attempt_steps",
                sql: "(\"Kind\" = 'level' AND \"LevelVersionId\" IS NOT NULL AND \"MarkdownPageVersionId\" IS NULL AND \"Markdown\" IS NULL) OR (\"Kind\" = 'markdown' AND \"LevelVersionId\" IS NULL AND \"MarkdownPageVersionId\" IS NOT NULL AND \"Markdown\" IS NOT NULL)");
        }
    }
}
