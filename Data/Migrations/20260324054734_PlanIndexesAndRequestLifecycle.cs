using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Nytrova.Migrations;

/// <inheritdoc />
public partial class PlanIndexesAndRequestLifecycle : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql(
            """
            IF EXISTS (
                SELECT 1 FROM sys.indexes i
                INNER JOIN sys.tables t ON i.object_id = t.object_id
                WHERE t.name = N'PlanRequests' AND i.name = N'IX_PlanRequests_PlanId_RequestingUserId')
                DROP INDEX [IX_PlanRequests_PlanId_RequestingUserId] ON [PlanRequests];
            """);

        migrationBuilder.Sql(
            """
            DELETE FROM pr
            FROM PlanRequests pr
            INNER JOIN (
                SELECT Id,
                       ROW_NUMBER() OVER (PARTITION BY PlanId, RequestingUserId ORDER BY Id) AS rn
                FROM PlanRequests
            ) d ON pr.Id = d.Id
            WHERE d.rn > 1;
            """);

        migrationBuilder.Sql(
            """
            IF COL_LENGTH(N'Plans', N'UserId') IS NOT NULL
                EXEC sp_rename N'dbo.Plans.UserId', N'OwnerUserId', N'COLUMN';
            """);

        migrationBuilder.Sql(
            """
            IF COL_LENGTH(N'Plans', N'Date') IS NOT NULL
                EXEC sp_rename N'dbo.Plans.Date', N'PlanDate', N'COLUMN';
            """);

        migrationBuilder.Sql(
            """
            IF COL_LENGTH(N'PlanRequests', N'RespondedAt') IS NULL
                ALTER TABLE [PlanRequests] ADD [RespondedAt] datetime2 NULL;
            """);

        migrationBuilder.Sql(
            """
            ALTER TABLE [Plans] ALTER COLUMN [OwnerUserId] nvarchar(450) NOT NULL;
            """);

        migrationBuilder.Sql(
            """
            IF NOT EXISTS (
                SELECT 1 FROM sys.indexes i
                INNER JOIN sys.tables t ON i.object_id = t.object_id
                WHERE t.name = N'Plans' AND i.name = N'IX_Plans_OwnerUserId')
                CREATE INDEX [IX_Plans_OwnerUserId] ON [Plans] ([OwnerUserId]);

            IF NOT EXISTS (
                SELECT 1 FROM sys.indexes i
                INNER JOIN sys.tables t ON i.object_id = t.object_id
                WHERE t.name = N'Plans' AND i.name = N'IX_Plans_PlanDate')
                CREATE INDEX [IX_Plans_PlanDate] ON [Plans] ([PlanDate]);

            IF NOT EXISTS (
                SELECT 1 FROM sys.indexes i
                INNER JOIN sys.tables t ON i.object_id = t.object_id
                WHERE t.name = N'Plans' AND i.name = N'IX_Plans_Status')
                CREATE INDEX [IX_Plans_Status] ON [Plans] ([Status]);

            IF NOT EXISTS (
                SELECT 1 FROM sys.indexes i
                INNER JOIN sys.tables t ON i.object_id = t.object_id
                WHERE t.name = N'PlanRequests' AND i.name = N'IX_PlanRequests_PlanId_RequestingUserId')
                CREATE UNIQUE INDEX [IX_PlanRequests_PlanId_RequestingUserId]
                ON [PlanRequests] ([PlanId], [RequestingUserId]);
            """);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropIndex(
            name: "IX_PlanRequests_PlanId_RequestingUserId",
            table: "PlanRequests");

        migrationBuilder.DropIndex(
            name: "IX_Plans_OwnerUserId",
            table: "Plans");

        migrationBuilder.DropIndex(
            name: "IX_Plans_PlanDate",
            table: "Plans");

        migrationBuilder.DropIndex(
            name: "IX_Plans_Status",
            table: "Plans");

        migrationBuilder.Sql(
            """
            ALTER TABLE [Plans] ALTER COLUMN [OwnerUserId] nvarchar(max) NOT NULL;
            """);

        migrationBuilder.DropColumn(
            name: "RespondedAt",
            table: "PlanRequests");

        migrationBuilder.RenameColumn(
            name: "PlanDate",
            table: "Plans",
            newName: "Date");

        migrationBuilder.RenameColumn(
            name: "OwnerUserId",
            table: "Plans",
            newName: "UserId");

        migrationBuilder.CreateIndex(
            name: "IX_PlanRequests_PlanId_RequestingUserId",
            table: "PlanRequests",
            columns: new[] { "PlanId", "RequestingUserId" });
    }
}
