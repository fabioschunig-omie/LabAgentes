namespace Despesas.Api.Aplicacao;

public static class ValidadorDeDespesa
{
    public const string CampoDescricao = "descricao";
    public const string CampoValor = "valor";
    public const string CampoData = "data";
    public const string CampoCategoriaId = "categoriaId";
    public const int TamanhoMaximoDaDescricao = 200;
    public const int CasasDecimaisDoValor = 2;

    /// <summary>Valida o formato. A existência da categoria é verificada pelo serviço.</summary>
    public static Dictionary<string, string[]> Validar(DadosDaDespesa dados)
    {
        var erros = new Dictionary<string, string[]>();

        if (string.IsNullOrWhiteSpace(dados.Descricao))
        {
            erros[CampoDescricao] = ["A descrição é obrigatória."];
        }
        else if (dados.Descricao.Trim().Length > TamanhoMaximoDaDescricao)
        {
            erros[CampoDescricao] = [$"A descrição deve ter até {TamanhoMaximoDaDescricao} caracteres."];
        }

        if (dados.Valor is not { } valor)
        {
            erros[CampoValor] = ["O valor é obrigatório."];
        }
        else if (valor <= 0)
        {
            erros[CampoValor] = ["O valor deve ser maior que zero."];
        }
        else if (decimal.Round(valor, CasasDecimaisDoValor) != valor)
        {
            erros[CampoValor] = [$"O valor deve ter até {CasasDecimaisDoValor} casas decimais."];
        }

        if (dados.Data is null)
        {
            erros[CampoData] = ["A data é obrigatória."];
        }

        if (dados.CategoriaId is null)
        {
            erros[CampoCategoriaId] = ["A categoria é obrigatória."];
        }

        return erros;
    }
}
