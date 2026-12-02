using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using OneClickEcho.Persistence;

#nullable disable

namespace OneClickEcho.Persistence.Migrations
{
    [DbContext(typeof(ApplicationDbContext))]
    [Migration("20261202130000_AddApiMessageIsViberReceivable")]
    /// <inheritdoc />
    public partial class AddApiMessageIsViberReceivable : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "is_viber_receivable",
                table: "api_messages",
                type: "boolean",
                nullable: false,
                defaultValue: false);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "is_viber_receivable",
                table: "api_messages");
        }
    }
}
