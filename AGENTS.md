# AGENTS.md — Airport Dominion Unity Lab

> Este projeto integra o workspace multiagente em `C:\workspace` (Codex, Claude Code e Antigravity). Leia também `..\AGENTS.md` quando disponível.

## Propósito e Escopo do Projeto

- Use `README.md`, `docs/PLANO-TECNICO.md`, `docs/DIRECAO-ARTISTICA.md` e `docs/VALIDACAO.md` como referências de direção técnica, visual e de benchmark.
- Esta é a **frente ativa** de prova de conceito em **Unity 6 LTS (6000.7.1f1), C# e URP**.
- O protótipo anterior em Godot (`..\Airport-Dominion`, commit `fff44a9`) está congelado como referência de regras/design; não altere o repositório Godot salvo ordem explícita do usuário.
- Mantenha a PoC focada em ambiente, realismo visual, leitura da infraestrutura, HUD em UI Toolkit e medição em 1920 × 1080 (RX 6600). Simulação de aeronaves, economia completa e migração total das regras ficam para depois da aprovação desta PoC.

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

- Organize cenas, scripts de câmera, apresentação, HUD e instrumentação em `Assets/Lab/` de forma modular (arquivos pequenos e responsabilidades separadas).
- Não instale ferramentas externas, novos pacotes Unity ou mude o pipeline gráfico (ex.: Direct3D 11/Forward para DX12/Forward+) sem apresentar justificativa e aguardar aprovação.
- Sempre preserve arquivos `.meta` do Unity junto aos seus respectivos assets/scripts para não quebrar referências de GUID.
- Comunique-se sempre em português brasileiro e, ao entregar, resuma alterações, arquivos modificados, validações e pendências.
