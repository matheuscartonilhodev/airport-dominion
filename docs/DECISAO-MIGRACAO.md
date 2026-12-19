# DECISAO-MIGRACAO.md — Migração Definitiva para Unity 6.7 LTS + URP

- **Data da decisão:** 2026-12-19
- **Decisor:** Proprietário do projeto (`Airport Dominion`)
- **Motor definitivo:** **Unity 6.7 LTS (`6000.7.1f1`) + C# + URP (`17.7.0`)**
- **Referência preservada (congelada):** `Airport-Dominion/` (Godot 4.8, commit `fff44a9`)

## 1. Contexto e Evidências

A prova de conceito (Etapas 0–5) em `Airport-Dominion-Unity-Lab/` validou os requisitos visuais, arquiteturais e de desempenho na máquina de referência (**Ryzen 5 5600 · Radeon RX 6600 · 32 GB RAM · `1920 × 1080`**), conforme [BENCHMARK-ETAPA5.md](BENCHMARK-ETAPA5.md):

- **Qualidade visual aprovada:** terreno `4 × 4 km` com entorno contínuo de `20 × 20 km`, texturas PBR 2K CC0 da Poly Haven, sombras `4K` reais em `4` cascatas (`2400 m`) com `rigDistance` dinâmico, floresta densa de `35.461` instâncias (`28.029` árvores + `7.432` arbustos) e HUD mineral em UI Toolkit com miniaturas 3D reais em `RenderTexture`.
- **Desempenho comprovado em 1080p (`Direct3D 11`, `MSAA 4×`, `RenderScale = 100%`):**
  - FPS livre (pós-correção): **102,66 FPS** (`panorama`, `p95 15,34 ms`, `GC 0/0/0`), **295,26 FPS** (`movement`, `p95 4,77 ms`), **323,64 FPS** (`construction`, `p95 3,31 ms`, `GC 4/4/4`).
  - Travado a 60 FPS: **59,99 FPS** nos 3 cenários (`p95 16,71–16,74 ms`, `p99 16,74–16,78 ms`, `0` picos `> 25 ms`).
- **Estabilidade:** build Windows x64 em `13,95s` (`212,34 MB`), inicialização aquecida em `3,56s`, `470–483 MB` *Working Set*, `0` erros e `0` warnings `CS`.

## 2. Estratégia Estrutural Adotada (Opção A)

Optou-se por **evoluir este próprio repositório** (`https://github.com/matheuscartonilhodev/airport-dominion.git`), preservando o histórico Git contínuo e toda a base URP/CC0 já validada:

1. **`Assets/Game/`** passa a ser o código definitivo de produção, organizado em assemblies modulares (`.asmdef`).
2. **`Assets/Lab/`** permanece preservado como cena de regressão visual e suite de benchmark (`LabComparison.unity` + `LabBenchmarkRunner.cs`).
3. **`Airport-Dominion/` (Godot 4.8, `fff44a9`)** permanece congelado apenas como referência de regras de negócio, design e testes.

## 3. Decisão de Gameplay: Desmatamento Dedicado e Pago

Por determinação explícita do proprietário (2026-12-19):

- **Ferramenta dedicada de Desmatar (`Desmatar`)** — o jogador precisa desmatar manualmente a área florestada antes de construir infraestrutura sobre ela (`RequiresClearedLandToBuild = true`).
- **Custo financeiro:** desmatar custa créditos apenas pelas células efetivamente com mata (`ClearingCostPerCell = 350 cr` por célula `5 × 5 m` = `14 cr/m²`, valor provisório configurável em `ConstructionRulesData`).
- Áreas já limpas não geram cobrança e são rejeitadas pela ferramenta para evitar gasto acidental.

## 4. Roadmap da Migração

| Fase | Escopo | Critério de saída |
| --- | --- | --- |
| **M0** | Oficialização, docs de arquitetura, `Assets/Game/Core/` (`AirportDominion.Core.asmdef`) e testes EditMode | 100% dos testes unitários verdes + build/compilação sem erros |
| **M1** | Mundo & catálogo de 3 mapas fixos `4 × 4 km` (`Planície`, `Vale`, `Colinas`), prévia 3D, terreno vazio cercado de mata e inspeção de células | Seleção de mapas e navegação 100% operacionais em 1080p |
| **M2** | Construção real (pistas, taxiways ortogonais, pátios, vagas, demolição) + **ferramenta dedicada e paga de Desmatar** integrada à vegetação GPU instanciada + HUD UI Toolkit operacional | Fluxo completo de limpar mata → construir → expandir → demolir |
| **M3** | Cobertura completa de testes C#, build Windows x64 (`0` erros), capturas `1920 × 1080` e validação RX 6600 | Paridade total com Godot `fff44a9` + base pronta para **Marco 02.3** e **Marco 03 (Aeronaves)** |

## 5. Pendências Herdadas

- Registro formal de origem/licença das 12 texturas iniciais em `Assets/Resources/LabTerrain/` (em standby por orientação do proprietário).
