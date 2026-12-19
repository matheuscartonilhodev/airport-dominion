# ARQUITETURA-UNITY.md — Arquitetura Modular de Produção

## 1. Visão Geral

O código de produção do **Airport Dominion** em Unity 6.7 LTS (`6000.7.1f1`) vive em `Assets/Game/`, completamente desacoplado da cena de regressão/benchmark `Assets/Lab/`.

A separação em **Assembly Definitions (`.asmdef`)** garante compilação rápida, baixo acoplamento e testabilidade headless da lógica de domínio sem depender de cenas abertas.

## 2. Mapa de Assemblies

| Pasta | Assembly | Fase | Responsabilidade |
| --- | --- | --- | --- |
| `Assets/Game/Core/` | `AirportDominion.Core` | **M0** | Domínio puro: `WorldGrid`, `GridRect`, `MapSpec`/`MapProfileKind`, `ConstructionRulesData`, `ForestGridState` (e, na M2, `ConstructionPlan`, `ConstructionSite`, `TaxiwayNetwork`). |
| `Assets/Game/Runtime/` | `AirportDominion.Game` | M1/M2 | MonoBehaviours de terreno, câmera ortográfica, vegetação GPU instanciada com remoção por setor (`500 m`), controladores de construção/desmatamento e HUD em UI Toolkit. |
| `Assets/Game/Editor/` | `AirportDominion.Game.Editor` | M1 | Autoria e *bake* determinístico dos 3 mapas (`Planície`, `Vale`, `Colinas`), geração de cenas, prefabs e builds Windows x64. |
| `Assets/Game/Tests/EditMode/` | `AirportDominion.Tests.EditMode` | **M0** | Testes unitários NUnit executáveis via Unity Test Framework (`-testPlatform EditMode`). |
| `Assets/Lab/` | `Assembly-CSharp` | PoC preservada | Cena de regressão visual (`LabComparison.unity`), capturas `-captureViews` e benchmark `-benchmark`. |

## 3. Invariantes de Mundo e Grid

- **Escala:** `1 unidade Unity = 1 metro`.
- **Célula lógica:** `5 × 5 m` (`WorldGrid.CellSize = 5f`).
- **Mapas iniciais:** `800 × 800` células (`4.000 × 4.000 m`), centrados em `(0, y, 0)`, cobrindo `[-2000, +2000]` em `X` e `Z`.
- **Conversão de borda:** paridade exata com `world_grid.gd` (Godot `fff44a9`): o limite externo exato (`+2000 m`) pertence à célula `799`; qualquer ponto fora de `[-2000, +2000]` retorna `WorldGrid.NoCell` (`-1, -1`).
- **Setores espaciais de vegetação:** `100 × 100` células (`500 × 500 m`), produzindo `8 × 8 = 64` setores por mapa para culling e atualização incremental após desmatamento.

## 4. Regras de Construção e Desmatamento (`ConstructionRulesData`)

Espelha exatamente `config/construction_rules.tres` do protótipo Godot (`fff44a9`), acrescido da regra aprovada de desmatamento dedicado:

| Elemento | Dimensões permitidas | Declive máx. | Custo provisório |
| --- | --- | ---: | ---: |
| Saldo inicial | — | — | `2.000.000 cr` |
| **Desmatar** *(dedicado)* | Retângulo de células (`≥ 1` célula com mata) | Sem limite | **`350 cr` / célula** (`14 cr/m²`) |
| Pista | `150–3.000 m` × `20 / 30 / 45 m` | `2,5%` | `55 cr/m²` |
| Taxiway | `10–2.000 m` × `15 / 25 / 35 m` | `4,0%` | `36 cr/m²` |
| Pátio | `20–1.000 m` por lado | `2,5%` | `30 cr/m²` |
| Vaga | `25 × 30 m` (rotação `90°`) | `2,0%` | `12.500 cr` |
| Demolição | Elemento inteiro (protege pátio com vagas) | — | Reembolso `0%` |

## 5. Desmatamento (`ForestGridState`)

1. Mantém um array compacto `byte[dimensions.x * dimensions.y]` (`640 KB` para `800 × 800`), com acesso `O(1)` e zero alocação por célula.
2. `EstimateClearing(area, rules, currentBalance)` calcula exatamente quantas células dentro de `area` possuem mata, a área em m², o custo total (`forestedCells * ClearingCostPerCell`) e os setores de `500 m` afetados.
3. `ApplyClearing(...)` é **atômico**: só debita créditos e altera o grid se a área estiver dentro dos limites, possuir ao menos `1` célula com mata e o saldo for suficiente. Em seguida dispara o evento `OnAreaCleared` com a lista de setores afetados para que a apresentação (M2) oculte/reconstrua apenas os batches instanciados necessários.
4. Na M2, toda proposta de construção verificará `forestGrid.IsAreaClearOfForest(rect)` quando `rules.RequiresClearedLandToBuild` for `true`.

## 6. Catálogo de Mapas Fixos (`MapSpec`)

| ID estável | Nome | Perfil | Seed | Células |
| --- | --- | --- | ---: | --- |
| `planicie` | Planície | `Plain` (`1`) | `4137` | `800 × 800` |
| `vale` | Vale | `Valley` (`0`) | `27419` | `800 × 800` |
| `colinas` | Colinas | `Hills` (`2`) | `-9876` | `800 × 800` |
