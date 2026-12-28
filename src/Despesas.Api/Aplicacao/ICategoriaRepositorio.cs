using Despesas.Api.Dominio;

namespace Despesas.Api.Aplicacao;

public interface ICategoriaRepositorio
{
    Task<IReadOnlyList<Categoria>> ListarAsync(CancellationToken ct);
    Task<Categoria?> ObterAsync(int id, CancellationToken ct);
    Task<ResultadoDaGravacao> AdicionarAsync(Categoria categoria, CancellationToken ct);
    Task<ResultadoDaGravacao> RenomearAsync(int id, string nome, CancellationToken ct);
    Task<ResultadoDaGravacao> ExcluirAsync(int id, CancellationToken ct);
}
