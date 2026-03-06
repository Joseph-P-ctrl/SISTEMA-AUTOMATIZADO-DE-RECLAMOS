using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SistemaReclamos.Migrations
{
    /// <inheritdoc />
    public partial class ExpandirModeloProcesoReclamos : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "Estado",
                table: "Reclamos",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<decimal>(
                name: "MontoRefacturado",
                table: "Reclamos",
                type: "decimal(18,2)",
                precision: 18,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<string>(
                name: "Resolutor",
                table: "Reclamos",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "ResultadoFinal",
                table: "Reclamos",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "TipoReclamo",
                table: "Reclamos",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<bool>(
                name: "ActaGenerada",
                table: "OrdenesTrabajo",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<DateTime>(
                name: "FechaVisita",
                table: "OrdenesTrabajo",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "LecturaTomada",
                table: "OrdenesTrabajo",
                type: "decimal(18,2)",
                precision: 18,
                scale: 2,
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "CambioMedidor",
                table: "HistoricosConsumo",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<decimal>(
                name: "Lectura",
                table: "HistoricosConsumo",
                type: "decimal(18,2)",
                precision: 18,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<string>(
                name: "MedidorTipo",
                table: "HistoricosConsumo",
                type: "nvarchar(30)",
                maxLength: 30,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "TipoLectura",
                table: "HistoricosConsumo",
                type: "nvarchar(30)",
                maxLength: 30,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<bool>(
                name: "ErrorDetectado",
                table: "EvaluacionesReclamo",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<decimal>(
                name: "PromedioCalculado",
                table: "EvaluacionesReclamo",
                type: "decimal(18,2)",
                precision: 18,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<string>(
                name: "ReglaVersion",
                table: "EvaluacionesReclamo",
                type: "nvarchar(30)",
                maxLength: 30,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<bool>(
                name: "RequiereContraste",
                table: "EvaluacionesReclamo",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "SuperaCuarentaPorciento",
                table: "EvaluacionesReclamo",
                type: "bit",
                nullable: false,
                defaultValue: false);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Estado",
                table: "Reclamos");

            migrationBuilder.DropColumn(
                name: "MontoRefacturado",
                table: "Reclamos");

            migrationBuilder.DropColumn(
                name: "Resolutor",
                table: "Reclamos");

            migrationBuilder.DropColumn(
                name: "ResultadoFinal",
                table: "Reclamos");

            migrationBuilder.DropColumn(
                name: "TipoReclamo",
                table: "Reclamos");

            migrationBuilder.DropColumn(
                name: "ActaGenerada",
                table: "OrdenesTrabajo");

            migrationBuilder.DropColumn(
                name: "FechaVisita",
                table: "OrdenesTrabajo");

            migrationBuilder.DropColumn(
                name: "LecturaTomada",
                table: "OrdenesTrabajo");

            migrationBuilder.DropColumn(
                name: "CambioMedidor",
                table: "HistoricosConsumo");

            migrationBuilder.DropColumn(
                name: "Lectura",
                table: "HistoricosConsumo");

            migrationBuilder.DropColumn(
                name: "MedidorTipo",
                table: "HistoricosConsumo");

            migrationBuilder.DropColumn(
                name: "TipoLectura",
                table: "HistoricosConsumo");

            migrationBuilder.DropColumn(
                name: "ErrorDetectado",
                table: "EvaluacionesReclamo");

            migrationBuilder.DropColumn(
                name: "PromedioCalculado",
                table: "EvaluacionesReclamo");

            migrationBuilder.DropColumn(
                name: "ReglaVersion",
                table: "EvaluacionesReclamo");

            migrationBuilder.DropColumn(
                name: "RequiereContraste",
                table: "EvaluacionesReclamo");

            migrationBuilder.DropColumn(
                name: "SuperaCuarentaPorciento",
                table: "EvaluacionesReclamo");
        }
    }
}
