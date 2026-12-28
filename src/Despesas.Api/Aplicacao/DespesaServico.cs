using System.Diagnostics;
using System.Globalization;
using Despesas.Api.Dominio;

namespace Despesas.Api.Aplicacao;

public sealed class DespesaServico(IDespesaRepositorio despesas, ICategoriaRepositorio categorias)
{
    public const string CampoMes = "mes";

    private static readonly string[] CategoriaInexistente = ["A categoria informada não existe."];

    public async Task<Resultado<Despesa>> CadastrarAsync(DadosDaDespesa dados, CancellationToken ct)
    {
        var erros = ValidadorDeDespesa.Validar(dados);

        Categoria? categoria = null;
        if (dados.CategoriaId is { } categoriaId)
        {
            categoria = await categorias.ObterAsync(categoriaId, ct);
            if (categoria is null)
            {
                erros[ValidadorDeDespesa.CampoCategoriaId] = CategoriaInexistente;
            }
        }

        if (erros.Count > 0)
        {
            return Resultado<Despesa>.Invalido(erros);
        }

        var despesa = new Despesa(dados.Descricao!, dados.Valor!.Value, dados.Data!.Value, categoria!);

        return await despesas.AdicionarAsync(despesa, ct) switch
        {
            ResultadoDaGravacao.Sucesso => Resultado<Despesa>.Sucesso(despesa),
            // A categoria foi excluída entre a verificação acima e a gravação.
            ResultadoDaGravacao.CategoriaInexistente => Resultado<Despesa>.Invalido(
                new Dictionary<string, string[]> { [ValidadorDeDespesa.CampoCategoriaId] = CategoriaInexistente }),
            var inesperado => throw new UnreachableException($"Resultado não previsto no cadastro: {inesperado}.")
        };
    }

    public async Task<Resultado<IReadOnlyList<Despesa>>> ListarPorMesAsync(string? mes, CancellationToken ct)
    {
        if (!DateOnly.TryParseExact(
                mes, "yyyy-MM", CultureInfo.InvariantCulture, DateTimeStyles.None, out var primeiroDia))
        {
            return Resultado<IReadOnlyList<Despesa>>.Invalido(new Dictionary<string, string[]>
            {
                [CampoMes] = ["O mês é obrigatório e deve estar no formato AAAA-MM."]
            });
        }

        // Não usa AddMonths(1), que estoura em 9999-12.
        var ultimoDia = new DateOnly(
            primeiroDia.Year, primeiroDia.Month, DateTime.DaysInMonth(primeiroDia.Year, primeiroDia.Month));

        return Resultado<IReadOnlyList<Despesa>>.Sucesso(
            await despesas.ListarPorPeriodoAsync(primeiroDia, ultimoDia, ct));
    }
}
