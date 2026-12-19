# Protocolo de validação

## Máquina e reprodução

Ryzen 5 5600, Radeon RX 6600 e 32 GB de RAM como referência. O benchmark roda no Player Windows x64 em uma janela independente. Registrar versão do Unity, URP, driver, API gráfica, backend, configurações do build e preset de qualidade juntamente com cada resultado. A referência de Godot permanece no commit `fff44a9` e seus resultados são contexto para o experimento. Uma comparação direta de engines requer carga de cena, câmera e qualidade equivalentes.

## Teste gráfico e de interface

| Vista | Evidência a coletar |
| --- | --- |
| Panorama ortográfico | Terreno de 4 × 4 km integrado ao entorno, transições de relevo, densidade dos bosques e leitura das áreas livres. |
| Aproximação sobre pista e pátio | Nitidez das marcações, aparência de grama, concreto e asfalto, detalhe de vegetação e estabilidade de sombras durante zoom. |
| Construção em uso | Categoria selecionada, miniaturas 3D, prévia no solo, painel contextual e indicadores de área e vagas. Verificar que a HUD bloqueia a ação no terreno e que fechá-la não interrompe a câmera. |

Em cada vista, gravar uma captura em 1920 × 1080 e um trecho de movimento. O proprietário avalia se o conjunto tem realismo suficiente e se a HUD é legível e própria antes da decisão de migrar.

## Teste de desempenho em 1920 × 1080

1. Fixar saída e resolução interna em 1920 × 1080, escala de renderização de 100%, preset e API gráfica registrados. Desativar resolução dinâmica e upscaling para a linha de base.
2. Medir três cenários repetíveis. Panorama, deslocamento com aproximação e construção com catálogo e prévia ativos. Fazer aquecimento de 30 segundos e três passagens de 60 segundos por cenário. Separar eventual carregamento de shaders a frio dos testes aquecidos.
3. Registrar FPS médio, p50/p95/p99 do tempo de quadro, CPU principal, thread de renderização e GPU quando medíveis, além de memória de processo e resolução efetiva. Usar o Frame Timing Manager para as amostras, com uma passagem separada de diagnóstico no Profiler e Frame Debugger. [Coleta oficial de tempos de quadro](https://docs.unity.com/en-us/engine/6000.7/manual/analysis/graphics-performance-profiling/profile-rendering/frame-timing-manager/get-timing-data)
4. Executar a série livre com VSync desligado e sem limite de FPS para medir a margem. Repetir com limite de 60 FPS para verificar a cadência. Fixar os mesmos enquadramentos, vegetação e infraestrutura em cada comparação.

## Critério proposto de aprovação

- **Desempenho.** Na série livre em 1080p, meta de pelo menos 60 FPS médios e p95 até 16,7 ms nos três cenários. Na série limitada a 60 FPS, avaliar p95 até 18 ms e p99 até 25 ms. Anotar picos repetidos durante pan, zoom e abertura do catálogo. Se a meta ficar fora do alcance, registrar o gargalo e reavaliar as mudanças de qualidade em passagens separadas.
- **Visual e uso.** Aprovação do proprietário nas três vistas, com horizonte integrado, vegetação variada, materiais verossímeis, iluminação estável e leitura clara das ferramentas.
- **Decisão.** A conclusão relaciona os tempos medidos ao preset visual aprovado. A migração completa depende desse resultado e da decisão do proprietário.

Estado atual. Protocolo preparado, com medições pendentes da instalação autorizada e da implementação da cena.
