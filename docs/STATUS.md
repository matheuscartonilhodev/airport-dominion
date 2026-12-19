# STATUS.md — Airport Dominion Unity Lab

- **Última atualização:** 2026-12-18 (Antigravity)
- **Status geral:** **Etapa 2 concluída** — Cena de comparação `Assets/Lab/Scenes/LabComparison.unity` gerada e validada em build Windows x64 (`Builds/Etapa2Player/AirportDominionUnityLab.exe`, `0` erros), com terreno 4 × 4 km (`heightmap 2049`, `Terrain Lit`, `Draw Instanced`), entorno de horizonte 20 × 20 km, câmera ortográfica oblíqua com 3 enquadramentos fixos (`1`, `2`, `3`) e 4 prefabs substituíveis (pista `1.200 × 30 m` `09/27`, rede de taxiway com *holding lines*, pátio de concreto e 3 vagas `25 × 30 m`). Pronto para revisão visual do proprietário e **Etapa 3** (vegetação 3D com LOD/instanciamento e refinamento PBR/sombras).
- **Tecnologia alvo:** Unity 6.7 LTS (`6000.7.1f1_d6f3d73be958`), C#, URP (`17.7.0`), Input System (`6.7.0`), UI Toolkit, Windows x64 (Mono, Direct3D 11, Linear).

## Estado Real no Disco vs. Documentos de Proposta

Os documentos iniciais (`README.md`, `docs/PLANO-TECNICO.md`, `docs/VALIDACAO.md`) ainda descrevem o diretório como "somente proposta", porém o estado real atual já inclui:

- **Unity instalado e licenciado no PC:** `Unity Hub 3.22.6`, `Unity Editor 6000.7.1f1` (`6000.7.1f1_d6f3d73be958`, módulo `windowsstandalonesupport` presente) e licença **`Unity Personal` (`Assigned`, `Unlimited`)** validada.
- **Git & GitHub:** Repositório `main` vinculado a `origin` (`https://github.com/matheuscartonilhodev/airport-dominion.git`), com `.gitignore` para Unity (incluindo `*.slnx` e `Builds/`).
- **Módulos Runtime (`Assets/Lab/Runtime/`):**
  - `LabGridConfig.cs` (constantes de 4 × 4 km, grid 5 m, elevação 18 m e dimensões da infraestrutura).
  - `LabTerrainMath.cs` (função determinística de relevo e splatmap compartilhada entre o terreno jogável 4 × 4 km e o entorno 20 × 20 km).
  - `LabCameraBookmark.cs` (3 enquadramentos fixos de avaliação).
  - `LabOrthographicCamera.cs` (câmera ortográfica oblíqua via Input System: WASD/setas, `Shift`, arraste botão do meio, scroll/`+`/`-`, teclas `1`/`2`/`3`, foco limitado ao mapa e gancho de bloqueio sobre HUD).
  - `LabSceneMetrics.cs` (áreas pavimentadas derivadas e contagem de vagas).
- **Módulos Editor (`Assets/Lab/Editor/`):**
  - `LabMaterialFactory.cs` (configuração de `NormalMap`/anisotrópico `8×` e materiais URP Lit / Terrain Lit).
  - `LabTerrainBuilder.cs` (`TerrainData` 2049, 3 `TerrainLayer`s, splatmap 1024 e malha periférica 20 × 20 km).
  - `LabMeshPrimitives.cs` e `LabInfrastructureBuilder.cs` (malhas com UV métrico e prefabs substituíveis em `Assets/Lab/Prefabs/`: `PF_Runway_1200x30`, `PF_Taxiway_Network`, `PF_Apron_Demo`, `PF_ParkingStand_25x30`).
  - `LabComparisonSceneBuilder.cs` e `LabPlayerBuilder.cs` (reconstrução da cena e build Windows x64 Mono).
- **Cena e Builds locais:** `Assets/Lab/Scenes/LabComparison.unity` (`74.888 m²` pavimentados, `3` vagas, `3` bookmarks); executável testável em `Builds/Etapa2Player/AirportDominionUnityLab.exe` (`160,96 MB`, `0` erros, `Mono2x`, `Linear`, `Direct3D11`).
- **URP PC (`Assets/Settings/PC_RPAsset.asset`):** `m_ShadowDistance` elevado de `50 m` para `1.400 m` (4 cascatas) para permitir sombras em vista aérea ortográfica (mantendo Direct3D 11 e estrutura URP sem alteração de pipeline).
- `Assets/Resources/LabTerrain/` com 12 texturas PBR (`asphalt`, `concrete`, `meadow`, `soil` — mapas `diff`, `nor_gl`, `rough`) configuradas com `NormalMap` / trilinear / `anisoLevel 8`. **Registro formal de procedência mantido em standby** por orientação do proprietário.

## Checklist das Etapas (`docs/PLANO-TECNICO.md`)

- [x] **Etapa 0 — Infraestrutura de projeto:** Unity Hub (`3.22.6`) + Unity Editor 6.7 LTS (`6000.7.1f1`) instalados e licença `Unity Personal` validada; Git local inicializado em `main` e integrado ao GitHub (`airport-dominion.git`); registro de texturas `LabTerrain` em standby.
- [x] **Etapa 1 — Ambiente:** Primeira abertura no Unity `6000.7.1f1` sem erros (`ProjectVersion.txt`, `.meta` e pacotes resolvidos), cena base registrada e build vazio Windows x64 (`Mono2x`, `Linear`, `Direct3D11`) validado (`0` erros).
- [x] **Etapa 2 — Cena de comparação (`Assets/Lab/`):** Terreno 4 × 4 km (heightmap 2049, `Draw Instanced`), entorno/horizonte 20 × 20 km, câmera ortográfica oblíqua (Input System), pista demonstrativa (1.200 × 30 m com marcações ICAO `09/27`), taxiway com *holding lines*, pátio de concreto, 3 vagas (`25 × 30 m`) em prefabs substituíveis, 3 enquadramentos fixos (`1`/`2`/`3`) e Player Windows x64 validado (`0` erros).
- [ ] **Etapa 3 — Direção visual:** Refinamento de materiais PBR (`Terrain Lit` + mapas de smoothness/roughness), iluminação diurna, sombras em cascatas, SSAO moderado e vegetação 3D (bosques irregulares, árvores/arbustos com `LODGroup`, instanciamento e respeito à área pavimentada).
- [ ] **Etapa 4 — Experiência (HUD):** UI Toolkit com catálogo compacto (paleta mineral/cinza-ardósia, anti-"cara de IA"), miniaturas 3D em `RenderTexture`, prévia alinhada ao grid de 5 m, painel contextual e bloqueio de cliques sobre a HUD.
- [ ] **Etapa 5 — Medição e decisão:** Build Player Windows x64, capturas 1920 × 1080 e benchmark na RX 6600 (FPS livre e travado a 60 FPS) para decisão de migração definitiva.

## Próximo Passo Exato

1. Proprietário testar `Builds/Etapa2Player/AirportDominionUnityLab.exe` (ou abrir `Assets/Lab/Scenes/LabComparison.unity` no Unity Editor) para conferir escala, câmera (`WASD`, arraste botão do meio, zoom, teclas `1`/`2`/`3`) e leitura da infraestrutura.
2. Enviar commit da Etapa 2 ao GitHub (`git push`) quando autorizado e iniciar a **Etapa 3** (vegetação 3D com LOD/instanciamento + refinamento PBR/sombras).

## Log de Sessões (Handoff)

| Data | Agente | O que foi feito | Validação | Pendências |
| --- | --- | --- | --- | --- |
| 2026-12-18 | Codex | Criou proposta da PoC (`README.md`, `docs/*.md`), estrutura base Universal 3D/URP (`Assets/Settings`, `Packages`, `ProjectSettings`) e 12 texturas em `Assets/Resources/LabTerrain/`. | Inspeção de arquivos | Falta `ProjectVersion.txt` e `Assets/Lab/`. |
| 2026-12-18 | Antigravity | Adicionou `AGENTS.md`, `CLAUDE.md`, `docs/STATUS.md` e `.gitignore`; confirmou Unity Hub `3.22.6` e Editor `6000.7.1f1`; inicializou Git (`main`) com commit inicial; manteve registro das texturas `LabTerrain` em standby. | Verificação de executáveis Unity e `git status`/`git log` | Aguarda próximas orientações do proprietário para Etapa 1/2. |
| 2026-12-18 | Antigravity | Analisou os 2 chats do Codex; commitou docs multiagente no `Airport-Dominion` (`433d50a`); validou licença `Unity Personal` e 1ª abertura no Unity `6000.7.1f1` (`47ab73c`); integrou e enviou `main` para `airport-dominion.git`; concluiu Etapa 1 com build vazio Windows x64 (`3b6c909`). | Abertura headless (`0` erros) + `BuildEmptyWindows64Mono` (`Succeeded`, `0` erros) + `git push` | Iniciar Etapa 2 (`Assets/Lab/`). |
| 2026-12-18 | Antigravity | Enviou `3b6c909` ao GitHub e implementou a **Etapa 2** completa em `Assets/Lab/`: terreno 4 × 4 km (heightmap 2049, `Draw Instanced`), entorno 20 × 20 km, câmera ortográfica oblíqua (Input System) com 3 bookmarks (`1`/`2`/`3`), 4 prefabs substituíveis (pista `1.200 × 30 m` `09/27`, taxiway com *holding lines*, pátio e 3 vagas `25 × 30 m`), `LabComparison.unity` e Player `Builds/Etapa2Player/AirportDominionUnityLab.exe`. | `LabPlayerBuilder.BuildEtapa2Windows64Mono` (`Succeeded`, `160,96 MB`, `0` erros, código `0`) | Revisão visual do proprietário, `git push` da Etapa 2 e início da Etapa 3 (vegetação 3D + refinamento PBR/sombras). |
