# Terraria: Ruptura

Terraria: Ruptura — mod de conteúdo para Terraria Mobile (Bunny Loader). 28 chefes, Fendas, o Tear Vazio, Grimórios de Necromante, modos Ruptura e Impossível e trilha sonora própria.

## Instalação (Android)

1. Instale o **Bunny Loader** (testado na versão 0.5.15, com Terraria 1.4.5.8.1).
2. Copie os dois pacotes para o celular:
   - `Ruptura.bl` (o mod)
   - `RupturaMusica.bl` (a trilha sonora; opcional, mas sem ele o jogo toca as músicas do Terraria)
3. Abra o Bunny Loader e vá em **Pacotes > Importar pacote**. Importe `Ruptura.bl` e depois `RupturaMusica.bl`.
4. Toque em **Atualizar**, ative os dois mods e abra o jogo.

> No BlueStacks: Gerenciador de Mídia > Importar do Windows, depois siga os passos 3 e 4.

Os arquivos `.bl` não ficam neste repositório (são grandes demais); eles são distribuídos à parte.

## Estrutura

| Pasta | Conteúdo |
|---|---|
| `src/Ruptura/` | O mod: código C# (`Content/`, `Common/`), sprites (`Assets/`, `Content/**.png`), localização (`Localization/`, pt-BR e en-US), `manifest.json` e ícones |
| `src/RupturaMusica/` | Pacote da trilha sonora (`Musicas/*.ogg`) |
| `tools/` | Projetos `.csproj` e scripts Python que geram dados, sprites e o catálogo de itens |

## Compilar

Um `.bl` é um zip (sem compressão) com `manifest.json`, `description.md`, `icon.png`, `icon_small.png`,
`<Mod>.dll`, `Localization/*.hjson` e os assets (png/ogg) nos caminhos do namespace.

1. Extraia `BunnyLoader.dll` do APK do Bunny Loader e coloque ao lado de `tools/Ruptura.csproj`
   (a DLL não vem neste repositório).
2. Ajuste o caminho em `<Compile Include=...>` do `.csproj` para a pasta `src/Ruptura` do seu clone.
3. Compile com o .NET 10 SDK: `dotnet build tools/Ruptura.csproj -c Release`.
4. Monte o zip com a DLL, o manifesto, os ícones, a localização e os assets, e renomeie para `Ruptura.bl`.

## Créditos

- **João Paulo**: ideia e direção
- **Claude**: código, arte e música

Uso privado. Nenhuma licença de redistribuição é concedida por enquanto.
