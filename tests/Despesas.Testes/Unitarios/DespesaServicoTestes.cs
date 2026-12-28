using System.Globalization;
using Despesas.Api.Aplicacao;
using Despesas.Api.Dominio;

namespace Despesas.Testes.Unitarios;

public class DespesaServicoTestes
{
    private static readonly DadosDaDespesa Validos = new("  Almoço  ", 45.90m, new DateOnly(2026, 12, 10), 7);

    private readonly CategoriaRepositorioFalso _categorias =
        new() { Existentes = [new Categoria("Alimentação") { Id = 7 }] };

    [Fact]
    public async Task Cadastrar_DadosValidos_GravaERetornaADespesa()
    {
        var despesas = new DespesaRepositorioFalso();

        var resultado = await new DespesaServico(despesas, _categorias).CadastrarAsync(Validos, default);

        Assert.Equal(Situacao.Sucesso, resultado.Situacao);
        var despesa = Assert.Single(despesas.Gravadas);
        Assert.Same(despesa, resultado.Valor);
        Assert.Equal("Almoço", despesa.Descricao);
        Assert.Equal(45.90m, despesa.Valor);
        Assert.Equal(new DateOnly(2026, 12, 10), despesa.Data);
        Assert.Equal(7, despesa.CategoriaId);
    }

    // CA26
    [Fact]
    public async Task Cadastrar_RepositorioDevolveCategoriaInexistente_RetornaInvalidoEmCategoriaId()
    {
        var despesas = new DespesaRepositorioFalso
        {
            ResultadoDaGravacao = ResultadoDaGravacao.CategoriaInexistente
        };

        var resultado = await new DespesaServico(despesas, _categorias).CadastrarAsync(Validos, default);

        Assert.Equal(Situacao.Invalido, resultado.Situacao);
        Assert.Equal(["categoriaId"], resultado.Erros.Keys);
        Assert.Null(resultado.Valor);
    }

    // CA20 e CA23
    [Fact]
    public async Task Cadastrar_ValorInvalidoECategoriaInexistente_ReuneOsErrosSemGravar()
    {
        var despesas = new DespesaRepositorioFalso();

        var resultado = await new DespesaServico(despesas, _categorias)
            .CadastrarAsync(Validos with { Valor = -1, CategoriaId = 999999 }, default);

        Assert.Equal(Situacao.Invalido, resultado.Situacao);
        Assert.Equal(["categoriaId", "valor"], resultado.Erros.Keys.Order());
        Assert.Empty(despesas.Gravadas);
    }

    [Fact]
    public async Task Cadastrar_DescricaoInvalidaComCategoriaExistente_NaoGrava()
    {
        var despesas = new DespesaRepositorioFalso();

        var resultado = await new DespesaServico(despesas, _categorias)
            .CadastrarAsync(Validos with { Descricao = " " }, default);

        Assert.Equal(Situacao.Invalido, resultado.Situacao);
        Assert.Equal(["descricao"], resultado.Erros.Keys);
        Assert.Empty(despesas.Gravadas);
    }

    // CA27 e CA32
    [Theory]
    [InlineData("2026-02", "2026-02-01", "2026-02-28")]
    [InlineData("2028-02", "2028-02-01", "2028-02-29")]
    [InlineData("2026-12", "2026-12-01", "2026-12-31")]
    [InlineData("0001-01", "0001-01-01", "0001-01-31")]
    [InlineData("9999-12", "9999-12-01", "9999-12-31")]
    public async Task ListarPorMes_MesValido_ConsultaDoPrimeiroAoUltimoDia(string mes, string inicio, string fim)
    {
        var existente = new Despesa("Almoço", 1m, new DateOnly(2026, 2, 1), _categorias.Existentes[0]);
        var despesas = new DespesaRepositorioFalso { Existentes = [existente] };

        var resultado = await new DespesaServico(despesas, _categorias).ListarPorMesAsync(mes, default);

        Assert.Equal(Situacao.Sucesso, resultado.Situacao);
        Assert.Same(existente, Assert.Single(resultado.Valor!));
        Assert.Equal(
            [(DateOnly.Parse(inicio, CultureInfo.InvariantCulture), DateOnly.Parse(fim, CultureInfo.InvariantCulture))],
            despesas.PeriodosConsultados);
    }

    // CA31
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("2026-13")]
    [InlineData("2026-1")]
    [InlineData("12/2026")]
    [InlineData("0000-01")]
    [InlineData(" 2026-12")]
    public async Task ListarPorMes_MesInvalido_RetornaInvalidoSemConsultar(string? mes)
    {
        var despesas = new DespesaRepositorioFalso();

        var resultado = await new DespesaServico(despesas, _categorias).ListarPorMesAsync(mes, default);

        Assert.Equal(Situacao.Invalido, resultado.Situacao);
        Assert.Equal(["mes"], resultado.Erros.Keys);
        Assert.Empty(despesas.PeriodosConsultados);
    }
}
