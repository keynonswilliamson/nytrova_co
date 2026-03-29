using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Nytrova.Migrations;

/// <inheritdoc />
public partial class NytrovaMvpConsolidated : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<int>(
            name: "Age",
            table: "AspNetUsers",
            type: "int",
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "Bio",
            table: "AspNetUsers",
            type: "nvarchar(2000)",
            maxLength: 2000,
            nullable: false,
            defaultValue: "");

        migrationBuilder.AddColumn<string>(
            name: "City",
            table: "AspNetUsers",
            type: "nvarchar(120)",
            maxLength: 120,
            nullable: false,
            defaultValue: "");

        migrationBuilder.AddColumn<string>(
            name: "FirstName",
            table: "AspNetUsers",
            type: "nvarchar(120)",
            maxLength: 120,
            nullable: false,
            defaultValue: "");

        migrationBuilder.AddColumn<string>(
            name: "Interests",
            table: "AspNetUsers",
            type: "nvarchar(512)",
            maxLength: 512,
            nullable: false,
            defaultValue: "");

        migrationBuilder.AddColumn<string>(
            name: "PhotoUrl",
            table: "AspNetUsers",
            type: "nvarchar(512)",
            maxLength: 512,
            nullable: true);

        migrationBuilder.AddColumn<bool>(
            name: "ProfileComplete",
            table: "AspNetUsers",
            type: "bit",
            nullable: false,
            defaultValue: false);

        migrationBuilder.AddColumn<string>(
            name: "State",
            table: "AspNetUsers",
            type: "nvarchar(64)",
            maxLength: 64,
            nullable: false,
            defaultValue: "");

        migrationBuilder.AddColumn<string>(
            name: "Vibe",
            table: "AspNetUsers",
            type: "nvarchar(128)",
            maxLength: 128,
            nullable: false,
            defaultValue: "");

        migrationBuilder.Sql(
            """
            UPDATE u
            SET
                FirstName = p.FirstName,
                City = p.City,
                [State] = p.[State],
                Bio = p.Bio,
                Interests = p.Interests,
                Vibe = p.PreferredVibe,
                PhotoUrl = p.PhotoUrl,
                Age = CASE
                    WHEN TRY_CONVERT(int, LEFT(LTRIM(p.AgeRange), 2)) BETWEEN 18 AND 120
                    THEN TRY_CONVERT(int, LEFT(LTRIM(p.AgeRange), 2))
                    ELSE NULL
                END
            FROM AspNetUsers u
            INNER JOIN UserProfiles p ON u.Id = p.UserId
            """);

        migrationBuilder.DropTable(
            name: "UserProfiles");

        migrationBuilder.DropForeignKey(
            name: "FK_JoinRequests_TonightPosts_TonightPostId",
            table: "JoinRequests");

        migrationBuilder.DropForeignKey(
            name: "FK_MockItinerarySteps_TonightPosts_TonightPostId",
            table: "MockItinerarySteps");

        migrationBuilder.RenameTable(
            name: "TonightPosts",
            newName: "Plans");

        migrationBuilder.RenameTable(
            name: "JoinRequests",
            newName: "PlanRequests");

        migrationBuilder.RenameColumn(
            name: "TonightPostId",
            table: "PlanRequests",
            newName: "PlanId");

        migrationBuilder.RenameIndex(
            name: "IX_JoinRequests_TonightPostId_RequestingUserId",
            table: "PlanRequests",
            newName: "IX_PlanRequests_PlanId_RequestingUserId");

        migrationBuilder.RenameColumn(
            name: "TonightPostId",
            table: "MockItinerarySteps",
            newName: "PlanId");

        migrationBuilder.RenameIndex(
            name: "IX_MockItinerarySteps_TonightPostId",
            table: "MockItinerarySteps",
            newName: "IX_MockItinerarySteps_PlanId");

        migrationBuilder.AddForeignKey(
            name: "FK_PlanRequests_Plans_PlanId",
            table: "PlanRequests",
            column: "PlanId",
            principalTable: "Plans",
            principalColumn: "Id",
            onDelete: ReferentialAction.Cascade);

        migrationBuilder.AddForeignKey(
            name: "FK_MockItinerarySteps_Plans_PlanId",
            table: "MockItinerarySteps",
            column: "PlanId",
            principalTable: "Plans",
            principalColumn: "Id",
            onDelete: ReferentialAction.Cascade);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropForeignKey(
            name: "FK_MockItinerarySteps_Plans_PlanId",
            table: "MockItinerarySteps");

        migrationBuilder.DropForeignKey(
            name: "FK_PlanRequests_Plans_PlanId",
            table: "PlanRequests");

        migrationBuilder.RenameIndex(
            name: "IX_MockItinerarySteps_PlanId",
            table: "MockItinerarySteps",
            newName: "IX_MockItinerarySteps_TonightPostId");

        migrationBuilder.RenameColumn(
            name: "PlanId",
            table: "MockItinerarySteps",
            newName: "TonightPostId");

        migrationBuilder.RenameIndex(
            name: "IX_PlanRequests_PlanId_RequestingUserId",
            table: "PlanRequests",
            newName: "IX_JoinRequests_TonightPostId_RequestingUserId");

        migrationBuilder.RenameColumn(
            name: "PlanId",
            table: "PlanRequests",
            newName: "TonightPostId");

        migrationBuilder.RenameTable(
            name: "PlanRequests",
            newName: "JoinRequests");

        migrationBuilder.RenameTable(
            name: "Plans",
            newName: "TonightPosts");

        migrationBuilder.AddForeignKey(
            name: "FK_MockItinerarySteps_TonightPosts_TonightPostId",
            table: "MockItinerarySteps",
            column: "TonightPostId",
            principalTable: "TonightPosts",
            principalColumn: "Id",
            onDelete: ReferentialAction.Cascade);

        migrationBuilder.AddForeignKey(
            name: "FK_JoinRequests_TonightPosts_TonightPostId",
            table: "JoinRequests",
            column: "TonightPostId",
            principalTable: "TonightPosts",
            principalColumn: "Id",
            onDelete: ReferentialAction.Cascade);

        migrationBuilder.CreateTable(
            name: "UserProfiles",
            columns: table => new
            {
                Id = table.Column<int>(type: "int", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                UserId = table.Column<string>(type: "nvarchar(450)", nullable: false),
                FirstName = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
                AgeRange = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                City = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
                State = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                Bio = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: false),
                Interests = table.Column<string>(type: "nvarchar(512)", maxLength: 512, nullable: false),
                PreferredVibe = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: false),
                FavoriteDateStyle = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: false),
                BudgetComfortLevel = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: false),
                PhotoUrl = table.Column<string>(type: "nvarchar(512)", maxLength: 512, nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_UserProfiles", x => x.Id);
            });

        migrationBuilder.CreateIndex(
            name: "IX_UserProfiles_UserId",
            table: "UserProfiles",
            column: "UserId",
            unique: true);

        migrationBuilder.Sql(
            """
            INSERT INTO UserProfiles (UserId, FirstName, AgeRange, City, State, Bio, Interests, PreferredVibe, FavoriteDateStyle, BudgetComfortLevel, PhotoUrl)
            SELECT
                Id,
                FirstName,
                CASE WHEN Age IS NOT NULL THEN CONCAT(CAST(Age AS nvarchar(10)), N'+') ELSE N'' END,
                City,
                [State],
                Bio,
                Interests,
                Vibe,
                N'',
                N'',
                PhotoUrl
            FROM AspNetUsers
            WHERE FirstName <> N'' OR City <> N''
            """);

        migrationBuilder.DropColumn(
            name: "Age",
            table: "AspNetUsers");

        migrationBuilder.DropColumn(
            name: "Bio",
            table: "AspNetUsers");

        migrationBuilder.DropColumn(
            name: "City",
            table: "AspNetUsers");

        migrationBuilder.DropColumn(
            name: "FirstName",
            table: "AspNetUsers");

        migrationBuilder.DropColumn(
            name: "Interests",
            table: "AspNetUsers");

        migrationBuilder.DropColumn(
            name: "PhotoUrl",
            table: "AspNetUsers");

        migrationBuilder.DropColumn(
            name: "ProfileComplete",
            table: "AspNetUsers");

        migrationBuilder.DropColumn(
            name: "State",
            table: "AspNetUsers");

        migrationBuilder.DropColumn(
            name: "Vibe",
            table: "AspNetUsers");
    }
}
