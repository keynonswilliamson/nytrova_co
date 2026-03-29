using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Nytrova.Migrations;

/// <summary>
/// After renaming TonightPosts to Plans, SQL Server keeps the primary key name PK_TonightPosts.
/// That blocks creating a new TonightPosts table later (for example if migrations are re-applied)
/// because PK_TonightPosts must be unique. Rename the constraint to PK_Plans.
/// </summary>
public partial class RenamePlansPrimaryKeyConstraint : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql(
            """
            IF EXISTS (
                SELECT 1
                FROM sys.key_constraints kc
                INNER JOIN sys.tables t ON kc.parent_object_id = t.object_id
                WHERE kc.[type] = N'PK'
                  AND kc.[name] = N'PK_TonightPosts'
                  AND t.[name] = N'Plans'
                  AND SCHEMA_NAME(t.[schema_id]) = N'dbo')
            BEGIN
                EXEC sp_rename N'PK_TonightPosts', N'PK_Plans', N'OBJECT';
            END
            """);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql(
            """
            IF EXISTS (
                SELECT 1
                FROM sys.key_constraints kc
                INNER JOIN sys.tables t ON kc.parent_object_id = t.object_id
                WHERE kc.[type] = N'PK'
                  AND kc.[name] = N'PK_Plans'
                  AND t.[name] = N'Plans'
                  AND SCHEMA_NAME(t.[schema_id]) = N'dbo')
            BEGIN
                EXEC sp_rename N'PK_Plans', N'PK_TonightPosts', N'OBJECT';
            END
            """);
    }
}
