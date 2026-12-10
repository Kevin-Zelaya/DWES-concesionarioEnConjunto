using System.Diagnostics.CodeAnalysis;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace APIAlquilerVehiculos.Migrations
{
    /// <inheritdoc />
    [ExcludeFromCodeCoverage]
    public partial class MergeAndResold : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<string>(
                name: "VehiculoId",
                table: "Reservas",
                type: "character varying(11)",
                nullable: true,
                oldClrType: typeof(string),
                oldType: "character varying(11)");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<string>(
                name: "VehiculoId",
                table: "Reservas",
                type: "character varying(11)",
                nullable: false,
                defaultValue: "",
                oldClrType: typeof(string),
                oldType: "character varying(11)",
                oldNullable: true);
        }
    }
}
