using System.Globalization;
using Despesas.Api.Aplicacao;

namespace Despesas.Testes.Unitarios;

public class ValidadorDeDespesaTestes
{
    private static readonly DadosDaDespesa Validos = new("Almoço", 45.90m, new DateOnly(2026, 12, 10), 1);

    private static void VerificarErros(DadosDaDespesa dados, params string[] campos)
    {
        var erros = ValidadorDeDespesa.Validar(dados);

        Assert.Equal(campos.Order(), erros.Keys.Order());
        Assert.All(erros.Values, mensagens => Assert.False(string.IsNullOrWhiteSpace(Assert.Single(mensagens))));
    }

    [Fact]
    public void Validar_DadosValidos_NaoRetornaErros() => VerificarErros(Validos);

    // CA18. Em texto porque atributo não aceita decimal.
    [Theory]
    [InlineData("0")]
    [InlineData("-0.01")]
    [InlineData("-1")]
    [InlineData("0.001")]
    [InlineData("0.009")]
    [InlineData("10.999")]
    public void Validar_ValorForaDaRegra_RetornaErroEmValor(string valor) =>
        VerificarErros(Validos with { Valor = decimal.Parse(valor, CultureInfo.InvariantCulture) }, "valor");

    // CA18
    [Theory]
    [InlineData("0.01")]
    [InlineData("10.9")]
    [InlineData("10.99")]
    [InlineData("79228162514264337593543950335")]
    public void Validar_ValorDentroDaRegra_NaoRetornaErros(string valor) =>
        VerificarErros(Validos with { Valor = decimal.Parse(valor, CultureInfo.InvariantCulture) });

    // CA19
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Validar_DescricaoAusenteOuEmBranco_RetornaErroEmDescricao(string? descricao) =>
        VerificarErros(Validos with { Descricao = descricao }, "descricao");

    // CA19
    [Fact]
    public void Validar_DescricaoCom201Caracteres_RetornaErroEmDescricao() =>
        VerificarErros(Validos with { Descricao = new string('a', 201) }, "descricao");

    // CA19
    [Theory]
    [InlineData(0)]
    [InlineData(3)] // os espaços das pontas não contam
    public void Validar_DescricaoCom200Caracteres_NaoRetornaErros(int espacos)
    {
        var margem = new string(' ', espacos);

        VerificarErros(Validos with { Descricao = margem + new string('a', 200) + margem });
    }

    // CA21
    [Fact]
    public void Validar_ValorAusente_RetornaErroEmValor() =>
        VerificarErros(Validos with { Valor = null }, "valor");

    // CA21
    [Fact]
    public void Validar_DataAusente_RetornaErroEmData() =>
        VerificarErros(Validos with { Data = null }, "data");

    // CA20
    [Fact]
    public void Validar_CategoriaAusente_RetornaErroEmCategoriaId() =>
        VerificarErros(Validos with { CategoriaId = null }, "categoriaId");

    // CA23
    [Fact]
    public void Validar_TudoAusente_RetornaErroNosQuatroCampos() =>
        VerificarErros(new DadosDaDespesa(null, null, null, null), "descricao", "valor", "data", "categoriaId");
}
