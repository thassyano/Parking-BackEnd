using Microsoft.EntityFrameworkCore;
using Estacionamento.Api.Domain.Entities;

namespace Estacionamento.Api.Infrastructure.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
    {
    }

    public DbSet<Admin> Admins { get; set; }
    public DbSet<Preco> Precos { get; set; }
    public DbSet<Reserva> Reservas { get; set; }
    public DbSet<ConfiguracaoEstacionamento> Configuracoes { get; set; }
    public DbSet<LogAtividade> LogsAtividade { get; set; }
    public DbSet<BloqueioReserva> BloqueiosReserva { get; set; }

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        configurationBuilder.Properties<DateTime>()
            .HaveColumnType("timestamp without time zone");
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<Admin>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Usuario).IsRequired().HasMaxLength(50);
            entity.Property(e => e.SenhaHash).IsRequired().HasMaxLength(255);
            entity.Property(e => e.Email).HasMaxLength(100);
            entity.Property(e => e.Nome).HasMaxLength(100);
            entity.Property(e => e.Perfil).HasConversion<string>().HasMaxLength(20);
            entity.HasIndex(e => e.Usuario).IsUnique();
            entity.HasIndex(e => e.Email).IsUnique();
        });

        modelBuilder.Entity<Preco>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.ValorHorasAdicionaisAte6h).HasPrecision(18, 2);
            entity.Property(e => e.ValorHorasAdicionaisAte12h).HasPrecision(18, 2);
            entity.Property(e => e.ValorDiaria).HasPrecision(18, 2);
            entity.Property(e => e.DescontoPixDinheiro).HasPrecision(18, 2);
            entity.Property(e => e.TipoVaga).HasConversion<string>().HasMaxLength(20);
        });

        modelBuilder.Entity<Reserva>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.NomeCliente).IsRequired().HasMaxLength(100);
            entity.Property(e => e.TelefoneCliente).IsRequired().HasMaxLength(20);
            entity.Property(e => e.CpfCliente).HasMaxLength(14);
            entity.Property(e => e.PlacaVeiculo).HasMaxLength(10);
            entity.Property(e => e.MarcaVeiculo).HasMaxLength(50);
            entity.Property(e => e.ModeloVeiculo).HasMaxLength(50);
            entity.Property(e => e.CorVeiculo).HasMaxLength(30);
            entity.Property(e => e.ValorDiaria).HasPrecision(18, 2);
            entity.Property(e => e.ValorTotal).HasPrecision(18, 2);
            entity.Property(e => e.DescontoAplicado).HasPrecision(18, 2);
            entity.Property(e => e.ValorFinal).HasPrecision(18, 2);
            entity.Property(e => e.ValorTraslado).HasPrecision(18, 2);
            entity.Property(e => e.TipoVaga).HasConversion<string>().HasMaxLength(20);
            entity.Property(e => e.Status).HasConversion<string>().HasMaxLength(30);
            entity.Property(e => e.FormaPagamento).HasConversion<string>().HasMaxLength(20);
            entity.Property(e => e.Origem).HasConversion<string>().HasMaxLength(20);
            entity.Property(e => e.Observacoes).HasMaxLength(500);
            entity.Property(e => e.ConfirmacaoToken).IsRequired();

            entity.HasIndex(e => e.DataEntrada);
            entity.HasIndex(e => e.Status);
            entity.HasIndex(e => e.ConfirmacaoToken).IsUnique();
        });

        modelBuilder.Entity<BloqueioReserva>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Motivo).HasMaxLength(200);
            entity.Property(e => e.CriadoPor).HasMaxLength(50);
            entity.Property(e => e.TipoVaga).HasConversion<string>().HasMaxLength(20);
            entity.HasIndex(e => new { e.Ativo, e.DataInicio, e.DataFim });
        });

        modelBuilder.Entity<ConfiguracaoEstacionamento>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.NomeEstacionamento).HasMaxLength(200);
            entity.Property(e => e.Endereco).HasMaxLength(300);
            entity.Property(e => e.Contato).HasMaxLength(20);
            entity.Property(e => e.Cnpj).HasMaxLength(20);
            entity.Property(e => e.ValorTraslado).HasPrecision(18, 2);
            entity.Property(e => e.TelefoneWhatsApp).HasMaxLength(20);
            entity.Property(e => e.MensagemWhatsApp).HasMaxLength(1000);
            entity.Property(e => e.EvolutionApiUrl).HasMaxLength(500);
            entity.Property(e => e.EvolutionApiKey).HasMaxLength(200);
            entity.Property(e => e.EvolutionInstanceName).HasMaxLength(100);
            entity.Property(e => e.UrlConfirmacaoFrontend).HasMaxLength(500);
        });

        modelBuilder.Entity<LogAtividade>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.AdminUsuario).HasMaxLength(50);
            entity.Property(e => e.Acao).IsRequired().HasMaxLength(50);
            entity.Property(e => e.Entidade).HasMaxLength(50);
            entity.Property(e => e.Detalhes).IsRequired().HasMaxLength(500);
            entity.Property(e => e.Origem).IsRequired().HasMaxLength(30);
            entity.HasIndex(e => e.DataHora);
            entity.HasIndex(e => e.Acao);
        });
    }
}
