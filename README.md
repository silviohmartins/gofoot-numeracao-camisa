# Numeração da Camisa (Aba Informações) — Mod para GoFoot

Exibe a coluna nativa de **numeração da camisa** (`Camisa`) na aba **Informações** da tela principal (`Dashboard`), carregado pelo **GoFoot Mod Loader** (`com.gofoot.numeracao-camisa`).

| Propriedade | Valor |
|---|---|
| Versão do mod | `1.0.2` |
| GoFoot Mod Loader mínimo | `1.0.0` |
| GoFoot mínimo | `0.3.0` |
| Testado no GoFoot | `0.6.2` |
| Sessões online | Sim (`allowOnline: true` — alteração puramente visual/UI) |

## O que muda

- **Coluna `Camisa` na aba Informações:** adiciona o ícone nativo de camisa à tabela do elenco:
  `P | Status | Camisa | Bandeira | Nome | Fase | Características | L | OVER | Salário | Passe | Idade | Energia`
- **Ordenação nativa:** clicar no cabeçalho de `Camisa` ordena o elenco pelo número (e mantém a ordenação ao alternar para a aba **Estatísticas**).
- **Edição nativa:** clicar com o botão direito em qualquer jogador → **Definir número** atualiza a tabela imediatamente.
- **Alinhamento entre abas:** `P`, `Status`, `Camisa` e a borda direita de `Nome` permanecem alinhados ao alternar entre **Informações** e **Estatísticas** (com fallback automático para janelas estreitas).
- **Compatibilidade futura:** lê a definição original de colunas do jogo em tempo de execução; se uma atualização do GoFoot adicionar a coluna nativamente, mantém a ordem original sem duplicá-la.

## Requisitos

- **GoFoot** (Windows / Steam)
- **[GoFoot Mod Loader](https://gofoot-forge.smmm.com.br/pt/projects/gofoot-mod-loader)** (`v1.0.0` ou mais novo) — código-fonte e releases disponíveis no [GitHub](https://github.com/silviohmartins/gofoot-mod-loader).

## Instalação

> Nos exemplos abaixo, `<PastaDoJogo>` representa o diretório onde o GoFoot está instalado no seu computador. Para encontrá-lo na Steam: clique com o botão direito em **Gofoot** → **Gerenciar** → **Ver arquivos locais**.

1. Instale o **[GoFoot Mod Loader](https://gofoot-forge.smmm.com.br/pt/projects/gofoot-mod-loader)** seguindo as instruções do loader na `<PastaDoJogo>\`.
2. Baixe o pacote `numeracao-camisa-v<versão>.zip` na seção de releases deste mod.
3. Extraia o conteúdo em `<PastaDoJogo>\GoFootLoader\mods\`, resultando em `<PastaDoJogo>\GoFootLoader\mods\numeracao-camisa\` com `GoFootNumeracaoCamisa.dll` e `mod.json`.
4. Abra o **GoFoot** normalmente pela Steam (não é necessário configurar Opções de Inicialização) e confirme que **Numeração da Camisa (Aba Informações)** aparece como **ATIVO** no botão **Mods** do menu principal.

Estrutura esperada na pasta do jogo:

```text
<PastaDoJogo>\
└── GoFootLoader\
    ├── mods\
    │   └── numeracao-camisa\
    │       ├── mod.json
    │       └── GoFootNumeracaoCamisa.dll
    └── logs\
        └── loader.log                       (logs com prefixo [com.gofoot.numeracao-camisa])
```

## Solução de Problemas e Logs

- **Logs:** todos os logs deste mod ficam em `<PastaDoJogo>\GoFootLoader\logs\loader.log` com o prefixo `[com.gofoot.numeracao-camisa]`.
- **Desativar ou remover:** desative pelo botão **Mods** no menu principal do jogo (vale ao reiniciar), inicie em Modo Seguro segurando `Shift`, ou apague a pasta `<PastaDoJogo>\GoFootLoader\mods\numeracao-camisa\`.

## Desenvolvimento (Compilação)

### Pré-requisitos

- **.NET 8 SDK**
- **GoFoot** instalado (para referenciar `BrasfootRevival.dll` e `GodotSharp.dll`)
- **GoFoot Mod Loader** instalado no jogo ou compilado localmente a partir do [repositório do loader](https://github.com/silviohmartins/gofoot-mod-loader) (para referenciar `GoFootLoader.Core.dll`)

### Compilar

Informe os caminhos da sua máquina via propriedades MSBuild (`GameDir` e `ModLoaderDistDir`):

```powershell
dotnet build GoFootNumeracaoCamisa.csproj -c Release `
  -p:GameDir="<PastaDoJogo>" `
  -p:ModLoaderDistDir="<PastaComGoFootLoaderCore>"
```

- `<PastaComGoFootLoaderCore>` pode apontar para `<PastaDoJogo>\GoFootLoader` (loader instalado na pasta do jogo) ou para a pasta `dist` de um clone local do GoFoot Mod Loader.
- Quando `GoFootLoader.Core.dll` existe em `ModLoaderDistDir`, o build também copia automaticamente `GoFootNumeracaoCamisa.dll` e `mod.json` para `$(ModDeployDir)` (padrão: `$(ModLoaderDistDir)\mods\numeracao-camisa`). Você pode sobrescrever o destino com `-p:ModDeployDir="<OutraPasta>"`.
- Ao anexar o mod em desenvolvimento com um `Dashboard` já aberto (*hot-attach*), o mod atualiza a tabela imediatamente.
