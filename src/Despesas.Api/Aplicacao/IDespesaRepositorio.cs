using Despesas.Api.Dominio;

namespace Despesas.Api.Aplicacao;

public interface IDespesaRepositorio
{
    Task<ResultadoDaGravacao> AdicionarAsync(Despesa despesa, CancellationToken ct);

    /// <summary>Lista as despesas do período, incluindo as datas de início e fim.</summary>
    Task<IReadOnlyList<Despesa>> ListarPorPeriodoAsync(DateOnly inicio, DateOnly fim, CancellationToken ct);
}
