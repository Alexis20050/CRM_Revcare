using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CRM.infrastructure.Migrations.TenantCrmDb
{
    /// <inheritdoc />
    public partial class AddCustomerFirstAndLastName : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "FirstName",
                table: "Customers",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "LastName",
                table: "Customers",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "");

            migrationBuilder.Sql(@"
UPDATE Customers
SET
    FirstName = CASE
        WHEN CHARINDEX(' ', LTRIM(RTRIM(FullName))) > 0
        THEN LTRIM(RTRIM(LEFT(LTRIM(RTRIM(FullName)), LEN(LTRIM(RTRIM(FullName))) - CHARINDEX(' ', REVERSE(LTRIM(RTRIM(FullName)))))))
        ELSE LTRIM(RTRIM(FullName))
    END,
    LastName = CASE
        WHEN CHARINDEX(' ', LTRIM(RTRIM(FullName))) > 0
        THEN LTRIM(RTRIM(RIGHT(LTRIM(RTRIM(FullName)), CHARINDEX(' ', REVERSE(LTRIM(RTRIM(FullName)))) - 1)))
        ELSE N''
    END
WHERE (FirstName = N'' OR FirstName IS NULL) AND FullName IS NOT NULL AND LTRIM(RTRIM(FullName)) <> N'';");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "FirstName",
                table: "Customers");

            migrationBuilder.DropColumn(
                name: "LastName",
                table: "Customers");
        }
    }
}
