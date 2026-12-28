using Despesas.Api.Dominio;

namespace Despesas.Api.Endpoints;

public sealed record CategoriaResposta(int Id, string Nome)
{
    public static CategoriaResposta De(Categoria categoria) => new(categoria.Id, categoria.Nome);
}
