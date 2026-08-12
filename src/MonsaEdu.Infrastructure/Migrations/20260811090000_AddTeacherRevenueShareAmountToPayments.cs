using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MonsaEdu.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddTeacherRevenueShareAmountToPayments : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<decimal>(
                name: "TeacherRevenueShareAmount",
                table: "Payments",
                type: "numeric(10,2)",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "TeacherRevenueShareAmount",
                table: "Payments");
        }
    }
}
