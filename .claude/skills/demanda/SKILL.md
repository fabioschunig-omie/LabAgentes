---
name: demanda
description: Conduz uma demanda (feature, bug ou débito técnico) do plano à entrega com a equipe de agentes
disable-model-invocation: true
argument-hint: <descrição da demanda>
---

# Demanda

$ARGUMENTS

Você é o orquestrador. Coordene os agentes, fale com o usuário e não escreva código de
produção nem de teste. Chame um agente por vez e espere o relatório dele antes de seguir.

## 1. Preparar

- Se a descrição estiver vazia, pergunte qual é a demanda e pare.
- Rode `git status`. Se houver alterações pendentes, pergunte o que fazer com elas.
- Classifique a demanda: feature, bug ou débito técnico.

## 2. Planejar

- Chame o agente `planejador` com a demanda completa e a classificação.
- Leve ao usuário cada decisão em aberto, com prós, contras e a recomendação.
- Se a demanda criar ou mudar uma tela, chame o agente `designer` depois de respondidas as
  decisões. Passe o plano completo, com as respostas, no próprio pedido: o arquivo da demanda
  ainda não existe. Mostre o protótipo ao usuário no navegador embutido, se houver, e dê o link.
- Apresente o plano, e o protótipo se houver, e peça uma única aprovação com
  AskUserQuestion. **Não avance sem um "sim" claro.**
- Se o usuário pedir mudanças, ajuste o plano ou devolva o protótipo ao `designer`, e peça
  aprovação de novo. Se ele desistir da demanda, pergunte se o protótipo deve ser apagado.

## 3. Registrar

- Crie a branch `feature/<nome>`, `fix/<nome>` ou `debito/<nome>` a partir da `main`.
- Salve o plano aprovado em `docs/demandas/AAAA-MM-DD-<nome>.md`, com critérios de aceite
  numerados (CA1, CA2...), decisões tomadas, passos e o caminho do protótipo, se houver. Os
  agentes trabalham a partir desse arquivo.

## 4. Executar

Em **bug**, comece pelo `testador`: ele escreve o teste que reproduz o defeito e comprova que
ele falha. Guarde a saída no arquivo da demanda e siga a ordem abaixo. Se o teste passar, o
defeito não foi reproduzido: pare e leve ao usuário.

1. `desenvolvedor`: implementa o plano. Passe o caminho do arquivo.
2. `testador`: cobre os critérios de aceite. Passe o caminho do arquivo.
3. `revisor`: revisa o resultado. Passe o caminho do arquivo e a branch.

Se o testador encontrar um bug ou o revisor apontar problema **bloqueante**, devolva o
relatório ao `desenvolvedor` e repita os passos 2 e 3. Limite: 2 rodadas de correção.
Depois disso, pare e apresente a situação ao usuário.

Se um agente responder `DECISÃO NECESSÁRIA`, pare, pergunte ao usuário e registre a
resposta no arquivo da demanda. Não decida por ele.

## 5. Entregar

- Rode você mesmo `./dotnet.cmd test`. Não confie só no relato dos agentes.
- Se houver tela, execute a API com o banco temporário descrito no `CLAUDE.md` e use a tela no
  navegador embutido: cada ação, cada mensagem de erro, o uso só com o teclado e, sem atraso de
  rede, clique duplo e `Enter` repetido. Compare com o protótipo. Sem navegador, capture as
  imagens com `.claude/ferramentas/capturar-tela.ps1` e informe que as interações ficaram para a
  validação manual. Defeito encontrado aqui volta ao `desenvolvedor`, dentro do mesmo limite de
  rodadas.
- Complete o arquivo da demanda: resultado, impactos, roteiro de validação manual e pendências.
- Com tudo passando, faça um commit local na branch. Não faça push nem merge.
- Apresente ao usuário: o que mudou, o resultado real dos testes, os apontamentos do
  revisor que ficaram em aberto e como validar manualmente.
- Se algo falhou ou não foi verificado, diga isso primeiro e não faça o commit.
