using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Estacionamento.Api.Infrastructure.Data;

#nullable disable

namespace Estacionamento.Api.Migrations
{
    /// <summary>
    /// Permite bloquear as reservas online de um tipo de vaga só (Coberta ou Descoberta).
    /// Coluna opcional: bloqueios já existentes ficam sem tipo e continuam valendo para todas as vagas.
    /// SQL idempotente, no mesmo estilo das migrations anteriores.
    /// </summary>
    [DbContext(typeof(AppDbContext))]
    [Migration("20261222120000_AdicionaTipoVagaBloqueioReserva")]
    public partial class AdicionaTipoVagaBloqueioReserva : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""ALTER TABLE "BloqueiosReserva" ADD COLUMN IF NOT EXISTS "TipoVaga" character varying(20);""");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""ALTER TABLE "BloqueiosReserva" DROP COLUMN IF EXISTS "TipoVaga";""");
        }
    }
}
