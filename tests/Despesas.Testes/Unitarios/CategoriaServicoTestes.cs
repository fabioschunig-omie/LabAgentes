using Despesas.Api.Aplicacao;

namespace Despesas.Testes.Unitarios;

public class CategoriaServicoTestes
{
    private static readonly DadosDaCategoria NomeValido = new("  Mercado  ");
    private static readonly DadosDaCategoria NomeInvalido = new("   ");

    [Theory]
    [InlineData(ResultadoDaGravacao.Sucesso, Situacao.Sucesso)]
    [InlineData(ResultadoDaGravacao.NomeDuplicado, Situacao.Conflito)]
    public async Task Cadastrar_ResultadoDoRepositorio_ViraASituacaoCorreta(
        ResultadoDaGravacao gravacao, Situacao esperada)
    {
        var repositorio = new CategoriaRepositorioFalso { ResultadoDaGravacao = gravacao };

        var resultado = await new CategoriaServico(repositorio).CadastrarAsync(NomeValido, default);

        Assert.Equal(esperada, resultado.Situacao);
        Assert.Equal(esperada == Situacao.Sucesso ? "Mercado" : null, resultado.Valor?.Nome);
        Assert.Equal(esperada != Situacao.Sucesso, !string.IsNullOrWhiteSpace(resultado.Mensagem));
        Assert.Equal(["adicionar Mercado"], repositorio.Gravacoes);
    }

    [Theory]
    [InlineData(ResultadoDaGravacao.Sucesso, Situacao.Sucesso)]
    [InlineData(ResultadoDaGravacao.NaoEncontrado, Situacao.NaoEncontrado)]
    [InlineData(ResultadoDaGravacao.NomeDuplicado, Situacao.Conflito)]
    public async Task Renomear_ResultadoDoRepositorio_ViraASituacaoCorreta(
        ResultadoDaGravacao gravacao, Situacao esperada)
    {
        var repositorio = new CategoriaRepositorioFalso { ResultadoDaGravacao = gravacao };

        var resultado = await new CategoriaServico(repositorio).RenomearAsync(7, NomeValido, default);

        Assert.Equal(esperada, resultado.Situacao);
        Assert.Equal(
            esperada == Situacao.Sucesso ? (7, "Mercado") : null,
            resultado.Valor is { } categoria ? (categoria.Id, categoria.Nome) : ((int, string)?)null);
        Assert.Equal(esperada != Situacao.Sucesso, !string.IsNullOrWhiteSpace(resultado.Mensagem));
        Assert.Equal(["renomear 7 Mercado"], repositorio.Gravacoes);
    }

    [Theory]
    [InlineData(ResultadoDaGravacao.Sucesso, Situacao.Sucesso)]
    [InlineData(ResultadoDaGravacao.NaoEncontrado, Situacao.NaoEncontrado)]
    [InlineData(ResultadoDaGravacao.CategoriaEmUso, Situacao.Conflito)]
    public async Task Excluir_ResultadoDoRepositorio_ViraASituacaoCorreta(
        ResultadoDaGravacao gravacao, Situacao esperada)
    {
        var repositorio = new CategoriaRepositorioFalso { ResultadoDaGravacao = gravacao };

        var resultado = await new CategoriaServico(repositorio).ExcluirAsync(7, default);

        Assert.Equal(esperada, resultado.Situacao);
        Assert.Equal(esperada != Situacao.Sucesso, !string.IsNullOrWhiteSpace(resultado.Mensagem));
        Assert.Equal(["excluir 7"], repositorio.Gravacoes);
    }

    [Fact]
    public async Task Cadastrar_NomeInvalido_NaoChegaAoRepositorio()
    {
        var repositorio = new CategoriaRepositorioFalso();

        var resultado = await new CategoriaServico(repositorio).CadastrarAsync(NomeInvalido, default);

        Assert.Equal(Situacao.Invalido, resultado.Situacao);
        Assert.Equal(["nome"], resultado.Erros.Keys);
        Assert.Empty(repositorio.Gravacoes);
    }

    // Nome inválido prevalece sobre id inexistente (seção 5, passo 4).
    [Fact]
    public async Task Renomear_NomeInvalidoEIdInexistente_RetornaInvalidoSemChegarAoRepositorio()
    {
        var repositorio = new CategoriaRepositorioFalso { ResultadoDaGravacao = ResultadoDaGravacao.NaoEncontrado };

        var resultado = await new CategoriaServico(repositorio).RenomearAsync(999999, NomeInvalido, default);

        Assert.Equal(Situacao.Invalido, resultado.Situacao);
        Assert.Equal(["nome"], resultado.Erros.Keys);
        Assert.Empty(repositorio.Gravacoes);
    }
}
