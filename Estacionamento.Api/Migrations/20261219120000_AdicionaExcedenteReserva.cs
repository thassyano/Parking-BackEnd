using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Estacionamento.Api.Infrastructure.Data;

#nullable disable

namespace Estacionamento.Api.Migrations
{
    /// <summary>
    /// Marca as reservas presenciais criadas com o dia lotado (excedente de vagas).
    /// Reservas antigas ficam como não excedentes. SQL idempotente, no mesmo estilo das migrations anteriores.
    /// </summary>
    [DbContext(typeof(AppDbContext))]
    [Migration("20261219120000_AdicionaExcedenteReserva")]
    public partial class AdicionaExcedenteReserva : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""ALTER TABLE "Reservas" ADD COLUMN IF NOT EXISTS "Excedente" boolean NOT NULL DEFAULT FALSE;""");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""ALTER TABLE "Reservas" DROP COLUMN IF EXISTS "Excedente";""");
        }
    }
}
