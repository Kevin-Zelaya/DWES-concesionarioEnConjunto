using System.Diagnostics.CodeAnalysis;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace APIAlquilerVehiculos.Migrations
{
    /// <inheritdoc />
    [ExcludeFromCodeCoverage]
    public partial class AddImages2 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Imagenes_Albums_AlbumId",
                table: "Imagenes");

            migrationBuilder.DropForeignKey(
                name: "FK_Vehiculos_Albums_Imagenes",
                table: "Vehiculos");

            migrationBuilder.RenameColumn(
                name: "Imagenes",
                table: "Vehiculos",
                newName: "AlbumId");

            migrationBuilder.RenameIndex(
                name: "IX_Vehiculos_Imagenes",
                table: "Vehiculos",
                newName: "IX_Vehiculos_AlbumId");

            migrationBuilder.AlterColumn<long>(
                name: "AlbumId",
                table: "Imagenes",
                type: "bigint",
                nullable: false,
                defaultValue: 0L,
                oldClrType: typeof(long),
                oldType: "bigint",
                oldNullable: true);

            migrationBuilder.AddForeignKey(
                name: "FK_Imagenes_Albums_AlbumId",
                table: "Imagenes",
                column: "AlbumId",
                principalTable: "Albums",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_Vehiculos_Albums_AlbumId",
                table: "Vehiculos",
                column: "AlbumId",
                principalTable: "Albums",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Imagenes_Albums_AlbumId",
                table: "Imagenes");

            migrationBuilder.DropForeignKey(
                name: "FK_Vehiculos_Albums_AlbumId",
                table: "Vehiculos");

            migrationBuilder.RenameColumn(
                name: "AlbumId",
                table: "Vehiculos",
                newName: "Imagenes");

            migrationBuilder.RenameIndex(
                name: "IX_Vehiculos_AlbumId",
                table: "Vehiculos",
                newName: "IX_Vehiculos_Imagenes");

            migrationBuilder.AlterColumn<long>(
                name: "AlbumId",
                table: "Imagenes",
                type: "bigint",
                nullable: true,
                oldClrType: typeof(long),
                oldType: "bigint");

            migrationBuilder.AddForeignKey(
                name: "FK_Imagenes_Albums_AlbumId",
                table: "Imagenes",
                column: "AlbumId",
                principalTable: "Albums",
                principalColumn: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_Vehiculos_Albums_Imagenes",
                table: "Vehiculos",
                column: "Imagenes",
                principalTable: "Albums",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }
    }
}
