# BENCHMARK-ETAPA5.md — Medição, Diagnóstico Geral e Decisão

- **Data:** 2026-12-19
- **Protocolo seguido:** [VALIDACAO.md](VALIDACAO.md)
- **Executável final validado:** `Builds/Etapa5Player/AirportDominionUnityLab.exe` (`212,34 MB`, `13,95s` de build, `0` erros, `0` warnings `CS` no projeto; apenas `1` warning interno `ProjectUnlinkBuildWarning` do `com.unity.services.core`)

## 1. Ambiente, Hardware e Configuração Fixada

| Parâmetro | Valor registrado |
| --- | --- |
| CPU | AMD Ryzen 5 5600 (6 núcleos / 12 threads) |
| GPU | AMD Radeon RX 6600 (8 GB VRAM, driver `32.0.21045.29003`) |
| RAM | 32 GB (`32.656 MB` reportados pelo Unity) |
| Engine / URP | Unity `6000.7.1f1` (`d6f3d73be958`) · URP `17.7.0` (`PC_RPAsset`) |
| API / Backend / Cor | `Direct3D 11` (`level 11.1`) · `Mono2x` · `Linear` |
| Resolução | `1920 × 1080` em janela independente · `RenderScale = 100%` (`1920 × 1080` efetivo) |
| Upscaling / Res. dinâmica | Desativados |
| Anti-aliasing | `MSAA 4×` (URP) + `SMAA High` (câmera) |
| Sombras | `4096 × 4096` · `4` cascatas (`0.14 / 0.34 / 0.62`) · `2400 m` |
| Carga da cena | Terreno `4 × 4 km` (entorno `20 × 20 km`), `35.461` instâncias (`28.029` árvores + `7.432` arbustos), `74.888 m²` pavimentados, `3` vagas, HUD UI Toolkit ativa |
| Tempo de inicialização | `8,75s` (a frio, 1ª execução) · `3,56–3,57s` (cache aquecido) |
| Instrumentação | `enableFrameTimingStats: 1` · `FrameTimingManager` · `LabBenchmarkRunner.cs` (`-benchmark`) |

## 2. Resultados Oficiais da Linha de Base (`30s` aquecimento + `3 × 60s` por cenário)

### Série 1 — FPS livre (`VSync = 0`, `targetFrameRate = -1`)

| Cenário | Quadros | FPS médio | avg (ms) | p50 (ms) | p95 (ms) | p99 (ms) | max (ms) | CPU Main | Render | GPU (cob.) | Picos >16,7 / >25 ms | GC (0/1/2) |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| `panorama` | 18.770 | **104,27** | 9,59 | 9,16 | **15,06** | 16,25 | 21,07 | 1,71 ms | 7,86 ms | 9,70 ms (88%) | 84 / 0 | 5/5/5 |
| `movement` | 51.183 | **284,34** | 3,52 | 3,48 | **4,75** | 4,97 | 14,04 | 0,86 ms | 1,72 ms | 3,43 ms (99%) | 0 / 0 | 22/22/22 |
| `construction` *(pré-correção GC)* | 53.423 | **296,78** | 3,37 | 3,30 | **4,21** | 4,74 | 11,65 | 1,69 ms | 2,02 ms | 2,93 ms (63%) | 0 / 0 | **6574/6574/6574** |

> *Observação sobre o cenário `construction` pré-correção:* o runner revelou uma tempestade de GC (`~2.192` coletas/min) causada por rebuild forçado da grade local de `5 m` e alocações temporárias a cada quadro durante a varredura da prévia. O problema foi diagnosticado, corrigido e revalidado na Seção 3 abaixo.

### Série 2 — Travado a 60 FPS (`VSync = 0`, `targetFrameRate = 60`)

| Cenário | Quadros | FPS médio | avg (ms) | p50 (ms) | p95 (ms) | p99 (ms) | max (ms) | CPU Main | Render | GPU (cob.) | Picos >25 / >33,3 ms | GC (0/1/2) |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| `panorama` | 10.800 | **59,99** | 16,67 | 16,67 | **16,74** | **16,78** | 17,63 | 1,51 ms | 8,85 ms | 13,85 ms (100%) | 0 / 0 | 3/3/3 |
| `movement` | 10.800 | **59,99** | 16,67 | 16,67 | **16,71** | **16,74** | 17,13 | 1,03 ms | 2,08 ms | 9,93 ms (100%) | 0 / 0 | 5/5/5 |
| `construction` *(pré-correção GC)* | 10.800 | **59,99** | 16,67 | 16,67 | **16,71** | **16,75** | 17,60 | 1,96 ms | 2,27 ms | 9,22 ms (100%) | 0 / 0 | 1408/1408/1408 |

## 3. Verificação Pós-Correções (Build Final, FPS livre, `10s` aquecimento + `2 × 20s`)

Após corrigir todos os bugs e gargalos encontrados no diagnóstico geral (Seção 5), reexecutamos o benchmark no executável final (`Builds/Etapa5Player/AirportDominionUnityLab.exe`, `0` erros, `0` warnings `CS`):

| Cenário | FPS médio | p50 (ms) | p95 (ms) | p99 (ms) | max (ms) | CPU Main | GPU (cob.) | GC (0/1/2) | Working Set / Private | Unity Alloc |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| `panorama` | **102,66** | 9,39 | 15,34 | 16,28 | 20,72 | 1,64 ms | 9,91 ms (87%) | **0/0/0** | 472 / 1.000 MB | 438 MB |
| `movement` | **295,26** | 3,08 | 4,77 | 4,92 | 5,83 | 0,82 ms | 3,28 ms (99%) | **2/2/2** | 472 / 999 MB | 421 MB |
| `construction` | **323,64** | 3,09 | **3,31** | **3,41** | **5,25** | **0,83 ms** | 3,03 ms (100%) | **4/4/4** | 483 / 1.050 MB | 463 MB |

**Ganhos comprovados pós-correção:**
- **`construction` GC:** caiu de **`~2.192` coletas/min** para **`~6` coletas/min** (**redução de ~365×**).
- **`construction` CPU Main Thread:** caiu de `1,69 ms` para **`0,83 ms` (−51%)**.
- **`construction` FPS / p95 / max:** subiu de `296,78` para **`323,64 FPS` (+26,9 FPS)**; `p95` caiu de `4,21` para **`3,31 ms`**; `max` caiu de `11,65` para **`5,25 ms`**.
- **`movement` FPS / max:** subiu de `284,34` para **`295,26 FPS`**; `max` caiu de `14,04` para **`5,83 ms`**.
- **Memória real de processo (`psapi.dll`):** estável em **`470–483 MB` Working Set** (`998–1.050 MB` Private Bytes, `421–463 MB` Unity Allocated, `11,4–13,7 MB` Mono Used), sem crescimento progressivo entre passagens.

## 4. Verificação contra os Critérios de `docs/VALIDACAO.md`

| Critério | Meta | Resultado | Status |
| --- | --- | --- | --- |
| FPS livre — médio | `≥ 60 FPS` nos 3 cenários | `102,7 / 295,3 / 323,6 FPS` | **Aprovado com folga** |
| FPS livre — `p95` | `≤ 16,7 ms` nos 3 cenários | `15,34 / 4,77 / 3,31 ms` | **Aprovado** |
| Travado 60 FPS — `p95` | `≤ 18 ms` | `16,74 / 16,71 / 16,71 ms` | **Aprovado** |
| Travado 60 FPS — `p99` | `≤ 25 ms` | `16,78 / 16,74 / 16,75 ms` | **Aprovado** |
| Picos `> 25 ms` (travado 60) | Mínimo / sem engasgos | `0` em 32.400 quadros | **Aprovado** |
| Vistas oficiais `1920 × 1080` | Nitidez, sombras, vegetação, HUD | `official_view1..3.png` validadas | **Aprovado** |

### Comparação contextual com a referência Godot 4.8 (`fff44a9`)

| Referência (RX 6600, `1920 × 1080`, `4× MSAA`) | Visão geral | Movimento | Construção |
| --- | --- | --- | --- |
| Godot `Forward+` (livre) — cena procedural leve | 221,4 FPS / `p95` 4,84 ms | 317,7 FPS / `p95` 3,61 ms | 320,4 FPS / `p95` 3,54 ms |
| Godot `Forward+` (cap 60) | 60,5 FPS / `p95` 16,95 ms | 60,5 FPS / `p95` 16,84 ms | 60,5 FPS / `p95` 17,08 ms |
| **Unity URP** (livre, pós-correção) — cena fotogramétrica densa | **102,7 FPS / `p95` 15,34 ms** | **295,3 FPS / `p95` 4,77 ms** | **323,6 FPS / `p95` 3,31 ms** |
| **Unity URP** (cap 60) | **59,99 FPS / `p95` 16,74 ms** | **59,99 FPS / `p95` 16,71 ms** | **59,99 FPS / `p95` 16,71 ms** |

> *Contexto:* a comparação não é 1:1 porque a cena Unity carrega carga visual significativamente maior (texturas PBR 2K Poly Haven, `35.461` instâncias com folhagem recortada e normal maps, sombras `4K` em 4 cascatas com alcance `2400 m`, SSAO, ACES e entorno contínuo de `20 × 20 km`). Mesmo assim, Unity URP entrega praticamente a mesma margem em **Movimento** (`295 FPS`) e supera em **Construção** (`324 FPS` / `p95 3,31 ms`), mantendo **folga de ~1,7× acima de 60 FPS** até no pior enquadramento (**Panorama** com todas as `28.029` árvores visíveis).

## 5. Diagnóstico Completo (Etapas 0–5) e Correções Aplicadas

| # | Severidade | Arquivo / Área | Problema identificado | Correção aplicada | Verificação |
| --- | --- | --- | --- | --- | --- |
| 1 | **Alta** (perf/GC) | `LabBuildPreviewController.cs` | `SetDemoPreviewWorldPosition()` forçava `_gridDirty = true` e rebuild imediato a cada quadro + `RebuildLocalGrid()` alocava 4 `new List<>()` + `EvaluateFootprint()` alocava `float[] xs/zs` (~2.192 GC/min em `construction`). | Dirty-tracking real por delta de posição (`> 0,01 m`) e snap de célula; 4 listas de grade reutilizáveis (`_gridMinorVerts/Indices`, `_gridMajorVerts/Indices`); loop inline `-1..1` sem arrays. | GC caiu **~365×** (`2.192/min` → `~6/min`), CPU Main **−51%**, **+26,9 FPS**. |
| 2 | **Média** (telemetria) | `LabBenchmarkRunner.cs` | `Process.WorkingSet64` e `PrivateMemorySize64` retornavam `0 MB` no runtime Mono2x do Windows. | P/Invoke nativo Windows `psapi.dll` (`GetProcessMemoryInfo` com `PROCESS_MEMORY_COUNTERS_EX`), com fallback gerenciado. | Leitura real confirmada: `WS 470–483 MB`, `Private 998–1.050 MB`. |
| 3 | **Média** (CPU/GC) | `LabVegetationInstancer.cs` e `LabBuildPreviewController.cs` | Chamadas `GetComponent<Camera>()` por quadro dentro de `Update()`. | Cache de `_cachedCamera` sincronizado apenas quando a referência muda. | Confirmado no build e na rodada pós-correção (`0` erros). |
| 4 | **Baixa** (warning) | `LabBenchmarkRunner.cs` | Warnings `CS0618` por uso de `upscalingFilter` (e posteriormente `upscalerName`) obsoletos no URP `6000.7`. | Substituído por verificação direta de `urp.renderScale`. | `0` warnings `CS` e `0` erros no build final. |
| 5 | **Baixa** (limpeza) | `LabThumbnailRenderer.cs` e `LabBenchmarkRunner.cs` | Campo não utilizado `_turfBase` e ausência de null guard em `Shader.Find`; arrays temporários e `string.Format` no loop de benchmark. | Removido `_turfBase`, adicionado null guard com `LogError`, içados arrays `static readonly` e reutilizado `StringBuilder` para CSV. | `panorama` atingiu **`GC 0/0/0`**; build final limpo. |

**Checagens de integridade adicionais (todas limpas):**
- `Assets/Lab/`: `0` arquivos sem `.meta`, `0` scripts quebrados (`m_Script: {fileID: 0}`), `0` `PanelSettings` nulos em `LabComparison.unity`.
- Logs de runtime (`player_etapa5_free.log`, `player_etapa5_cap60.log`, `player_etapa5_final_captures.log`, `player_etapa5_postfix.log`): `0` erros, `0` exceções, `0` asserts.
- Capturas pós-correção (`view1..4.png`, `1920 × 1080`): `0` regressões visuais.
- Nota menor (sem impacto funcional): `EvaluateFootprint()` usa amostragem `3×3` no contorno do item (adequada para a PoC; na produção, aumentar para amostragem proporcional ao comprimento da pista).
- Nota de margem: a cena ativa executa simultaneamente `MSAA 4×` (URP) + `SMAA High` (câmera). Caso versões futuras com terminais, aviões e iluminação noturna pressionem a GPU no panorama, desligar `SMAA` ou calibrar a distância de sombra das árvores no `LOD2` oferece margem imediata adicional.

## 6. Recomendação Final para Decisão de Migração

**Recomendação técnica: MIGRAR para Unity 6.7 LTS + C# + URP.**

1. **Qualidade visual aprovada:** o salto de realismo (assets CC0 2K Poly Haven, sombras `4K` reais com `rigDistance` dinâmico, floresta densa de `35.461` instâncias e HUD mineral em UI Toolkit com miniaturas 3D) foi atingido com folga e aprovado pelo proprietário nas Etapas 3 e 4.
2. **Desempenho comprovado na RX 6600:** todos os critérios de [VALIDACAO.md](VALIDACAO.md) foram aprovados com ampla margem (`102,7–323,6 FPS` livres; `59,99 FPS` travados com `p99 ≤ 16,78 ms` e `0` picos `> 25 ms`).
3. **Estabilidade e produtividade:** build Windows x64 em `13,95s`, inicialização aquecida em `3,56s`, `~475 MB` Working Set, zero erros/warnings `CS` e zero vazamentos de memória/GC em estado estacionário.
4. **Pendência residual antes da produção definitiva:** encerrar (quando oportuno) o registro formal em standby das 12 texturas iniciais em `Assets/Resources/LabTerrain/` e decidir a arquitetura de simulação/construção definitiva no novo projeto de produção (mantendo `Airport-Dominion/` congelado como referência de regras).
