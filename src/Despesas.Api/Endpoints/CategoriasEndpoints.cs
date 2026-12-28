using Despesas.Api.Aplicacao;

namespace Despesas.Api.Endpoints;

public static class CategoriasEndpoints
{
    public static IEndpointRouteBuilder MapCategorias(this IEndpointRouteBuilder rotas)
    {
        var grupo = rotas.MapGroup("/categorias").WithTags("Categorias");

        grupo.MapGet("", ListarAsync)
            .WithName("ListarCategorias")
            .Produces<IEnumerable<CategoriaResposta>>();

        grupo.MapPost("", CadastrarAsync)
            .WithName("CadastrarCategoria")
            .Produces<CategoriaResposta>(StatusCodes.Status201Created)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status409Conflict);

        grupo.MapPut("/{id:int}", RenomearAsync)
            .WithName("RenomearCategoria")
            .Produces<CategoriaResposta>()
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        grupo.MapDelete("/{id:int}", ExcluirAsync)
            .WithName("ExcluirCategoria")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        return rotas;
    }

    private static async Task<IResult> ListarAsync(CategoriaServico servico, CancellationToken ct)
    {
        var categorias = await servico.ListarAsync(ct);
        return Results.Ok(categorias.Select(CategoriaResposta.De));
    }

    private static async Task<IResult> CadastrarAsync(
        DadosDaCategoria dados, CategoriaServico servico, CancellationToken ct)
    {
        var resultado = await servico.CadastrarAsync(dados, ct);

        // Sem Location, pois não há consulta de categoria por id.
        return resultado.Situacao == Situacao.Sucesso
            ? Results.Created((string?)null, CategoriaResposta.De(resultado.Valor!))
            : resultado.ParaProblema();
    }

    private static async Task<IResult> RenomearAsync(
        int id, DadosDaCategoria dados, CategoriaServico servico, CancellationToken ct)
    {
        var resultado = await servico.RenomearAsync(id, dados, ct);

        return resultado.Situacao == Situacao.Sucesso
            ? Results.Ok(CategoriaResposta.De(resultado.Valor!))
            : resultado.ParaProblema();
    }

    private static async Task<IResult> ExcluirAsync(int id, CategoriaServico servico, CancellationToken ct)
    {
        var resultado = await servico.ExcluirAsync(id, ct);

        return resultado.Situacao == Situacao.Sucesso
            ? Results.NoContent()
            : resultado.ParaProblema();
    }
}
