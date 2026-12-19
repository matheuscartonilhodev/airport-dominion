# AGENTS.md — Airport Dominion Unity Lab

> Este projeto integra o workspace multiagente em `C:\workspace` (Codex, Claude Code e Antigravity). Leia também `..\AGENTS.md` quando disponível.

## Propósito e Escopo do Projeto

- Use `docs/DECISAO-MIGRACAO.md`, `docs/ARQUITETURA-UNITY.md`, `docs/DIRECAO-ARTISTICA.md` e `docs/BENCHMARK-ETAPA5.md` como referências principais de arquitetura, direção visual e desempenho.
- Este é o **projeto definitivo ativo em Unity 6.7 LTS (`6000.7.1f1`), C# e URP (`17.7.0`)** (migração aprovada em 2026-12-19, **Opção A**).
- O protótipo anterior em Godot (`..\Airport-Dominion`, commit `fff44a9`) está congelado como referência de regras/design; não altere o repositório Godot salvo ordem explícita do usuário.
- O código de produção vive em `Assets/Game/` com Assembly Definitions modulares (`AirportDominion.Core`, `AirportDominion.Game`, `AirportDominion.Game.Editor`, `AirportDominion.Tests.EditMode`). `Assets/Lab/` é preservado como cena de regressão visual e benchmark (`LabComparison.unity`).
- Regra de gameplay aprovada: **ferramenta dedicada e paga de Desmatar** (obrigatória antes de construir sobre floresta, cobrando créditos por célula florestada).

## Protocolo Obrigatório (Início e Handoff)

### Ao iniciar uma sessão
1. Leia `docs/STATUS.md` (este é o bastão de revezamento entre agentes).
2. Verifique o estado real dos arquivos no disco (`Assets/`, `Packages/`, `ProjectSettings/`) e rode `git status` / `git log -n 5` (assim que o repositório Git local estiver inicializado).
3. Se houver discrepância entre documentos de proposta e o disco, confie no disco e atualize `docs/STATUS.md`.
4. Preserve alterações do usuário e de outros agentes. Em caso de conflito, peça orientação antes de prosseguir.

### Ao encerrar uma sessão
1. Execute as validações pertinentes (compilação C#, checagens do Editor/Player ou testes disponíveis).
2. Atualize `docs/STATUS.md` (e `..\STATUS.md` se houver mudança de etapa ou bloqueio) com: agente, data, resumo do feito, arquivos modificados, validações, pendências e próximo passo exato.
3. Ao adicionar qualquer asset externo (texturas, modelos 3D, fontes, áudio), registre origem, autor/acervo, URL, licença, resolução e alterações (conforme `docs/DIRECAO-ARTISTICA.md`).
4. Use **Conventional Commits** ao commitar (quando autorizado). Nunca execute `git push` ou operações destrutivas sem autorização explícita.

## Regras Técnicas e Arquiteturais

- Organize o código definitivo de produção em `Assets/Game/` (Core puro em `AirportDominion.Core`, apresentação em `Assets/Game/Runtime/`, editor em `Assets/Game/Editor/` e testes em `Assets/Game/Tests/EditMode/`). Mantenha `Assets/Lab/` preservado para regressão visual e benchmark.
- Não instale ferramentas externas, novos pacotes Unity ou mude o pipeline gráfico (ex.: Direct3D 11/Forward para DX12/Forward+) sem apresentar justificativa e aguardar aprovação.
- Sempre preserve arquivos `.meta` do Unity junto aos seus respectivos assets/scripts para não quebrar referências de GUID.
- Comunique-se sempre em português brasileiro e, ao entregar, resuma alterações, arquivos modificados, validações e pendências.
