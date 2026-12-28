using Despesas.Api.Dominio;

namespace Despesas.Api.Aplicacao;

public static class ValidadorDeCategoria
{
    public const string CampoNome = "nome";
    public const int TamanhoMaximoDoNome = 50;

    public static Dictionary<string, string[]> Validar(DadosDaCategoria dados)
    {
        var erros = new Dictionary<string, string[]>();

        if (string.IsNullOrWhiteSpace(dados.Nome))
        {
            erros[CampoNome] = ["O nome é obrigatório."];
        }
        else if (dados.Nome.Trim().Length > TamanhoMaximoDoNome)
        {
            erros[CampoNome] = [$"O nome deve ter até {TamanhoMaximoDoNome} caracteres."];
        }
        else if (NormalizarSePossivel(dados.Nome) is not { } nomeNormalizado)
        {
            erros[CampoNome] = ["O nome contém caracteres inválidos."];
        }
        // Só acentos soltos: o descarte vem depois do Trim e pode deixar espaços entre eles.
        else if (string.IsNullOrWhiteSpace(nomeNormalizado))
        {
            erros[CampoNome] = ["O nome não pode ter apenas acentos."];
        }

        return erros;
    }

    // Unicode inválido, como U+FFFE ou um substituto isolado, faz a normalização lançar exceção.
    // Consultar a própria normalização evita repetir aqui o que ela aceita.
    private static string? NormalizarSePossivel(string nome)
    {
        try
        {
            return Categoria.NormalizarNome(nome);
        }
        catch (ArgumentException)
        {
            return null;
        }
    }
}
