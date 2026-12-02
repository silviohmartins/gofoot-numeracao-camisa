# GoFoot — Mod Numeração da Camisa (Aba Informações)

Exibe a coluna nativa de **numeração da camisa** (`Camisa`) na aba **Informações** da tela principal (`Dashboard`), carregado pelo **GoFoot Mod Loader** (`IGoFootMod`).

Compatibilidade testada: **GoFoot 0.5.0** (`minGameVersion`: `0.3.0`).

## O que muda
- Adiciona a coluna **Camisa** (ícone nativo da camisa) na aba **Informações**:
  `P | Status | Camisa | Bandeira | Nome | Fase | Carac. | L | OVR | Salário | Passe | Idade | Energia`
- **Ordenação nativa:** clicar no ícone da camisa ordena o elenco por número (e mantém a ordenação ao alternar para **Estatísticas**).
- **Edição nativa:** botão direito em qualquer jogador → **Definir número** atualiza a tabela imediatamente.
- **Alinhamento entre abas:** `P`, `Status`, `Camisa` e a borda direita de `Nome` permanecem alinhados ao alternar entre **Informações** e **Estatísticas**.
- **Hot-attach:** ao injetar com o jogo já aberto no Dashboard, a tabela atualiza na hora.

## Como usar (via GoFoot Mod Loader)
Nas propriedades do **GoFoot Playtest** na Steam → **Opções de Inicialização**:
```bat
"D:\dev\jogos\GoFoot\mods\gofoot-mod-loader\dist\GoFootLoader.exe" --launch %command%
```

## Compilar novamente
```powershell
dotnet build GoFootNumeracaoCamisa.csproj -c Release
```
O build instala automaticamente `GoFootNumeracaoCamisa.dll` e `mod.json` em `D:\dev\jogos\GoFoot\mods\gofoot-mod-loader\dist\mods\numeracao-camisa\`.

## Logs
Todos os logs deste mod são registrados em `D:\dev\jogos\GoFoot\mods\gofoot-mod-loader\dist\logs\loader.log` com o prefixo `[com.gofoot.numeracao-camisa]`.
