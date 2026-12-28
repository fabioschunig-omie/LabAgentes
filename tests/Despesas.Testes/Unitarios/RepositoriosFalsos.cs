using Despesas.Api.Aplicacao;
using Despesas.Api.Dominio;

namespace Despesas.Testes.Unitarios;

/// <summary>Devolve o que o teste definir e registra as gravações recebidas.</summary>
internal sealed class CategoriaRepositorioFalso : ICategoriaRepositorio
{
    public ResultadoDaGravacao ResultadoDaGravacao { get; init; } = ResultadoDaGravacao.Sucesso;

    public List<Categoria> Existentes { get; init; } = [];

    public List<string> Gravacoes { get; } = [];

    public Task<IReadOnlyList<Categoria>> ListarAsync(CancellationToken ct) =>
        Task.FromResult<IReadOnlyList<Categoria>>(Existentes);

    public Task<Categoria?> ObterAsync(int id, CancellationToken ct) =>
        Task.FromResult(Existentes.SingleOrDefault(c => c.Id == id));

    public Task<ResultadoDaGravacao> AdicionarAsync(Categoria categoria, CancellationToken ct) =>
        RegistrarAsync($"adicionar {categoria.Nome}");

    public Task<ResultadoDaGravacao> RenomearAsync(int id, string nome, CancellationToken ct) =>
        RegistrarAsync($"renomear {id} {nome}");

    public Task<ResultadoDaGravacao> ExcluirAsync(int id, CancellationToken ct) =>
        RegistrarAsync($"excluir {id}");

    private Task<ResultadoDaGravacao> RegistrarAsync(string gravacao)
    {
        Gravacoes.Add(gravacao);
        return Task.FromResult(ResultadoDaGravacao);
    }
}

/// <summary>Devolve o que o teste definir e registra as gravações e os períodos recebidos.</summary>
internal sealed class DespesaRepositorioFalso : IDespesaRepositorio
{
    public ResultadoDaGravacao ResultadoDaGravacao { get; init; } = ResultadoDaGravacao.Sucesso;

    public List<Despesa> Existentes { get; init; } = [];

    public List<Despesa> Gravadas { get; } = [];

    public List<(DateOnly Inicio, DateOnly Fim)> PeriodosConsultados { get; } = [];

    public Task<ResultadoDaGravacao> AdicionarAsync(Despesa despesa, CancellationToken ct)
    {
        Gravadas.Add(despesa);
        return Task.FromResult(ResultadoDaGravacao);
    }

    public Task<IReadOnlyList<Despesa>> ListarPorPeriodoAsync(DateOnly inicio, DateOnly fim, CancellationToken ct)
    {
        PeriodosConsultados.Add((inicio, fim));
        return Task.FromResult<IReadOnlyList<Despesa>>(Existentes);
    }
}
