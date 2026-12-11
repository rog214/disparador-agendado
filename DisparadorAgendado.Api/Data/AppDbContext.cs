using DisparadorAgendado.Api.Entities;
using Microsoft.EntityFrameworkCore;

namespace DisparadorAgendado.Api.Data;

public sealed class AppDbContext(DbContextOptions<AppDbContext> opcoes) : DbContext(opcoes)
{
    public DbSet<SiteAgendado> Sites => Set<SiteAgendado>();
    public DbSet<ConfiguracaoSistema> Configuracoes => Set<ConfiguracaoSistema>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<SiteAgendado>(entidade =>
        {
            entidade.ToTable("SitesAgendados");
            entidade.HasKey(s => s.Id);

            entidade.Property(s => s.Url)
                .IsRequired()
                .HasMaxLength(2048);

            entidade.Property(s => s.ChaveCanonica)
                .IsRequired()
                .HasMaxLength(2048);

            entidade.HasIndex(s => s.ChaveCanonica)
                .IsUnique();

            entidade.Property(s => s.UltimoStatus)
                .IsRequired()
                .HasMaxLength(20);

            entidade.Property(s => s.UltimoErro)
                .HasMaxLength(256);
        });

        modelBuilder.Entity<ConfiguracaoSistema>(entidade =>
        {
            entidade.ToTable("ConfiguracoesSistema");
            entidade.HasKey(c => c.Id);
            entidade.Property(c => c.IntervaloMinutos).IsRequired();
        });
    }
}
