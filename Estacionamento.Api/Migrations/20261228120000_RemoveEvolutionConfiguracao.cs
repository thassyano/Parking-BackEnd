using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Estacionamento.Api.Infrastructure.Data;

#nullable disable

namespace Estacionamento.Api.Migrations
{
    /// <summary>
    /// O envio ativo de confirmações passa a ser feito só pela WhatsApp Cloud API (Meta), configurada por variáveis de ambiente.
    /// Remove da configuração as colunas da Evolution API (URL, chave e instância), que não são mais usadas.
    /// SQL idempotente, no mesmo estilo das migrations anteriores.
    /// </summary>
    [DbContext(typeof(AppDbContext))]
    [Migration("20261228120000_RemoveEvolutionConfiguracao")]
    public partial class RemoveEvolutionConfiguracao : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""ALTER TABLE "Configuracoes" DROP COLUMN IF EXISTS "EvolutionApiUrl";""");
            migrationBuilder.Sql("""ALTER TABLE "Configuracoes" DROP COLUMN IF EXISTS "EvolutionApiKey";""");
            migrationBuilder.Sql("""ALTER TABLE "Configuracoes" DROP COLUMN IF EXISTS "EvolutionInstanceName";""");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""ALTER TABLE "Configuracoes" ADD COLUMN IF NOT EXISTS "EvolutionApiUrl" character varying(500);""");
            migrationBuilder.Sql("""ALTER TABLE "Configuracoes" ADD COLUMN IF NOT EXISTS "EvolutionApiKey" character varying(200);""");
            migrationBuilder.Sql("""ALTER TABLE "Configuracoes" ADD COLUMN IF NOT EXISTS "EvolutionInstanceName" character varying(100);""");
        }
    }
}
