# STATUS.md — Airport Dominion Unity Lab

- **Última atualização:** 2026-12-18 (Antigravity)
- **Status geral:** **Etapa 3 concluída** — Cena `Assets/Lab/Scenes/LabComparison.unity` atualizada e validada em build Windows x64 (`Builds/Etapa3Player/AirportDominionUnityLab.exe`, `170,13 MB`, `0` erros), com relevo refinado (`RidgedFbm`, canal de drenagem sul e *domain warp*), 4 camadas PBR com `MaskMap` (AO + Smoothness derivado de `_rough` sem alterar texturas originais), mapa macro do horizonte 20 × 20 km, marcas de borracha nas zonas de toque da pista, **11.697 instâncias** de vegetação 3D (`6.377` árvores, `2.340` arbustos, `2.980` tufos de grama em `266` setores de `500 × 500 m`) com `LODGroup` e GPU instancing zero-alloc, sol oblíquo, sombras `4K` / `1.800 m` (4 cascatas), `MSAA 4×`, SSAO moderado e pós-processamento ACES. Pronto para revisão visual do proprietário e **Etapa 4** (HUD em UI Toolkit).
- **Tecnologia alvo:** Unity 6.7 LTS (`6000.7.1f1_d6f3d73be958`), C#, URP (`17.7.0`), Input System (`6.7.0`), UI Toolkit, Windows x64 (Mono, Direct3D 11, Linear).

## Estado Real no Disco vs. Documentos de Proposta

Os documentos iniciais (`README.md`, `docs/PLANO-TECNICO.md`, `docs/VALIDACAO.md`) ainda descrevem o diretório como "somente proposta", porém o estado real atual já inclui:

- **Unity instalado e licenciado no PC:** `Unity Hub 3.22.6`, `Unity Editor 6000.7.1f1` (`6000.7.1f1_d6f3d73be958`, módulo `windowsstandalonesupport` presente) e licença **`Unity Personal` (`Assigned`, `Unlimited`)** validada.
- **Git & GitHub:** Repositório `main` vinculado a `origin` (`https://github.com/matheuscartonilhodev/airport-dominion.git`), com `.gitignore` para Unity (incluindo `*.slnx` e `Builds/`). Commit `058ee34` (Etapa 2) já sincronizado no GitHub.
- **Módulos Runtime (`Assets/Lab/Runtime/`):**
  - `LabGridConfig.cs` (constantes de 4 × 4 km, grid 5 m, elevação 18 m e dimensões da infraestrutura).
  - `LabTerrainMath.cs` (relevo multi-escala com `RidgedFbm`, canal de drenagem sul, *domain warp*, exclusão da infraestrutura, mapa de bosques irregulares e splatmap de 4 camadas).
  - `LabCameraBookmark.cs` (3 enquadramentos fixos de avaliação).
  - `LabOrthographicCamera.cs` (câmera ortográfica oblíqua via Input System: WASD/setas, `Shift`, arraste botão do meio, scroll/`+`/`-`, teclas `1`/`2`/`3`, foco limitado ao mapa e gancho de bloqueio sobre HUD).
  - `LabSceneMetrics.cs` (áreas pavimentadas derivadas e contagem de vagas).
  - `LabVegetationData.cs` (`ScriptableObject` com arrays planos de espécies, setores `500 × 500 m` e matrizes).
  - `LabVegetationInstancer.cs` (renderizador GPU instanciado zero-alloc com frustum culling e troca de LOD por zoom/distância).
- **Módulos Editor (`Assets/Lab/Editor/`):**
  - `LabMaterialFactory.cs` (gera 4 `MaskMap`s URP a partir de `_rough`/`_diff` sem alterar originais, `PeripheralMacroMap.png`, `RunwayRubberMask.png`, 4 `TerrainLayer`s e materiais PBR URP Lit).
  - `LabTerrainBuilder.cs` (`TerrainData` 2049, 4 `TerrainLayer`s, splatmap 1024 e malha periférica 20 × 20 km).
  - `LabVegetationMeshFactory.cs` e `LabVegetationBuilder.cs` (texturas botânicas alpha-clip, materiais GPU-instanciados, malhas LOD0/1/2, 5 prefabs com `LODGroup` em `Assets/Lab/Prefabs/Vegetation/` e distribuição determinística em setores).
  - `LabMeshPrimitives.cs` e `LabInfrastructureBuilder.cs` (malhas com UV métrico, borracha nas zonas de toque e 4 prefabs substituíveis em `Assets/Lab/Prefabs/`).
  - `LabComparisonSceneBuilder.cs` e `LabPlayerBuilder.cs` (reconstrução da cena, sol oblíquo, sombras `4K`, SSAO moderado, `LabDaytimeVolumeProfile.asset` ACES e build Windows x64 Mono).
- **Cena e Builds locais:** `Assets/Lab/Scenes/LabComparison.unity` (`74.888 m²` pavimentados, `3` vagas, `3` bookmarks, `11.697` instâncias de vegetação); executável testável em `Builds/Etapa3Player/AirportDominionUnityLab.exe` (`170,13 MB`, `0` erros, `Mono2x`, `Linear`, `Direct3D11`).
- **URP PC (`Assets/Settings/PC_RPAsset.asset` e `PC_Renderer.asset`):** `m_ShadowDistance = 1800 m`, `m_ShadowCascadeCount = 4` (`0.08 / 0.22 / 0.48`), `m_MainLightShadowmapResolution = 4096`, `MSAA 4×` e SSAO calibrado (`Intensity 0.38`, `Radius 0.65`, `DirectLightingStrength 0.25`, `Falloff 320`), mantendo Direct3D 11 e `m_RenderingMode` inalterados.
- `Assets/Resources/LabTerrain/` com 12 texturas PBR originais preservadas (`asphalt`, `concrete`, `meadow`, `soil` — mapas `diff`, `nor_gl`, `rough`). **Registro formal de procedência mantido em standby** por orientação do proprietário.

## Checklist das Etapas (`docs/PLANO-TECNICO.md`)

- [x] **Etapa 0 — Infraestrutura de projeto:** Unity Hub (`3.22.6`) + Unity Editor 6.7 LTS (`6000.7.1f1`) instalados e licença `Unity Personal` validada; Git local inicializado em `main` e integrado ao GitHub (`airport-dominion.git`); registro de texturas `LabTerrain` em standby.
- [x] **Etapa 1 — Ambiente:** Primeira abertura no Unity `6000.7.1f1` sem erros (`ProjectVersion.txt`, `.meta` e pacotes resolvidos), cena base registrada e build vazio Windows x64 (`Mono2x`, `Linear`, `Direct3D11`) validado (`0` erros).
- [x] **Etapa 2 — Cena de comparação (`Assets/Lab/`):** Terreno 4 × 4 km (heightmap 2049, `Draw Instanced`), entorno/horizonte 20 × 20 km, câmera ortográfica oblíqua (Input System), pista demonstrativa (1.200 × 30 m com marcações ICAO `09/27`), taxiway com *holding lines*, pátio de concreto, 3 vagas (`25 × 30 m`) em prefabs substituíveis, 3 enquadramentos fixos (`1`/`2`/`3`) e Player Windows x64 validado (`0` erros).
- [x] **Etapa 3 — Direção visual:** Relevo refinado (`RidgedFbm`, canal sul, *domain warp*), 4 camadas PBR (`Terrain Lit` + `MaskMap` AO/Smoothness), mapa macro periférico, marcas de borracha na pista, vegetação 3D com `LODGroup` e GPU instancing (`6.377` árvores, `2.340` arbustos, `2.980` tufos em `266` setores), sol oblíquo, sombras `4K` (4 cascatas / `1.800 m`), `MSAA 4×`, SSAO moderado e pós-processamento ACES validados em Player Windows x64 (`0` erros).
- [ ] **Etapa 4 — Experiência (HUD):** UI Toolkit com catálogo compacto (paleta mineral/cinza-ardósia, anti-"cara de IA"), miniaturas 3D em `RenderTexture`, prévia alinhada ao grid de 5 m, painel contextual e bloqueio de cliques sobre a HUD.
- [ ] **Etapa 5 — Medição e decisão:** Build Player Windows x64, capturas 1920 × 1080 e benchmark na RX 6600 (FPS livre e travado a 60 FPS) para decisão de migração definitiva.

## Próximo Passo Exato

1. Proprietário testar `Builds/Etapa3Player/AirportDominionUnityLab.exe` (ou abrir `Assets/Lab/Scenes/LabComparison.unity` no Unity Editor) para avaliar visualmente relevo, texturas PBR, luz/sombras e vegetação 3D nos 3 enquadramentos (`1`, `2`, `3`).
2. Enviar commit da Etapa 3 ao GitHub (`git push`) quando autorizado e iniciar a **Etapa 4** (HUD em UI Toolkit + miniaturas 3D + prévia alinhada ao grid de 5 m).

## Log de Sessões (Handoff)

| Data | Agente | O que foi feito | Validação | Pendências |
| --- | --- | --- | --- | --- |
| 2026-12-18 | Codex | Criou proposta da PoC (`README.md`, `docs/*.md`), estrutura base Universal 3D/URP (`Assets/Settings`, `Packages`, `ProjectSettings`) e 12 texturas em `Assets/Resources/LabTerrain/`. | Inspeção de arquivos | Falta `ProjectVersion.txt` e `Assets/Lab/`. |
| 2026-12-18 | Antigravity | Adicionou `AGENTS.md`, `CLAUDE.md`, `docs/STATUS.md` e `.gitignore`; confirmou Unity Hub `3.22.6` e Editor `6000.7.1f1`; inicializou Git (`main`) com commit inicial; manteve registro das texturas `LabTerrain` em standby. | Verificação de executáveis Unity e `git status`/`git log` | Aguarda próximas orientações do proprietário para Etapa 1/2. |
| 2026-12-18 | Antigravity | Analisou os 2 chats do Codex; commitou docs multiagente no `Airport-Dominion` (`433d50a`); validou licença `Unity Personal` e 1ª abertura no Unity `6000.7.1f1` (`47ab73c`); integrou e enviou `main` para `airport-dominion.git`; concluiu Etapa 1 com build vazio Windows x64 (`3b6c909`). | Abertura headless (`0` erros) + `BuildEmptyWindows64Mono` (`Succeeded`, `0` erros) + `git push` | Iniciar Etapa 2 (`Assets/Lab/`). |
| 2026-12-18 | Antigravity | Enviou `3b6c909` ao GitHub e implementou a **Etapa 2** completa em `Assets/Lab/`: terreno 4 × 4 km (heightmap 2049, `Draw Instanced`), entorno 20 × 20 km, câmera ortográfica oblíqua (Input System) com 3 bookmarks (`1`/`2`/`3`), 4 prefabs substituíveis, `LabComparison.unity` e Player `Builds/Etapa2Player/AirportDominionUnityLab.exe` (`058ee34`). | `LabPlayerBuilder.BuildEtapa2Windows64Mono` (`Succeeded`, `160,96 MB`, `0` erros, código `0`) | Revisão visual, `git push` da Etapa 2 e Etapa 3. |
| 2026-12-18 | Antigravity | Enviou `058ee34` ao GitHub e implementou a **Etapa 3** completa: relevo refinado (`RidgedFbm`, canal sul, *domain warp*), `MaskMap`s PBR + 4 camadas de terreno, mapa macro periférico, marcas de borracha na pista, 5 prefabs `LODGroup` e `LabVegetationInstancer` (`6.377` árvores, `2.340` arbustos, `2.980` tufos em `266` setores), sol oblíquo, sombras `4K` / `1.800 m`, `MSAA 4×`, SSAO moderado e pós-processamento ACES; gerou `Builds/Etapa3Player/AirportDominionUnityLab.exe`. | `LabPlayerBuilder.BuildEtapa3Windows64Mono` (`Succeeded`, `170,13 MB`, `0` erros, código `0`) | Revisão visual do proprietário, `git push` da Etapa 3 e início da Etapa 4 (HUD em UI Toolkit). |
