using Despesas.Api.Aplicacao;

namespace Despesas.Api.Endpoints;

public static class ResultadoHttp
{
    /// <summary>Converte um resultado sem sucesso em <c>ProblemDetails</c>. O sucesso cabe a cada endpoint.</summary>
    public static IResult ParaProblema(this Resultado resultado) => resultado.Situacao switch
    {
        Situacao.Invalido => Results.ValidationProblem(
            resultado.Erros,
            title: "Um ou mais campos são inválidos."),
        Situacao.NaoEncontrado => Results.Problem(
            title: "Recurso não encontrado.",
            detail: resultado.Mensagem,
            statusCode: StatusCodes.Status404NotFound),
        Situacao.Conflito => Results.Problem(
            title: "A operação conflita com os dados existentes.",
            detail: resultado.Mensagem,
            statusCode: StatusCodes.Status409Conflict),
        _ => throw new ArgumentException($"A situação {resultado.Situacao} não é um problema.", nameof(resultado))
    };
}
