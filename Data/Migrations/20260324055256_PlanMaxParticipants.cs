using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Nytrova.Migrations;

/// <inheritdoc />
public partial class PlanMaxParticipants : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<int>(
            name: "MaxParticipants",
            table: "Plans",
            type: "int",
            nullable: false,
            defaultValue: 1);

        migrationBuilder.Sql(
            """
            UPDATE [Plans] SET [MaxParticipants] = 6 WHERE [IsGroupOpen] = 1;
            """);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(
            name: "MaxParticipants",
            table: "Plans");
    }
}
