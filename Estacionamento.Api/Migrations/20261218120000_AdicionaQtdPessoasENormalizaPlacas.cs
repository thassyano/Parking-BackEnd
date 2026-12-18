using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Estacionamento.Api.Infrastructure.Data;

#nullable disable

namespace Estacionamento.Api.Migrations
{
    /// <summary>
    /// 1) Quantidade de pessoas na reserva (reservas antigas ficam com 1).
    /// 2) Padroniza as placas já gravadas: só letras e números, em maiúsculas (remove espaço, hífen e outros caracteres).
    /// Escrita em SQL idempotente, no mesmo estilo das migrations anteriores.
    /// </summary>
    [DbContext(typeof(AppDbContext))]
    [Migration("20261218120000_AdicionaQtdPessoasENormalizaPlacas")]
    public partial class AdicionaQtdPessoasENormalizaPlacas : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                ALTER TABLE "Reservas" ADD COLUMN IF NOT EXISTS "QtdPessoas" integer NOT NULL DEFAULT 1;

                UPDATE "Reservas"
                SET "PlacaVeiculo" = NULLIF(UPPER(REGEXP_REPLACE("PlacaVeiculo", '[^A-Za-z0-9]', '', 'g')), '')
                WHERE "PlacaVeiculo" IS NOT NULL
                  AND "PlacaVeiculo" !~ '^[A-Z0-9]+$';
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // A padronização das placas não é revertida (o formato antigo não é recuperável).
            migrationBuilder.Sql("""ALTER TABLE "Reservas" DROP COLUMN IF EXISTS "QtdPessoas";""");
        }
    }
}
