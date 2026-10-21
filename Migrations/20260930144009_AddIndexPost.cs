using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace be_rateanything.Migrations
{
    /// <inheritdoc />
    public partial class AddIndexPost : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Posts_DeletedAt_CreatedAt",
                table: "Posts");

            migrationBuilder.CreateIndex(
                name: "IX_Posts_Id_CreatedAt",
                table: "Posts",
                columns: new[] { "Id", "CreatedAt" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Posts_Id_CreatedAt",
                table: "Posts");

            migrationBuilder.CreateIndex(
                name: "IX_Posts_DeletedAt_CreatedAt",
                table: "Posts",
                columns: new[] { "DeletedAt", "CreatedAt" });
        }
    }
}
