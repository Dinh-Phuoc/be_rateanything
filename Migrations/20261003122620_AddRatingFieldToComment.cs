using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace be_rateanything.Migrations
{
    /// <inheritdoc />
    public partial class AddRatingFieldToComment : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "Rating",
                table: "PostComments",
                type: "int",
                nullable: false,
                defaultValue: 0);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Rating",
                table: "PostComments");
        }
    }
}
