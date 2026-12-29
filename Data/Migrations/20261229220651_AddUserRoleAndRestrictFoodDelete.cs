using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CalorieTracker.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddUserRoleAndRestrictFoodDelete : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Consumptions_Foods_FoodId",
                table: "Consumptions");

            migrationBuilder.AddColumn<string>(
                name: "Role",
                table: "Users",
                type: "nvarchar(32)",
                maxLength: 32,
                nullable: false,
                defaultValue: "User");

            migrationBuilder.AddForeignKey(
                name: "FK_Consumptions_Foods_FoodId",
                table: "Consumptions",
                column: "FoodId",
                principalTable: "Foods",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Consumptions_Foods_FoodId",
                table: "Consumptions");

            migrationBuilder.DropColumn(
                name: "Role",
                table: "Users");

            migrationBuilder.AddForeignKey(
                name: "FK_Consumptions_Foods_FoodId",
                table: "Consumptions",
                column: "FoodId",
                principalTable: "Foods",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }
    }
}
