# STATUS.md — Airport Dominion Unity Lab

- **Última atualização:** 2026-12-18 (Antigravity)
- **Status geral:** Ambiente base pronto (Unity Hub `3.22.6` + Unity Editor `6000.7.1f1` instalados, Git local inicializado em `main`, base Universal 3D/URP e texturas iniciais no disco; abertura no Editor para gerar `ProjectVersion.txt`, build vazio e `Assets/Lab/` pendentes).
- **Tecnologia alvo:** Unity 6.7 LTS (`6000.7.1f1_d6f3d73be958`), C#, URP (`17.7.0`), Input System (`6.7.0`), UI Toolkit, Windows x64 (Mono).

## Estado Real no Disco vs. Documentos de Proposta

Os documentos iniciais (`README.md`, `docs/PLANO-TECNICO.md`, `docs/VALIDACAO.md`) ainda descrevem o diretório como "somente proposta", porém o estado real atual já inclui:

- **Unity instalado no PC:** `Unity Hub 3.22.6` (`C:\Program Files\Unity Hub\Unity Hub.exe`) e `Unity Editor 6000.7.1f1` (`6000.7.1f1_d6f3d73be958`), presente em `C:\Program Files\Unity\Hub\Editor\6000.7.1f1` (há também uma segunda pasta `6000.7.1f1-x86_64` com a mesma build).
- **Git local:** Inicializado em `main` com `.gitignore` para Unity.
- `Packages/manifest.json` e `Packages/packages-lock.json` configurados com `com.unity.render-pipelines.universal` `17.7.0`, `com.unity.inputsystem` `6.7.0`, `com.unity.ugui` `2.7.0`, `com.unity.modules.vectorgraphics` `1.0.0`.
- `ProjectSettings/` populado com assets de configuração URP/Unity (**sem** `ProjectVersion.txt` ainda).
- `Assets/Settings/` com perfis URP (`PC_RPAsset`, `PC_Renderer`, `Mobile_RPAsset`, `Mobile_Renderer`, `DefaultVolumeProfile`, `SampleSceneProfile`, `UniversalRenderPipelineGlobalSettings`).
- `Assets/InputSystem_Actions.inputactions` presente.
- `Assets/Resources/LabTerrain/` com 12 texturas PBR (`asphalt`, `concrete`, `meadow`, `soil` — mapas `diff`, `nor_gl`, `rough`), geradas pelo Codex. **Registro formal de procedência mantido em standby** por orientação do proprietário.

## Checklist das Etapas (`docs/PLANO-TECNICO.md`)

- [x] **Etapa 0 — Infraestrutura de projeto:** Unity Hub (`3.22.6`) + Unity Editor 6.7 LTS (`6000.7.1f1`) instalados e conferidos; Git local inicializado em `main` com `.gitignore`; registro de texturas `LabTerrain` (criadas pelo Codex) em standby.
- [ ] **Etapa 1 — Ambiente:** Abrir o projeto no Unity Editor para gerar `ProjectSettings/ProjectVersion.txt`, validar pacotes e gerar build vazio Windows x64 (Mono).
- [ ] **Etapa 2 — Cena de comparação (`Assets/Lab/`):** Terreno 4 × 4 km (heightmap 2049), entorno/horizonte, câmera ortográfica oblíqua, pista demonstrativa (1.200 × 30 m), taxiway, pátio e 3 vagas, mais 3 enquadramentos fixos.
- [ ] **Etapa 3 — Direção visual:** Materiais PBR (`Terrain Lit`), iluminação diurna, sombras em cascatas, SSAO moderado, vegetação com LODGroup e instanciamento.
- [ ] **Etapa 4 — Experiência (HUD):** UI Toolkit com catálogo compacto, miniaturas 3D em `RenderTexture`, prévia alinhada ao grid de 5 m, painel contextual e bloqueio de cliques sobre a HUD.
- [ ] **Etapa 5 — Medição e decisão:** Build Player Windows x64, capturas 1920 × 1080 e benchmark na RX 6600 (FPS livre e travado a 60 FPS) para decisão de migração definitiva.

## Próximo Passo Exato

1. Receber as orientações do proprietário para direcionar a implementação da **Etapa 1 / Etapa 2** em `Assets/Lab/`.
2. Abrir/validar o projeto no **Unity Editor `6000.7.1f1`** para gerar `ProjectSettings/ProjectVersion.txt` e confirmar compilação e build vazio Windows x64 (Mono).

## Log de Sessões (Handoff)

| Data | Agente | O que foi feito | Validação | Pendências |
| --- | --- | --- | --- | --- |
| 2026-12-18 | Codex | Criou proposta da PoC (`README.md`, `docs/*.md`), estrutura base Universal 3D/URP (`Assets/Settings`, `Packages`, `ProjectSettings`) e 12 texturas em `Assets/Resources/LabTerrain/`. | Inspeção de arquivos | Falta `ProjectVersion.txt` e `Assets/Lab/`. |
| 2026-12-18 | Antigravity | Adicionou `AGENTS.md`, `CLAUDE.md`, `docs/STATUS.md` e `.gitignore`; confirmou Unity Hub `3.22.6` e Editor `6000.7.1f1`; inicializou Git (`main`) com commit inicial; manteve registro das texturas `LabTerrain` em standby. | Verificação de executáveis Unity e `git status`/`git log` | Aguarda próximas orientações do proprietário para Etapa 1/2. |
