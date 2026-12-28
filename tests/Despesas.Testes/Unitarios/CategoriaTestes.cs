using Despesas.Api.Dominio;

namespace Despesas.Testes.Unitarios;

public class CategoriaTestes
{
    [Theory]
    [InlineData("Saúde")]
    [InlineData("SAÚDE")]
    [InlineData("saude")]
    [InlineData(" Saúde ")]
    [InlineData("Sau\u0301de")] // acento como caractere separado
    public void NormalizarNome_VariacoesDoMesmoNome_ProduzemAMesmaChave(string nome) =>
        Assert.Equal("SAUDE", Categoria.NormalizarNome(nome));

    [Theory]
    [InlineData("Saúde", "Saudade")]
    [InlineData("Casa 1", "Casa 2")]
    [InlineData("Pet shop", "Petshop")]
    public void NormalizarNome_NomesDiferentes_ProduzemChavesDiferentes(string nome, string outro) =>
        Assert.NotEqual(Categoria.NormalizarNome(nome), Categoria.NormalizarNome(outro));

    [Fact]
    public void Construtor_NomeComEspacosNasPontas_GuardaNomeLimpoEChave()
    {
        var categoria = new Categoria("  Alimentação  ");

        Assert.Equal("Alimentação", categoria.Nome);
        Assert.Equal("ALIMENTACAO", categoria.NomeNormalizado);
    }
}
