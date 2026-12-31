using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MyBlog.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddPostShowCover : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "ShowCover",
                table: "Posts",
                type: "bit",
                nullable: false,
                defaultValue: true); // existing posts keep showing their cover
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "ShowCover",
                table: "Posts");
        }
    }
}
