using Despesas.Api.Dominio;
using Despesas.Api.Infraestrutura;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Despesas.Testes.Integracao;

/// <summary>Provoca no banco real cada violação da seção 4 da demanda e confere o código devolvido.</summary>
public sealed class ErrosDoSqliteTestes : IDisposable
{
    private readonly FabricaApi _fabrica = new();
    private readonly IServiceScope _escopo;
    private readonly DespesasDbContext _contexto;

    public ErrosDoSqliteTestes()
    {
        _escopo = _fabrica.Services.CreateScope();
        _contexto = _escopo.ServiceProvider.GetRequiredService<DespesasDbContext>();
    }

    public void Dispose()
    {
        _escopo.Dispose();
        _fabrica.Dispose();
    }

    private async Task<Categoria> GravarCategoriaAsync(string nome)
    {
        var categoria = new Categoria(nome);
        _contexto.Categorias.Add(categoria);
        await _contexto.SaveChangesAsync();
        return categoria;
    }

    private static Despesa NovaDespesa(Categoria categoria) =>
        new("Almoço", 45.90m, new DateOnly(2026, 12, 10), categoria);

    [Fact]
    public async Task EhNomeDuplicado_InclusaoComNomeRepetido_Reconhece2067()
    {
        await GravarCategoriaAsync("Saúde");

        var excecao = await Assert.ThrowsAsync<DbUpdateException>(() => GravarCategoriaAsync("SAUDE"));

        Assert.Equal(2067, Assert.IsType<SqliteException>(excecao.InnerException).SqliteExtendedErrorCode);
        Assert.True(ErrosDoSqlite.EhNomeDuplicado(excecao));
        Assert.False(ErrosDoSqlite.EhViolacaoDeChaveEstrangeira(excecao));
    }

    [Fact]
    public async Task EhNomeDuplicado_AlteracaoParaNomeRepetido_Reconhece2067()
    {
        await GravarCategoriaAsync("Saúde");
        var lazer = await GravarCategoriaAsync("Lazer");

        var excecao = await Assert.ThrowsAsync<SqliteException>(() => _contexto.Categorias
            .Where(c => c.Id == lazer.Id)
            .ExecuteUpdateAsync(a => a.SetProperty(c => c.NomeNormalizado, "SAUDE")));

        Assert.Equal(2067, excecao.SqliteExtendedErrorCode);
        Assert.True(ErrosDoSqlite.EhNomeDuplicado(excecao));
        Assert.False(ErrosDoSqlite.EhViolacaoDeChaveEstrangeira(excecao));
    }

    [Fact]
    public async Task EhViolacaoDeChaveEstrangeira_ExclusaoDeCategoriaEmUso_Reconhece1811()
    {
        var categoria = await GravarCategoriaAsync("Alimentação");
        _contexto.Despesas.Add(NovaDespesa(categoria));
        await _contexto.SaveChangesAsync();

        var excecao = await Assert.ThrowsAsync<SqliteException>(() => _contexto.Categorias
            .Where(c => c.Id == categoria.Id)
            .ExecuteDeleteAsync());

        Assert.Equal(1811, excecao.SqliteExtendedErrorCode);
        Assert.True(ErrosDoSqlite.EhViolacaoDeChaveEstrangeira(excecao));
        Assert.False(ErrosDoSqlite.EhNomeDuplicado(excecao));
    }

    [Fact]
    public async Task EhViolacaoDeChaveEstrangeira_InclusaoComCategoriaExcluida_Reconhece787()
    {
        var categoria = await GravarCategoriaAsync("Alimentação");
        Assert.Equal(1, await _contexto.Categorias.Where(c => c.Id == categoria.Id).ExecuteDeleteAsync());
        _contexto.Despesas.Add(NovaDespesa(categoria));

        var excecao = await Assert.ThrowsAsync<DbUpdateException>(() => _contexto.SaveChangesAsync());

        Assert.Equal(787, Assert.IsType<SqliteException>(excecao.InnerException).SqliteExtendedErrorCode);
        Assert.True(ErrosDoSqlite.EhViolacaoDeChaveEstrangeira(excecao));
        Assert.False(ErrosDoSqlite.EhNomeDuplicado(excecao));
    }

    [Fact]
    public void Reconhecer_ExcecaoDeOutraOrigem_NaoReconhece()
    {
        var excecao = new InvalidOperationException("Falha sem relação com o banco.");

        Assert.False(ErrosDoSqlite.EhNomeDuplicado(excecao));
        Assert.False(ErrosDoSqlite.EhViolacaoDeChaveEstrangeira(excecao));
    }
}
