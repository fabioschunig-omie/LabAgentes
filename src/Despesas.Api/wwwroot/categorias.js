'use strict';

const FALHA_AO_CARREGAR =
  'Não foi possível carregar as categorias. Verifique se a API está em execução e tente de novo.';
const FALHA_DE_REDE =
  'Não foi possível falar com o servidor. A alteração pode não ter sido feita. Tente de novo.';
const ERRO_DO_SERVIDOR = 'O servidor não conseguiu concluir a operação. Tente de novo.';

const elemento = id => document.getElementById(id);
const cadastro = elemento('cadastro');
const campoNovo = elemento('nome-novo');
const erroDoCadastro = elemento('erro-do-cadastro');
const mensagem = elemento('mensagem');
const carregando = elemento('carregando');
const lista = elemento('categorias');
const vazio = elemento('vazio');
const falhaDaLista = elemento('falha-da-lista');
const textoDaFalha = elemento('texto-da-falha');
const tentarDeNovo = elemento('tentar-de-novo');
const confirmacao = elemento('confirmacao');
const avisoDaExclusao = elemento('aviso-da-exclusao');
const erroDaExclusao = elemento('erro-da-exclusao');
const fechar = elemento('fechar');
const confirmar = elemento('confirmar');

let ocupado = false;
let edicao = null;            // { categoria, item }: a categoria em renomeação
let categoriaAExcluir = null;

/* Bloqueio: aria-disabled, e não disabled, para que o foco não se perca durante o envio. */

function bloquear(sim) {
  ocupado = sim;
  for (const botao of document.querySelectorAll('button')) {
    if (sim) botao.setAttribute('aria-disabled', 'true');
    else botao.removeAttribute('aria-disabled');
  }
}

/* Repetição: um clique duplo ou um Enter repetido vale como uma ação só. */

const INTERVALO_DA_REPETICAO = 500; // ms

const logoApos = (evento, anterior) =>
  anterior !== null && evento.timeStamp - anterior.timeStamp < INTERVALO_DA_REPETICAO;

// O segundo clique de um clique duplo pode chegar depois da resposta da API ou cair no "Excluir" da
// confirmação que o primeiro abriu. evento.detail não serve para reconhecê-lo: volta a 1 se o mouse
// se mover poucos pixels entre os cliques.
const DISTANCIA_DO_CLIQUE_DUPLO = 10; // px
let cliqueAnterior = null;

function repeteOCliqueAnterior(evento) {
  return logoApos(evento, cliqueAnterior)
    && Math.hypot(evento.clientX - cliqueAnterior.clientX, evento.clientY - cliqueAnterior.clientY)
      <= DISTANCIA_DO_CLIQUE_DUPLO;
}

function impedirAcao(evento) {
  const doMouse = evento.detail > 0; // Enter e Espaço geram clique com detail 0.
  const repetido = doMouse && repeteOCliqueAnterior(evento);
  if (doMouse && evento.type === 'click') cliqueAnterior = evento;

  if ((ocupado || repetido) && (evento.type === 'submit' || evento.target.closest('button'))) {
    evento.preventDefault();
    evento.stopPropagation();
  }
}
document.addEventListener('mousedown', impedirAcao, true); // É o mousedown que move o foco.
document.addEventListener('click', impedirAcao, true);
document.addEventListener('submit', impedirAcao, true);

// O foco pode mudar depois do primeiro Enter, e o seguinte acionaria outro botão ou formulário.
// Outra tecla entre os dois, como Tab ou uma letra, indica uma nova ação. O Espaço não precisa
// disso: ele só aciona o botão ao ser solto.
let teclaAnterior = null;

document.addEventListener('keydown', evento => {
  const segundoEnter = teclaAnterior?.key === 'Enter' && logoApos(evento, teclaAnterior);
  teclaAnterior = evento;
  if (evento.key === 'Enter' && (evento.repeat || segundoEnter)) evento.preventDefault();
}, true);

/* Chamadas */

async function chamarApi(metodo, caminho, corpo) {
  const opcoes = { method: metodo };
  if (corpo) {
    opcoes.headers = { 'Content-Type': 'application/json' };
    opcoes.body = JSON.stringify(corpo);
  }

  let resposta;
  let texto;
  try {
    resposta = await fetch(caminho, opcoes);
    texto = await resposta.text();
  } catch {
    return { ok: false, mensagem: FALHA_DE_REDE };
  }

  const { status } = resposta;
  const dados = lerJson(texto);
  if (resposta.ok && dados !== undefined) return { ok: true, dados };

  const textoDaApi = status < 500 ? dados?.errors?.nome?.[0] ?? dados?.detail : null;
  return textoDaApi
    ? { ok: false, status, recusado: true, mensagem: textoDaApi }
    : { ok: false, status, mensagem: ERRO_DO_SERVIDOR };
}

// Devolve null para corpo vazio (204) e undefined para corpo que não é JSON.
function lerJson(texto) {
  if (!texto) return null;
  try {
    return JSON.parse(texto);
  } catch {
    return undefined;
  }
}

async function enviar(botao, textoDoEnvio, ...chamada) {
  const rotulo = botao.textContent;
  botao.textContent = textoDoEnvio;
  bloquear(true);
  const resultado = await chamarApi(...chamada);
  bloquear(false);
  botao.textContent = rotulo;
  return resultado;
}

const naoEncontrada = resultado => resultado.recusado && resultado.status === 404;

/* Mensagens */

function mostrarMensagem(texto, falha = false) {
  mensagem.textContent = texto;
  mensagem.classList.toggle('falha', falha);
}

// Só uma recusa da API marca o campo como inválido: falha de rede não é erro do nome.
function mostrarErroNoCampo(campo, erro, resultado) {
  erro.textContent = resultado.mensagem;
  if (resultado.recusado) campo.setAttribute('aria-invalid', 'true');
  campo.focus();
}

function limparErroDoCampo(campo, erro) {
  erro.textContent = '';
  campo.removeAttribute('aria-invalid');
}

function limparMensagens() {
  mostrarMensagem('');
  limparErroDoCampo(campoNovo, erroDoCadastro);
}

/* Lista */

async function carregar() {
  bloquear(true);
  vazio.hidden = true;
  falhaDaLista.hidden = true;
  textoDaFalha.textContent = '';
  carregando.hidden = false;

  const resultado = await chamarApi('GET', '/api/categorias');

  carregando.hidden = true;
  if (resultado.ok) {
    lista.replaceChildren(...resultado.dados.map(criarItem));
    vazio.hidden = resultado.dados.length > 0;
  } else {
    lista.replaceChildren();
    falhaDaLista.hidden = false;
    textoDaFalha.textContent = FALHA_AO_CARREGAR;
  }
  bloquear(false);
}

function criar(tag, propriedades, ...filhos) {
  const novo = Object.assign(document.createElement(tag), propriedades);
  novo.append(...filhos);
  return novo;
}

function criarItem(categoria) {
  const renomear = criar('button', { type: 'button', textContent: 'Renomear', className: 'renomear' });
  const excluir = criar('button', { type: 'button', textContent: 'Excluir' });
  renomear.setAttribute('aria-label', `Renomear ${categoria.nome}`);
  excluir.setAttribute('aria-label', `Excluir ${categoria.nome}`);

  const item = criar('li', {},
    criar('div', { className: 'categoria' },
      criar('span', { className: 'nome', textContent: categoria.nome }),
      criar('div', { className: 'acoes' }, renomear, excluir)));
  item.dataset.id = categoria.id;

  renomear.addEventListener('click', () => abrirEdicao(categoria, item));
  excluir.addEventListener('click', () => abrirConfirmacao(categoria));
  return item;
}

const itemDe = id => lista.querySelector(`[data-id="${id}"]`);

function focarRenomear(id) {
  const destino = itemDe(id)?.querySelector('.renomear')
    ?? (falhaDaLista.hidden ? campoNovo : tentarDeNovo);
  destino.focus();
}

async function avisarNaoEncontrada(id, texto) {
  itemDe(id)?.remove();
  mostrarMensagem(texto, true);
  campoNovo.focus();
  await carregar();
}

tentarDeNovo.addEventListener('click', async () => {
  limparMensagens();
  await carregar();
  (falhaDaLista.hidden ? campoNovo : tentarDeNovo).focus();
});

/* Cadastrar */

cadastro.addEventListener('submit', async evento => {
  evento.preventDefault();
  limparMensagens();
  fecharEdicao();

  campoNovo.readOnly = true;
  const resultado = await enviar(cadastro.querySelector('button'), 'Salvando...',
    'POST', '/api/categorias', { nome: campoNovo.value });
  campoNovo.readOnly = false;

  if (!resultado.ok) {
    mostrarErroNoCampo(campoNovo, erroDoCadastro, resultado);
    return;
  }
  campoNovo.value = '';
  campoNovo.focus();
  mostrarMensagem('Categoria cadastrada.');
  await carregar();
});

/* Renomear */

function abrirEdicao(categoria, item) {
  limparMensagens();
  fecharEdicao();

  const campo = criar('input', { id: 'nome-em-edicao', type: 'text', value: categoria.nome });
  campo.setAttribute('aria-describedby', 'erro-da-edicao');
  const erro = criar('p', { id: 'erro-da-edicao', className: 'erro' });
  erro.setAttribute('role', 'alert');
  const salvar = criar('button', { className: 'principal', textContent: 'Salvar' });
  const cancelar = criar('button', { type: 'button', textContent: 'Cancelar' });

  const formulario = criar('form', { className: 'edicao', noValidate: true, autocomplete: 'off' },
    criar('label', { htmlFor: campo.id, textContent: 'Nome' }),
    campo,
    erro,
    criar('div', { className: 'acoes' }, salvar, cancelar));
  formulario.setAttribute('aria-label', `Renomear ${categoria.nome}`);

  const desistir = () => {
    limparMensagens();
    fecharEdicao();
    focarRenomear(categoria.id);
  };
  cancelar.addEventListener('click', desistir);
  formulario.addEventListener('keydown', evento => {
    if (evento.key === 'Escape' && !ocupado) desistir();
  });

  formulario.addEventListener('submit', async evento => {
    evento.preventDefault();
    limparMensagens();
    limparErroDoCampo(campo, erro);

    campo.readOnly = true;
    const resultado = await enviar(salvar, 'Salvando...',
      'PUT', `/api/categorias/${categoria.id}`, { nome: campo.value });
    campo.readOnly = false;

    if (naoEncontrada(resultado)) {
      edicao = null;
      await avisarNaoEncontrada(categoria.id, resultado.mensagem);
    } else if (!resultado.ok) {
      mostrarErroNoCampo(campo, erro, resultado);
    } else {
      edicao.categoria = resultado.dados;
      fecharEdicao();
      focarRenomear(categoria.id);
      mostrarMensagem('Categoria renomeada.');
      await carregar();
      focarRenomear(categoria.id);
    }
  });

  item.replaceChildren(formulario);
  edicao = { categoria, item };
  campo.focus();
  campo.select();
}

function fecharEdicao() {
  if (!edicao) return;
  edicao.item.replaceWith(criarItem(edicao.categoria));
  edicao = null;
}

/* Excluir */

function abrirConfirmacao(categoria) {
  limparMensagens();
  fecharEdicao();
  categoriaAExcluir = categoria;
  elemento('pergunta').textContent = `Excluir a categoria "${categoria.nome}"?`;
  erroDaExclusao.textContent = '';
  avisoDaExclusao.hidden = false;
  confirmar.hidden = false;
  fechar.textContent = 'Cancelar';
  // Ao fechar, o próprio <dialog> devolve o foco ao botão que o abriu.
  confirmacao.showModal();
}

fechar.addEventListener('click', () => confirmacao.close());

// No documento, e não no <dialog>: depois do último botão, o Tab tira o foco da confirmação.
document.addEventListener('keydown', evento => {
  if (evento.key === 'Escape' && ocupado) evento.preventDefault();
});

confirmar.addEventListener('click', async () => {
  const { id } = categoriaAExcluir;
  erroDaExclusao.textContent = '';
  const resultado = await enviar(confirmar, 'Excluindo...', 'DELETE', `/api/categorias/${id}`);

  if (naoEncontrada(resultado)) {
    confirmacao.close();
    await avisarNaoEncontrada(id, resultado.mensagem);
  } else if (!resultado.ok) {
    erroDaExclusao.textContent = resultado.mensagem;
    if (resultado.recusado) {
      avisoDaExclusao.hidden = true;
      confirmar.hidden = true;
      fechar.textContent = 'Fechar';
      fechar.focus();
    }
  } else {
    confirmacao.close();
    itemDe(id)?.remove();
    campoNovo.focus();
    mostrarMensagem('Categoria excluída.');
    await carregar();
  }
});

carregar();
