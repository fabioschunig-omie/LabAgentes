using Despesas.Api.Aplicacao;

namespace Despesas.Api.Endpoints;

public static class DespesasEndpoints
{
    public static IEndpointRouteBuilder MapDespesas(this IEndpointRouteBuilder rotas)
    {
        var grupo = rotas.MapGroup("/despesas").WithTags("Despesas");

        grupo.MapGet("", ListarAsync)
            .WithName("ListarDespesas")
            .Produces<IEnumerable<DespesaResposta>>()
            .ProducesValidationProblem();

        grupo.MapPost("", CadastrarAsync)
            .WithName("CadastrarDespesa")
            .Produces<DespesaResposta>(StatusCodes.Status201Created)
            .ProducesValidationProblem();

        return rotas;
    }

    private static async Task<IResult> ListarAsync(string? mes, DespesaServico servico, CancellationToken ct)
    {
        var resultado = await servico.ListarPorMesAsync(mes, ct);

        return resultado.Situacao == Situacao.Sucesso
            ? Results.Ok(resultado.Valor!.Select(DespesaResposta.De))
            : resultado.ParaProblema();
    }

    private static async Task<IResult> CadastrarAsync(
        DadosDaDespesa dados, DespesaServico servico, CancellationToken ct)
    {
        var resultado = await servico.CadastrarAsync(dados, ct);

        // Sem Location, pois não há consulta de despesa por id.
        return resultado.Situacao == Situacao.Sucesso
            ? Results.Created((string?)null, DespesaResposta.De(resultado.Valor!))
            : resultado.ParaProblema();
    }
}
