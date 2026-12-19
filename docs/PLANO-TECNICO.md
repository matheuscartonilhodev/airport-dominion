# Plano técnico da prova de conceito

## Ferramentas e dependências

Inventário local realizado em 18 de dezembro de 2026. O Windows é x64, build 26300. Foram identificados o Ryzen 5 5600 e a Radeon RX 6600 com driver 32.0.21045.29003. A memória de referência é de 32 GB, conforme informado pelo proprietário. A unidade C: tinha aproximadamente 647 GiB livres. Os requisitos do editor e do Player serão confirmados com a inicialização e o primeiro build. [Requisitos do Unity 6.7 para Windows](https://docs.unity.com/en-us/engine/6000.7/manual/platform-specific/windows/requirements-and-compatibility)

| Item | Disponibilidade ou decisão |
| --- | --- |
| Unity Hub e Unity Editor | Ausentes no inventário de PATH, diretórios usuais e registros de programas instalados. Instalar via distribuição oficial mediante autorização. |
| Unity 6.7 LTS | Usar a edição Windows x64 do patch 6000.7.1f1 como referência inicial. Registrar a versão exata em `ProjectSettings/ProjectVersion.txt`. |
| Universal 3D e URP | Criar o projeto com o template **Universal 3D**. Fixar a versão resolvida do URP e dos pacotes em `Packages/manifest.json` e `Packages/packages-lock.json`. |
| Input System e UI Toolkit | Usar o pacote oficial Input System para ações da câmera e da ferramenta de prévia. Usar o UI Toolkit do Editor para UXML, USS e integração com miniaturas. |
| Windows x64 com Mono | Usar Mono para o primeiro Player e o compilador de C# do Unity. O inventário identificou o runtime .NET 8.0.21 e a listagem de SDKs veio vazia. Um SDK .NET externo, Visual Studio, o workload C++ e o Windows SDK ficam fora do lote inicial. Visual Studio C++ e Windows SDK são requisitos se a prova passar a usar IL2CPP. |
| Git e WinGet | Encontrados. Usar Git local para o laboratório depois da criação do projeto. A instalação proposta usa as distribuições oficiais da Unity. |
| Ativação Unity | Usar a conta do proprietário com um plano compatível com seus termos de elegibilidade. Avaliar a elegibilidade antes de escolher Unity Personal. |
| Ferramentas opcionais | Blender, extensões de IDE, importadores adicionais, integrações MCP e assets pagos ficam para uma etapa posterior, se a necessidade for demonstrada. |

Fontes para a configuração inicial. [Patch do Editor](https://unity.com/releases/editor/whats-new/6000.7.1f1) · [Instalação oficial do Hub](https://docs.unity.com/en-us/hub/install-hub-win-mac) · [Template Universal 3D](https://docs.unity.com/en-us/engine/6000.7/manual/render-pipelines/universal-render-pipeline/introduction/installing-and-configuring-urp/creating-a-urp-project/creating-a-new-project-with-urp) · [Versões e APIs suportadas pelo URP](https://docs.unity.com/en-us/engine/6000.7/manual/render-pipelines/universal-render-pipeline/requirements) · [Backends de scripting](https://docs.unity.com/en-us/engine/6000.7/manual/programming-environment/scripting-backends/intro) · [Termos de licença](https://unity.com/legal/editor-terms-of-service/software)

### Lote a autorizar

Instalação do **Unity Hub** e do **Unity Editor 6.7 LTS x64**. Habilitar somente os componentes necessários ao Player Windows x64 com Mono e baixar o template Universal 3D com URP e Input System oficiais. Revalidar a versão e o espaço livre antes de iniciar. Usar o diretório do laboratório como raiz do projeto. Se o Hub exigir um diretório vazio, gerar o template em uma pasta temporária separada e copiar `Assets`, `Packages` e `ProjectSettings` para o laboratório depois de conferir se os destinos estão livres.

## Configuração proposta

- **Cena única e fixa.** Um Unity Terrain de 4.000 × 4.000 m, com 1 unidade por metro e heightmap inicial de 2049 amostras por eixo. A pista ocupa uma área de pouco declive, cercada por campos, ondulações e bosques. Uma faixa de terreno visual periférico e uma linha de horizonte integram a borda jogável à paisagem. Usar Terrain Lit e testar Draw Instanced no Player. [Terrain Lit no URP](https://docs.unity.com/en-us/engine/6000.7/manual/materials-and-shaders/built-in/shaders-in-universalrp/reference/shader-terrain-lit)
- **Câmera.** Câmera ortográfica oblíqua de orientação fixa, com deslocamento por WASD e arraste, zoom com limites e foco limitado à área jogável. O HUD consome a entrada sobre seus controles.
- **Vegetação e renderização.** Árvores com silhuetas e idades variadas em grupos por umidade e relevo, arbustos nas transições e cobertura rasteira de alcance limitado. Combinar LODGroup, instanciamento dos detalhes e culling por alcance. Começar com URP Forward, Direct3D 11, cor linear, sol direcional, iluminação ambiente de céu, sombras em cascatas e SSAO moderado. Medir Direct3D 12 ou Forward+ separadamente se o profiling indicar gargalo. Confirmar os recursos em câmera ortográfica antes de incluí-los no perfil.
- **Infraestrutura.** Pista demonstrativa de 1.200 × 30 m, taxiway, pátio e três vagas, com marcações próprias. Usar prefabs visuais substituíveis e texturas PBR de grama, concreto e asfalto. Os valores servem à comparação visual e à leitura de escala.
- **Interface.** HUD em UI Toolkit, com catálogo baseado em dados simples de demonstração. Uma câmera isolada gera miniaturas de prefabs para RenderTexture e cacheia o resultado. A ferramenta amostral exibe uma prévia alinhada à grade de 5 m. O painel mostra dimensões e indicadores derivados da cena, como área pavimentada e vagas disponíveis.
- **Organização.** Reunir cenas, controles da câmera, apresentação do mundo, HUD e instrumentação em `Assets/Lab`. A prova fica concentrada no ambiente, na leitura da infraestrutura e na interação visual. Simulação de aeronaves, economia, salvamentos e migração das regras de construção pertencem a uma etapa posterior.

## Sequência de execução

1. **Ambiente.** Ativar a licença, criar o projeto Universal 3D, fixar versões e gerar um build vazio para confirmar a cadeia Windows.
2. **Cena de comparação.** Fechar escala, relevo, câmera e infraestrutura. Registrar três enquadramentos fixos para avaliar a leitura do terreno, a aproximação da pista e a densidade da vegetação.
3. **Direção visual.** Aplicar PBR, luz e vegetação com LODs. Validar a qualidade em vista geral e durante zoom. Registrar a procedência dos recursos incorporados.
4. **Experiência.** Montar HUD, miniaturas e prévia. Conferir foco da câmera, visibilidade das opções, contraste e bloqueio de cliques sobre a HUD.
5. **Medição e decisão.** Produzir Player e capturas, medir a RX 6600 e submeter a cena ao proprietário. A decisão sobre a migração fica condicionada a essa avaliação.
