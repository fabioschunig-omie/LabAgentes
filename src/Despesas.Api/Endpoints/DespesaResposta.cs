using Despesas.Api.Dominio;

namespace Despesas.Api.Endpoints;

public sealed record DespesaResposta(
    int Id, string Descricao, decimal Valor, DateOnly Data, CategoriaResposta Categoria)
{
    public static DespesaResposta De(Despesa despesa) => new(
        despesa.Id, despesa.Descricao, despesa.Valor, despesa.Data, CategoriaResposta.De(despesa.Categoria));
}
