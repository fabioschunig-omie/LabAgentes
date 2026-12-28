using Despesas.Api.Aplicacao;
using Despesas.Api.Dominio;
using Microsoft.EntityFrameworkCore;

namespace Despesas.Api.Infraestrutura;

public sealed class DespesaRepositorio(DespesasDbContext contexto) : IDespesaRepositorio
{
    public async Task<ResultadoDaGravacao> AdicionarAsync(Despesa despesa, CancellationToken ct)
    {
        contexto.Despesas.Add(despesa);

        try
        {
            await contexto.SaveChangesAsync(ct);
            return ResultadoDaGravacao.Sucesso;
        }
        catch (Exception excecao) when (ErrosDoSqlite.EhViolacaoDeChaveEstrangeira(excecao))
        {
            return ResultadoDaGravacao.CategoriaInexistente;
        }
    }

    public async Task<IReadOnlyList<Despesa>> ListarPorPeriodoAsync(
        DateOnly inicio, DateOnly fim, CancellationToken ct) =>
        await contexto.Despesas
            .AsNoTracking()
            .Include(d => d.Categoria)
            .Where(d => d.Data >= inicio && d.Data <= fim)
            .OrderBy(d => d.Data)
            .ThenBy(d => d.CategoriaId)
            .ToListAsync(ct);
}
