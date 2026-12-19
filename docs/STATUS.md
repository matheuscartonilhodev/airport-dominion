# STATUS.md — Airport Dominion Unity Lab

- **Última atualização:** 2026-12-18 (Antigravity)
- **Status geral:** Etapa 1 em andamento — licença **Unity Personal** confirmada ativa, primeira abertura no Editor `6000.7.1f1` concluída com código `0` e zero erros de compilação (`ProjectSettings/ProjectVersion.txt`, `.meta` e pacotes resolvidos); falta apenas gerar o build vazio Windows x64 (Mono) para fechar a Etapa 1 e iniciar `Assets/Lab/`.
- **Tecnologia alvo:** Unity 6.7 LTS (`6000.7.1f1_d6f3d73be958`), C#, URP (`17.7.0`), Input System (`6.7.0`), UI Toolkit, Windows x64 (Mono).

## Estado Real no Disco vs. Documentos de Proposta

Os documentos iniciais (`README.md`, `docs/PLANO-TECNICO.md`, `docs/VALIDACAO.md`) ainda descrevem o diretório como "somente proposta", porém o estado real atual já inclui:

- **Unity instalado e licenciado no PC:** `Unity Hub 3.22.6`, `Unity Editor 6000.7.1f1` (`6000.7.1f1_d6f3d73be958`, módulo `windowsstandalonesupport` presente) e licença **`Unity Personal` (`Assigned`, `Unlimited`)** validada via Editor em modo batch.
- **Git local:** Inicializado em `main` com `.gitignore` para Unity (incluindo `*.slnx`); aguardando definição do repositório remoto GitHub (`https://github.com/matheuscartonilhodev/airport-dominion.git`).
- `ProjectSettings/ProjectVersion.txt` gerado oficialmente pelo Editor: `6000.7.1f1 (d6f3d73be958)`.
- `Packages/manifest.json` e `Packages/packages-lock.json` resolvidos pelo Editor (`72` pacotes registrados, incluindo URP `17.7.0`, Input System `6.7.0`, UI Toolkit e Test Framework `1.9.0`).
- `Assets/Settings/` com perfis URP (`PC_RPAsset`, `PC_Renderer`, `Mobile_RPAsset`, `Mobile_Renderer`, `DefaultVolumeProfile`, `SampleSceneProfile`, `UniversalRenderPipelineGlobalSettings`) e `.meta` gerados.
- `Assets/InputSystem_Actions.inputactions` presente.
- `Assets/Resources/LabTerrain/` com 12 texturas PBR (`asphalt`, `concrete`, `meadow`, `soil` — mapas `diff`, `nor_gl`, `rough`) e respectivos `.meta`, geradas pelo Codex. **Registro formal de procedência mantido em standby** por orientação do proprietário.

## Checklist das Etapas (`docs/PLANO-TECNICO.md`)

- [x] **Etapa 0 — Infraestrutura de projeto:** Unity Hub (`3.22.6`) + Unity Editor 6.7 LTS (`6000.7.1f1`) instalados e licença `Unity Personal` validada; Git local inicializado em `main` com `.gitignore`; registro de texturas `LabTerrain` em standby.
- [ ] **Etapa 1 — Ambiente:** ~~Abrir o projeto no Unity Editor para gerar `ProjectSettings/ProjectVersion.txt` e validar pacotes~~ *(concluído, 0 erros)*; **falta:** commitar metadados iniciais e gerar o build vazio Windows x64 (Mono).
- [ ] **Etapa 2 — Cena de comparação (`Assets/Lab/`):** Terreno 4 × 4 km (heightmap 2049), entorno/horizonte, câmera ortográfica oblíqua, pista demonstrativa (1.200 × 30 m), taxiway, pátio e 3 vagas, mais 3 enquadramentos fixos.
- [ ] **Etapa 3 — Direção visual:** Materiais PBR (`Terrain Lit`), iluminação diurna, sombras em cascatas, SSAO moderado, vegetação com LODGroup e instanciamento.
- [ ] **Etapa 4 — Experiência (HUD):** UI Toolkit com catálogo compacto, miniaturas 3D em `RenderTexture`, prévia alinhada ao grid de 5 m, painel contextual e bloqueio de cliques sobre a HUD.
- [ ] **Etapa 5 — Medição e decisão:** Build Player Windows x64, capturas 1920 × 1080 e benchmark na RX 6600 (FPS livre e travado a 60 FPS) para decisão de migração definitiva.

## Próximo Passo Exato

1. Confirmar mapeamento do remoto GitHub (`https://github.com/matheuscartonilhodev/airport-dominion.git`) e autorização de `git push`.
2. Concluir a **Etapa 1** gerando o build vazio Windows x64 (Mono) e commitar `ProjectVersion.txt` + `.meta` + `manifest.json`/`packages-lock.json`.
3. Iniciar a **Etapa 2** (`Assets/Lab/`: cena de 4 × 4 km, terreno, câmera ortográfica e infraestrutura demonstrativa).

## Log de Sessões (Handoff)

| Data | Agente | O que foi feito | Validação | Pendências |
| --- | --- | --- | --- | --- |
| 2026-12-18 | Codex | Criou proposta da PoC (`README.md`, `docs/*.md`), estrutura base Universal 3D/URP (`Assets/Settings`, `Packages`, `ProjectSettings`) e 12 texturas em `Assets/Resources/LabTerrain/`. | Inspeção de arquivos | Falta `ProjectVersion.txt` e `Assets/Lab/`. |
| 2026-12-18 | Antigravity | Adicionou `AGENTS.md`, `CLAUDE.md`, `docs/STATUS.md` e `.gitignore`; confirmou Unity Hub `3.22.6` e Editor `6000.7.1f1`; inicializou Git (`main`) com commit inicial; manteve registro das texturas `LabTerrain` em standby. | Verificação de executáveis Unity e `git status`/`git log` | Aguarda próximas orientações do proprietário para Etapa 1/2. |
| 2026-12-18 | Antigravity | Analisou as duas conversas históricas do ChatGPT/Codex; commitou docs multiagente no `Airport-Dominion` (`433d50a`); validou acesso ao remoto vazio `airport-dominion.git`; validou licença `Unity Personal` e executou a 1ª abertura headless no Unity `6000.7.1f1` (gerando `ProjectVersion.txt`, `.meta` e resolução de 72 pacotes); adicionou `*.slnx` ao `.gitignore`. | `Unity.exe -batchmode -nographics -quit` (código `0`, 4.628 assets, 0 erros de compilação) e `git ls-remote` | Confirmar qual repo local ligar a `airport-dominion.git` + autorização de `git push`; gerar build vazio Windows x64 (Etapa 1). |
