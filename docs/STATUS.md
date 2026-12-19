# STATUS.md — Airport Dominion Unity Lab

- **Última atualização:** 2026-12-18 22:55 -04:00 (Antigravity)
- **Status geral:** **Etapa 3 v2 concluída e APROVADA visualmente pelo proprietário** — Cena `Assets/Lab/Scenes/LabComparison.unity` validada em `Builds/Etapa3Player/AirportDominionUnityLab.exe` (`211,50 MB`, `0` erros) e em 3 capturas reais `1920 × 1080` na RX 6600, com assets fotogramétricos CC0 reais da Poly Haven (`docs/ASSETS-PROCEDENCIA.md`), câmera ortográfica com `rigDistance` dinâmico corrigindo as sombras `4K` no chão, relevo forte (`0..260 m`) com encostas rochosas, clareira orgânica não-retangular, **35.461 instâncias** de vegetação 3D (`28.029` árvores + `7.432` arbustos em `256` setores), asfalto cinza-grafite realista e concreto em lajes quadradas. **Bastão pronto para iniciar a Etapa 4 (HUD em UI Toolkit).**
- **Tecnologia alvo:** Unity 6.7 LTS (`6000.7.1f1_d6f3d73be958`), C#, URP (`17.7.0`), Input System (`6.7.0`), UI Toolkit, Windows x64 (Mono, Direct3D 11, Linear).

## Estado Real no Disco vs. Documentos de Proposta

Os documentos iniciais (`README.md`, `docs/PLANO-TECNICO.md`, `docs/VALIDACAO.md`) ainda descrevem o diretório como "somente proposta", porém o estado real atual já inclui:

- **Unity instalado e licenciado no PC:** `Unity Hub 3.22.6`, `Unity Editor 6000.7.1f1` (`6000.7.1f1_d6f3d73be958`, módulo `windowsstandalonesupport` presente) e licença **`Unity Personal` (`Assigned`, `Unlimited`)** validada.
- **Git & GitHub:** Repositório `main` vinculado a `origin` (`https://github.com/matheuscartonilhodev/airport-dominion.git`), com `.gitignore` para Unity (incluindo `*.slnx` e `Builds/`). Commits da base até a Etapa 3 v2 (`3ad08be` → `8f41d28` + handoff) sincronizados em `origin/main`.
- **Assets CC0 reais (`Assets/Lab/External/PolyHaven/` + `docs/ASSETS-PROCEDENCIA.md`):** 4 conjuntos PBR 2K de terreno (`leafy_grass`, `forest_ground_04`, `rock_face_03`, `gravel_ground_01`) e texturas botânicas fotogramétricas 1K (`fir_tree_01`, `tree_small_02`, `island_tree_01`, `shrub_02`).
- **Módulos Runtime (`Assets/Lab/Runtime/`):**
  - `LabGridConfig.cs` (4 × 4 km, grid 5 m, `TerrainMaxHeight = 260 m`, `AirportElevation = 42 m`).
  - `LabTerrainMath.cs` (relevo dramático com serras/rochas, ravina sul, *domain warp*, clareira orgânica seguindo o formato real de pista/taxiway/pátio e splatmap de 4 camadas).
  - `LabCameraBookmark.cs` e `LabOrthographicCamera.cs` (`rigDistance` dinâmico proporcional ao zoom para as cascatas de sombra `4K` cobrirem o chão).
  - `LabSceneMetrics.cs`, `LabVegetationData.cs`, `LabVegetationInstancer.cs` e `LabScreenshotCapture.cs` (captura automática em 1080p ativada exclusivamente via `-captureViews <pasta>`).
- **Módulos Editor (`Assets/Lab/Editor/`):**
  - `LabMaterialFactory.cs` (4 `TerrainLayer`s Poly Haven com `MaskMap`, `leafy_grass_lush_diff.png`, asfaltos grafite calibrados, concreto em lajes frias neutras, `PeripheralMacroMap.png` `1024×1024` com hillshade e `RunwayRubberMask.png`).
  - `LabVegetationMeshFactory.cs` e `LabVegetationBuilder.cs` (recorte dos ramos/folhas reais dos atlas Poly Haven com dilatação alpha de 8 passadas, 4 prefabs `LODGroup` em `Assets/Lab/Prefabs/Vegetation/`: `PF_Tree_Fir`, `PF_Tree_BroadleafA`, `PF_Tree_BroadleafB`, `PF_Shrub_Forest`; `28.029` árvores + `7.432` arbustos).
  - `LabTerrainBuilder.cs`, `LabMeshPrimitives.cs`, `LabInfrastructureBuilder.cs`, `LabComparisonSceneBuilder.cs` e `LabPlayerBuilder.cs`.
- **Cena e Build local:** `Assets/Lab/Scenes/LabComparison.unity` (`74.888 m²` pavimentados, `3` vagas, `3` bookmarks, `35.461` instâncias de vegetação); executável validado em `Builds/Etapa3Player/AirportDominionUnityLab.exe` (`211,50 MB`, `0` erros, `Mono2x`, `Linear`, `Direct3D11`).
- **URP PC (`Assets/Settings/PC_RPAsset.asset` e `PC_Renderer.asset`):** `m_ShadowDistance = 2400 m`, `4` cascatas (`0.14 / 0.34 / 0.62`), `4096`, `MSAA 4×`, SSAO calibrado (`Intensity 0.45`, `Radius 0.85`, `DirectLightingStrength 0.28`, `Falloff 380`), mantendo Direct3D 11 e `m_RenderingMode` inalterados.
- `Assets/Resources/LabTerrain/` com 12 texturas originais preservadas (registro formal mantido em standby).

## Checklist das Etapas (`docs/PLANO-TECNICO.md`)

- [x] **Etapa 0 — Infraestrutura de projeto:** Unity Hub (`3.22.6`) + Unity Editor 6.7 LTS (`6000.7.1f1`) instalados e licença `Unity Personal` validada; Git local inicializado em `main` e integrado ao GitHub (`airport-dominion.git`); registro de texturas `LabTerrain` em standby.
- [x] **Etapa 1 — Ambiente:** Primeira abertura no Unity `6000.7.1f1` sem erros (`ProjectVersion.txt`, `.meta` e pacotes resolvidos), cena base registrada e build vazio Windows x64 (`Mono2x`, `Linear`, `Direct3D11`) validado (`0` erros).
- [x] **Etapa 2 — Cena de comparação (`Assets/Lab/`):** Terreno 4 × 4 km (heightmap 2049, `Draw Instanced`), entorno/horizonte 20 × 20 km, câmera ortográfica oblíqua (Input System), pista demonstrativa (1.200 × 30 m com marcações ICAO `09/27`), taxiway com *holding lines*, pátio de concreto, 3 vagas (`25 × 30 m`) em prefabs substituíveis, 3 enquadramentos fixos (`1`/`2`/`3`) e Player Windows x64 validado (`0` erros).
- [x] **Etapa 3 — Direção visual (v2 com Poly Haven CC0 — APROVADA pelo proprietário):** Assets PBR 2K e folhagens fotogramétricas CC0 incorporados e documentados, sombras `4K` reais com `rigDistance` dinâmico, relevo forte com rochas expostas, floresta densa (`28.029` árvores + `7.432` arbustos = `35.461` instâncias em clareira orgânica), asfaltos/concreto calibrados, ACES, auditoria visual em 3 capturas reais `1920 × 1080` na RX 6600 e aprovação final do proprietário.
- [ ] **Etapa 4 — Experiência (HUD):** UI Toolkit com catálogo compacto (paleta mineral/cinza-ardósia, anti-"cara de IA"), miniaturas 3D em `RenderTexture`, prévia alinhada ao grid de 5 m, painel contextual e bloqueio de cliques sobre a HUD.
- [ ] **Etapa 5 — Medição e decisão:** Build Player Windows x64, capturas 1920 × 1080 e benchmark na RX 6600 (FPS livre e travado a 60 FPS) para decisão de migração definitiva.

## Pendências, Bloqueios e Decisões Abertas

- **Pendência em standby:** registro formal de origem/licença das 12 texturas iniciais em `Assets/Resources/LabTerrain/` (criadas anteriormente pelo Codex), mantido em standby por orientação do proprietário.
- **Nenhum bloqueio ativo:** Unity `6000.7.1f1`, licença `Unity Personal`, GitHub (`origin/main`), pipeline de build Windows x64 (Mono, Direct3D 11, Linear) e captura automática `-captureViews` estão todos operacionais.

## Próximo Passo Exato (Handoff para o Próximo Agente)

1. Ler `AGENTS.md`, `docs/STATUS.md`, `docs/PLANO-TECNICO.md` e `docs/DIRECAO-ARTISTICA.md` e conferir `git status` / `git log -n 5`.
2. Iniciar a **Etapa 4 — Experiência (HUD)** em `Assets/Lab/`:
   - Construir a HUD em **UI Toolkit** (UXML/USS) seguindo a identidade anti-"cara de IA" (**proibido** dourado decorativo, glows/brilhos artificiais, caixas muito arredondadas e visual de dashboard web): painéis minerais em cinza-ardósia/translúcidos, texto e ícones brancos, azul para seleção ativa e amarelo/verde/vermelho **estritamente funcionais**.
   - Catálogo compacto na borda inferior agrupado por categorias com **miniaturas 3D reais** renderizadas via câmera isolada para `RenderTexture` (com cache).
   - Prévia de construção (*ghost preview*) alinhada ao grid lógico de **5 m** (usando `LabGridConfig.SnapToGrid` e elevação do terreno), verde/vermelho funcional e rotação imediata.
   - Painel contextual exibindo dimensões e métricas derivadas de `LabSceneMetrics` (área pavimentada e vagas disponíveis).
   - **Bloqueio de entrada sobre a HUD:** conectar `LabOrthographicCamera.ExternalPointerOverUI` para impedir cliques/scroll/arraste atravessando painéis da UI Toolkit.
3. Validar sempre com build Windows x64 (`LabPlayerBuilder`) e inspeção real das capturas `1920 × 1080` na RX 6600 via `-captureViews` antes da entrega.

## Log de Sessões (Handoff)

| Data | Agente | O que foi feito | Validação | Pendências |
| --- | --- | --- | --- | --- |
| 2026-12-18 | Codex | Criou proposta da PoC (`README.md`, `docs/*.md`), estrutura base Universal 3D/URP (`Assets/Settings`, `Packages`, `ProjectSettings`) e 12 texturas em `Assets/Resources/LabTerrain/`. | Inspeção de arquivos | Falta `ProjectVersion.txt` e `Assets/Lab/`. |
| 2026-12-18 | Antigravity | Adicionou `AGENTS.md`, `CLAUDE.md`, `docs/STATUS.md` e `.gitignore`; confirmou Unity Hub `3.22.6` e Editor `6000.7.1f1`; inicializou Git (`main`) com commit inicial (`3ad08be`); manteve registro das texturas `LabTerrain` em standby. | Verificação de executáveis Unity e `git status`/`git log` | Aguarda próximas orientações do proprietário para Etapa 1/2. |
| 2026-12-18 | Antigravity | Analisou os 2 chats do Codex; commitou docs multiagente no `Airport-Dominion` (`433d50a`); validou licença `Unity Personal` e 1ª abertura no Unity `6000.7.1f1` (`47ab73c`); integrou e enviou `main` para `airport-dominion.git`; concluiu Etapa 1 com build vazio Windows x64 (`3b6c909`). | Abertura headless (`0` erros) + `BuildEmptyWindows64Mono` (`Succeeded`, `0` erros) + `git push` | Iniciar Etapa 2 (`Assets/Lab/`). |
| 2026-12-18 | Antigravity | Enviou `3b6c909` ao GitHub e implementou a **Etapa 2** completa em `Assets/Lab/`: terreno 4 × 4 km (heightmap 2049, `Draw Instanced`), entorno 20 × 20 km, câmera ortográfica oblíqua (Input System) com 3 bookmarks (`1`/`2`/`3`), 4 prefabs substituíveis, `LabComparison.unity` e Player `Builds/Etapa2Player/AirportDominionUnityLab.exe` (`058ee34`). | `LabPlayerBuilder.BuildEtapa2Windows64Mono` (`Succeeded`, `160,96 MB`, `0` erros, código `0`) | Revisão visual, `git push` da Etapa 2 e Etapa 3. |
| 2026-12-18 | Antigravity | Enviou `058ee34` ao GitHub e implementou a Etapa 3 v1 procedural (`8d16688`). Reprovada na revisão visual do proprietário (sombras mortas pelo `rigDistance` fixo, folhagem procedural artificial, relevo tímido e asfalto escurecido). | Build Windows x64 `0` erros (sem captura) | Corrigido na Etapa 3 v2. |
| 2026-12-18 | Antigravity | **Etapa 3 v2 (`8f41d28`):** incorporou assets CC0 reais da Poly Haven (`docs/ASSETS-PROCEDENCIA.md`), recortou/dilatou ramos e folhas reais com normal maps, corrigiu `rigDistance` dinâmico para sombras `4K` reais no chão, reforçou relevo/rochas (`0..260 m`), gerou clareira orgânica cercada por `28.029` árvores + `7.432` arbustos (`35.461` instâncias), calibrou asfalto/concreto e adicionou captura automática `-captureViews`. **Aprovada visualmente pelo proprietário**, handoff registrado e commits enviados ao GitHub (`origin/main`). | `BuildEtapa3Windows64Mono` (`Succeeded`, `211,50 MB`, `0` erros) + auditoria visual de 2 rodadas em 3 capturas reais `1920 × 1080` na RX 6600 + aprovação do proprietário + `git push origin main` | Iniciar **Etapa 4** (HUD em UI Toolkit); procedência das 12 texturas iniciais do Codex em `Assets/Resources/LabTerrain/` segue em standby. |
