using Despesas.Api.Aplicacao;

namespace Despesas.Testes.Unitarios;

public class ValidadorDeCategoriaTestes
{
    private static void VerificarErroEmNome(string? nome)
    {
        var erros = ValidadorDeCategoria.Validar(new DadosDaCategoria(nome));

        var erro = Assert.Single(erros);
        Assert.Equal("nome", erro.Key);
        Assert.False(string.IsNullOrWhiteSpace(Assert.Single(erro.Value)));
    }

    // CA4 e CA7
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("\t\n")]
    public void Validar_NomeAusenteOuEmBranco_RetornaErroEmNome(string? nome) => VerificarErroEmNome(nome);

    // CA4 e CA7
    [Fact]
    public void Validar_NomeCom51Caracteres_RetornaErroEmNome() => VerificarErroEmNome(new string('a', 51));

    // CA36. Montados em código, e não em InlineData, para não depender de como o executor de
    // testes serializa esses caracteres. O substituto isolado também é Unicode inválido (D21).
    [Fact]
    public void Validar_NomeComUnicodeInvalido_RetornaErroEmNome()
    {
        VerificarErroEmNome("Ali" + (char)0xFFFE + "mento");
        VerificarErroEmNome(((char)0xFFFE).ToString());
        VerificarErroEmNome("Ali" + (char)0xD800 + "mento");
    }

    [Theory]
    [InlineData(1, 0)]
    [InlineData(50, 0)]
    [InlineData(50, 3)] // os espaços das pontas não contam
    public void Validar_NomeDentroDoLimite_NaoRetornaErros(int tamanho, int espacos)
    {
        var margem = new string(' ', espacos);

        Assert.Empty(ValidadorDeCategoria.Validar(
            new DadosDaCategoria(margem + new string('a', tamanho) + margem)));
    }

    [Fact]
    public void Validar_NomeComAcentosEEmoji_NaoRetornaErros() =>
        Assert.Empty(ValidadorDeCategoria.Validar(new DadosDaCategoria("Alimentação 🍕")));

    // CA37. No último caso, sobra só o espaço do meio depois do descarte dos acentos.
    [Theory]
    [InlineData("\u0301")]
    [InlineData(" \u0301 ")]
    [InlineData("\u0301 \u0301")]
    public void Validar_NomeSoComAcento_RetornaErroEmNome(string nome) => VerificarErroEmNome(nome);

    // CA37
    [Theory]
    [InlineData("Sau\u0301de")]
    [InlineData("🍕")]
    public void Validar_NomeComLetraEAcentoCombinanteOuEmoji_NaoRetornaErros(string nome) =>
        Assert.Empty(ValidadorDeCategoria.Validar(new DadosDaCategoria(nome)));
}
