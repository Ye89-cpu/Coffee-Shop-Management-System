
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CoffeeShopTestDb.Data.Migrations.Business
{
    public partial class BusinessBaseline : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Existing database schema is already created.
            // This migration only establishes the EF Core baseline.
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Intentionally empty.
            // Do not delete existing business tables.
        }
    }
}
