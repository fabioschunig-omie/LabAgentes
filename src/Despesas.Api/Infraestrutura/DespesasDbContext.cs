using Despesas.Api.Dominio;
using Microsoft.EntityFrameworkCore;

namespace Despesas.Api.Infraestrutura;

public class DespesasDbContext(DbContextOptions<DespesasDbContext> opcoes) : DbContext(opcoes)
{
    public DbSet<Categoria> Categorias => Set<Categoria>();

    public DbSet<Despesa> Despesas => Set<Despesa>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Categoria>()
            .HasIndex(c => c.NomeNormalizado)
            .IsUnique();

        modelBuilder.Entity<Despesa>()
            .HasOne(d => d.Categoria)
            .WithMany()
            .HasForeignKey(d => d.CategoriaId)
            .IsRequired()
            .OnDelete(DeleteBehavior.Restrict);
    }
}
