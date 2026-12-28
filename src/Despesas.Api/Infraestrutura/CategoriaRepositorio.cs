using Despesas.Api.Aplicacao;
using Despesas.Api.Dominio;
using Microsoft.EntityFrameworkCore;

namespace Despesas.Api.Infraestrutura;

public sealed class CategoriaRepositorio(DespesasDbContext contexto) : ICategoriaRepositorio
{
    public async Task<IReadOnlyList<Categoria>> ListarAsync(CancellationToken ct) =>
        await contexto.Categorias
            .AsNoTracking()
            .OrderBy(c => c.NomeNormalizado)
            .ToListAsync(ct);

    // Mantém o rastreamento: sem ele, gravar a despesa tentaria inserir a categoria de novo.
    public Task<Categoria?> ObterAsync(int id, CancellationToken ct) =>
        contexto.Categorias.SingleOrDefaultAsync(c => c.Id == id, ct);

    public async Task<ResultadoDaGravacao> AdicionarAsync(Categoria categoria, CancellationToken ct)
    {
        contexto.Categorias.Add(categoria);

        try
        {
            await contexto.SaveChangesAsync(ct);
            return ResultadoDaGravacao.Sucesso;
        }
        catch (Exception excecao) when (ErrosDoSqlite.EhNomeDuplicado(excecao))
        {
            return ResultadoDaGravacao.NomeDuplicado;
        }
    }

    public async Task<ResultadoDaGravacao> RenomearAsync(int id, string nome, CancellationToken ct)
    {
        var nomeNormalizado = Categoria.NormalizarNome(nome);

        try
        {
            var linhas = await contexto.Categorias
                .Where(c => c.Id == id)
                .ExecuteUpdateAsync(
                    alteracao => alteracao
                        .SetProperty(c => c.Nome, nome)
                        .SetProperty(c => c.NomeNormalizado, nomeNormalizado),
                    ct);

            return linhas == 0 ? ResultadoDaGravacao.NaoEncontrado : ResultadoDaGravacao.Sucesso;
        }
        catch (Exception excecao) when (ErrosDoSqlite.EhNomeDuplicado(excecao))
        {
            return ResultadoDaGravacao.NomeDuplicado;
        }
    }

    public async Task<ResultadoDaGravacao> ExcluirAsync(int id, CancellationToken ct)
    {
        try
        {
            var linhas = await contexto.Categorias
                .Where(c => c.Id == id)
                .ExecuteDeleteAsync(ct);

            return linhas == 0 ? ResultadoDaGravacao.NaoEncontrado : ResultadoDaGravacao.Sucesso;
        }
        catch (Exception excecao) when (ErrosDoSqlite.EhViolacaoDeChaveEstrangeira(excecao))
        {
            return ResultadoDaGravacao.CategoriaEmUso;
        }
    }
}
