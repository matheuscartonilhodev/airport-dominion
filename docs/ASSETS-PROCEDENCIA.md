# Procedência e Licenças de Assets Externos

Todos os assets externos incorporados nesta PoC (`Airport-Dominion-Unity-Lab`) são de domínio público (**CC0 1.0 Universal**), compatíveis com uso e distribuição comercial sem exigência de atribuição, conforme [docs/DIRECAO-ARTISTICA.md](DIRECAO-ARTISTICA.md) e [licença oficial da Poly Haven](https://polyhaven.com/license).

> **Observação:** Os 12 arquivos em `Assets/Resources/LabTerrain/` (`asphalt`, `concrete`, `meadow`, `soil`) foram criados anteriormente pelo Codex; seu registro formal segue em standby por orientação do proprietário.

## Texturas PBR de Terreno (`Assets/Lab/External/PolyHaven/Terrain/`)

| ID Poly Haven | Nome | Autor(es) | URL | Licença | Resolução | Arquivos baixados | Alterações aplicadas |
| --- | --- | --- | --- | --- | --- | --- | --- |
| `leafy_grass` | Leafy Grass | Charlotte Baglioni | https://polyhaven.com/a/leafy_grass | CC0 1.0 | 2K JPG | `leafy_grass_diff_2k.jpg`, `leafy_grass_nor_gl_2k.jpg`, `leafy_grass_rough_2k.jpg` | Conversão de `rough` em `MaskMap` URP (`Assets/Lab/Generated/Textures/`) + cópia de albedo calibrada para clareira gramada viva (`leafy_grass_lush_diff.png`). |
| `forest_ground_04` | Forest Ground 04 | Rob Tuytel, Rico Cilliers | https://polyhaven.com/a/forest_ground_04 | CC0 1.0 | 2K JPG | `forest_ground_04_diff_2k.jpg`, `forest_ground_04_nor_gl_2k.jpg`, `forest_ground_04_rough_2k.jpg` | Conversão de `rough` em `MaskMap` URP (`Assets/Lab/Generated/Textures/`). |
| `rock_face_03` | Rock Face 03 | Dario Barresi, Rico Cilliers | https://polyhaven.com/a/rock_face_03 | CC0 1.0 | 2K JPG | `rock_face_03_diff_2k.jpg`, `rock_face_03_nor_gl_2k.jpg`, `rock_face_03_rough_2k.jpg` | Conversão de `rough` em `MaskMap` URP (`Assets/Lab/Generated/Textures/`). |
| `gravel_ground_01` | Gravel Ground 01 | Rob Tuytel | https://polyhaven.com/a/gravel_ground_01 | CC0 1.0 | 2K JPG | `gravel_ground_01_diff_2k.jpg`, `gravel_ground_01_nor_gl_2k.jpg`, `gravel_ground_01_rough_2k.jpg` | Conversão de `rough` em `MaskMap` URP (`Assets/Lab/Generated/Textures/`). |

## Texturas Botânicas Fotogramétricas (`Assets/Lab/External/PolyHaven/Foliage/`)

| ID Poly Haven | Nome | Autor(es) | URL | Licença | Resolução | Arquivos baixados | Alterações aplicadas |
| --- | --- | --- | --- | --- | --- | --- | --- |
| `fir_tree_01` | Fir Tree 01 | Rob Tuytel, Rico Cilliers | https://polyhaven.com/a/fir_tree_01 | CC0 1.0 | 1K PNG | `fir_tree_01_twig_diff_1k.png`, `fir_tree_01_twig_alpha_1k.png`, `fir_tree_01_twig_nor_gl_1k.png`, `fir_tree_01_bark_diff_1k.png`, `fir_tree_01_bark_nor_gl_1k.png` | Recorte dos ramos reais do atlas + combinação em `Veg_FirTwig_RGBA.png` (e `Veg_FirTwig_Norm.png`) com dilatação de cor nas bordas transparentes para mipmaps limpos. |
| `tree_small_02` | Tree Small 02 | Rico Cilliers | https://polyhaven.com/a/tree_small_02 | CC0 1.0 | 1K PNG | `tree_small_02_leaves_diff_1k.png`, `tree_small_02_leaves_alpha_1k.png`, `tree_small_02_leaves_nor_gl_1k.png` | Recorte de folhas e galho reais do atlas e montagem de buquê denso de folhagem em `Veg_BroadleafA_RGBA.png` + `Veg_BroadleafA_Norm.png` com dilatação alpha. |
| `island_tree_01` | Island Tree 01 | Rob Tuytel, Rico Cilliers | https://polyhaven.com/a/island_tree_01 | CC0 1.0 | 1K PNG/JPG | `island_tree_01_leaves_diff_1k.png`, `island_tree_01_leaves_alpha_1k.png`, `island_tree_01_leaves_nor_gl_1k.png`, `island_tree_01_diff_1k.jpg` | Recorte das 8 folhas fotogramétricas reais e montagem de buquê denso em `Veg_BroadleafB_RGBA.png` + `Veg_BroadleafB_Norm.png` com dilatação alpha. |
| `shrub_02` | Shrub 02 | Rico Cilliers | https://polyhaven.com/a/shrub_02 | CC0 1.0 | 1K JPG/PNG | `shrub_02_diff_1k.jpg`, `shrub_02_alpha_1k.png` | Recorte das folhas fotogramétricas reais e montagem de buquê denso em `Veg_Shrub_RGBA.png` com dilatação alpha. |
