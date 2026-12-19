# STATUS.md — Airport Dominion Unity Lab

- **Última atualização:** 2026-12-18 (Antigravity)
- **Status geral:** **Etapa 1 concluída** — Unity `6000.7.1f1` licenciado (`Unity Personal`), conectado ao GitHub (`origin/main` em `https://github.com/matheuscartonilhodev/airport-dominion.git`), cena base `Assets/Lab/Scenes/LabComparison.unity` criada e **build vazio Windows x64 (Mono, Direct3D 11, Linear) validado com 0 erros**. Pronto para iniciar a **Etapa 2** (`Assets/Lab/`).
- **Tecnologia alvo:** Unity 6.7 LTS (`6000.7.1f1_d6f3d73be958`), C#, URP (`17.7.0`), Input System (`6.7.0`), UI Toolkit, Windows x64 (Mono, Direct3D 11, Linear).

## Estado Real no Disco vs. Documentos de Proposta

Os documentos iniciais (`README.md`, `docs/PLANO-TECNICO.md`, `docs/VALIDACAO.md`) ainda descrevem o diretório como "somente proposta", porém o estado real atual já inclui:

- **Unity instalado e licenciado no PC:** `Unity Hub 3.22.6`, `Unity Editor 6000.7.1f1` (`6000.7.1f1_d6f3d73be958`, módulo `windowsstandalonesupport` presente) e licença **`Unity Personal` (`Assigned`, `Unlimited`)** validada via Editor em modo batch.
- **Git & GitHub:** Repositório `main` vinculado a `origin` (`https://github.com/matheuscartonilhodev/airport-dominion.git`), com `.gitignore` para Unity (incluindo `*.slnx` e `Builds/`).
- `ProjectSettings/ProjectVersion.txt` gerado oficialmente pelo Editor: `6000.7.1f1 (d6f3d73be958)`.
- `ProjectSettings/ProjectSettings.asset` e `EditorBuildSettings.asset` configurados para Windows x64 (`Mono2x`, `Linear`, `Direct3D11`, janela `1920 × 1080`, cena `Assets/Lab/Scenes/LabComparison.unity`).
- `Packages/manifest.json` e `Packages/packages-lock.json` resolvidos pelo Editor (`72` pacotes registrados, incluindo URP `17.7.0`, Input System `6.7.0`, UI Toolkit e Test Framework `1.9.0`).
- `Assets/Lab/Editor/LabPlayerBuilder.cs` (pipeline reproduzível de build Windows x64 Mono) e `Assets/Lab/Scenes/LabComparison.unity` (cena base inicial).
- `Builds/EmptyPlayer/AirportDominionUnityLab.exe` gerado localmente (ignorado pelo Git): `134,03 MB`, `117,23 s`, `0` erros, `1` warning.
- `Assets/Settings/` com perfis URP (`PC_RPAsset`, `PC_Renderer`, `Mobile_RPAsset`, `Mobile_Renderer`, `DefaultVolumeProfile`, `SampleSceneProfile`, `UniversalRenderPipelineGlobalSettings`) e `.meta` gerados.
- `Assets/InputSystem_Actions.inputactions` presente.
- `Assets/Resources/LabTerrain/` com 12 texturas PBR (`asphalt`, `concrete`, `meadow`, `soil` — mapas `diff`, `nor_gl`, `rough`) e respectivos `.meta`, geradas pelo Codex. **Registro formal de procedência mantido em standby** por orientação do proprietário.

## Checklist das Etapas (`docs/PLANO-TECNICO.md`)

- [x] **Etapa 0 — Infraestrutura de projeto:** Unity Hub (`3.22.6`) + Unity Editor 6.7 LTS (`6000.7.1f1`) instalados e licença `Unity Personal` validada; Git local inicializado em `main` e integrado ao GitHub (`airport-dominion.git`); registro de texturas `LabTerrain` em standby.
- [x] **Etapa 1 — Ambiente:** Primeira abertura no Unity `6000.7.1f1` sem erros (`ProjectVersion.txt`, `.meta` e pacotes resolvidos), cena base `Assets/Lab/Scenes/LabComparison.unity` registrada e build vazio Windows x64 (`Mono2x`, `Linear`, `Direct3D11`) validado (`Builds/EmptyPlayer/AirportDominionUnityLab.exe`, `0` erros).
- [ ] **Etapa 2 — Cena de comparação (`Assets/Lab/`):** Terreno 4 × 4 km (heightmap 2049), entorno/horizonte, câmera ortográfica oblíqua, pista demonstrativa (1.200 × 30 m), taxiway, pátio e 3 vagas, mais 3 enquadramentos fixos.
- [ ] **Etapa 3 — Direção visual:** Materiais PBR (`Terrain Lit`), iluminação diurna, sombras em cascatas, SSAO moderado, vegetação com LODGroup e instanciamento.
- [ ] **Etapa 4 — Experiência (HUD):** UI Toolkit com catálogo compacto, miniaturas 3D em `RenderTexture`, prévia alinhada ao grid de 5 m, painel contextual e bloqueio de cliques sobre a HUD.
- [ ] **Etapa 5 — Medição e decisão:** Build Player Windows x64, capturas 1920 × 1080 e benchmark na RX 6600 (FPS livre e travado a 60 FPS) para decisão de migração definitiva.

## Próximo Passo Exato

1. (Opcional) Enviar o commit de fechamento da Etapa 1 ao GitHub (`git push`) quando autorizado.
2. Iniciar a **Etapa 2** (`Assets/Lab/`): terreno de 4 × 4 km (heightmap 2049) + entorno/horizonte, câmera ortográfica oblíqua (WASD, arraste, zoom limitado), pista demonstrativa (1.200 × 30 m), taxiway, pátio, 3 vagas e 3 enquadramentos fixos.

## Log de Sessões (Handoff)

| Data | Agente | O que foi feito | Validação | Pendências |
| --- | --- | --- | --- | --- |
| 2026-12-18 | Codex | Criou proposta da PoC (`README.md`, `docs/*.md`), estrutura base Universal 3D/URP (`Assets/Settings`, `Packages`, `ProjectSettings`) e 12 texturas em `Assets/Resources/LabTerrain/`. | Inspeção de arquivos | Falta `ProjectVersion.txt` e `Assets/Lab/`. |
| 2026-12-18 | Antigravity | Adicionou `AGENTS.md`, `CLAUDE.md`, `docs/STATUS.md` e `.gitignore`; confirmou Unity Hub `3.22.6` e Editor `6000.7.1f1`; inicializou Git (`main`) com commit inicial; manteve registro das texturas `LabTerrain` em standby. | Verificação de executáveis Unity e `git status`/`git log` | Aguarda próximas orientações do proprietário para Etapa 1/2. |
| 2026-12-18 | Antigravity | Analisou os 2 chats do Codex; commitou docs multiagente no `Airport-Dominion` (`433d50a`); validou licença `Unity Personal` e 1ª abertura no Unity `6000.7.1f1` (`47ab73c`); integrou e enviou `main` para `https://github.com/matheuscartonilhodev/airport-dominion.git`; criou `Assets/Lab/Editor/LabPlayerBuilder.cs` e `Assets/Lab/Scenes/LabComparison.unity`; validou build vazio Windows x64 (`Mono2x`, `Linear`, `Direct3D11`, `134,03 MB`, `0` erros), encerrando a Etapa 1. | `Unity.exe -batchmode` abertura (`0` erros) + `LabPlayerBuilder.BuildEmptyWindows64Mono` (`Succeeded`, `0` erros, código `0`) + `git push -u origin main` | Iniciar Etapa 2 (`Assets/Lab/`) e enviar o commit de fechamento da Etapa 1 no próximo `git push`. |
