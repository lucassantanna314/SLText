# Achados da refatoração

## Triagem (F5)

### Resolvidos nesta refatoração

| Item | Origem | Como |
|------|--------|------|
| P6: undo compartilhado entre abas | F1c #3 / R2 #1 | `UndoManager` por `EditorDocument` |
| `TextBuffer.FindNext`: `limit` morta e wrap confuso; `startLine` fora do buffer lançava | F1a #1, #2 / R4 | Reescrito em `SearchSession` |
| Fechar aba antes da ativa mudava a aba ativa | F1a #9 / R2 #2 | `DocumentManager.Close` decrementa o índice |
| `SelectTab` com 0 abas lançava | F1a #10 / R2 #3 | `Select` é no-op; `ActiveOrNull` |
| Palette "Duplicate Line"/"Delete Line" não passavam pelo undo | F1c #2 / R3 #1 | Executor único no `CommandRegistry` |
| Palette "Reset Zoom" era no-op | R3 #2 | Chama `ZoomController.Reset()` |
| `SyncActiveTab` re-ligando 6 objetos; `_buffer/_cursor` presos à 1a aba; `_isDirty` global | P5, P7 / R2 #5, V4 | `DocumentViewSync`, `IsDirty` por documento |
| Params mortos em `OpenFileCommand`/`NewFileCommand` | F1c #1 (parcial) / R2 #6 | Removidos |
| Destaques de busca de outra aba estourando `Substring` | V4 #1 | Limpos ao trocar de aba |
| Arquivos da View > 400 linhas, `WindowManager` god class, `Program.cs` com `null!` | P1, P19 / V4 | `CompositionRoot`, controllers, extrações |
| Código morto: `GetDialogService`, `EditorComponent._blockAnalyzer`, `GutterRenderer.TestAttributeRegex` | F5 | Removidos |

### Pendentes (bugs preservados, não corrigidos)

Severidade sugerida pelo impacto ao usuário. Os detalhes de cada item estão nas seções originais abaixo (referência entre parênteses).

**Alta (perda de dados, travamento ou exceção)**
- `TerminalComponent` lança `ArgumentOutOfRangeException` em teclas/rolagem após fechar a última aba de terminal (T1 #2); `TerminalService.IsProcessRunning()` lança após `Stop()` (F1c #5).
- `DocumentController.Open` descarta rascunho digitado em aba sem caminho (T3 #2).
- Falha de escrita ao salvar é engolida com `Console.WriteLine` e o documento fica sujo sem aviso (T3 #7).
- `DeleteLineCommand.Undo` com buffer de 1 linha deixa 2 linhas (F1b #3).
- `TextBuffer.Delete`/`RemoveRange` sem guardas de limite (F1a #3, #4).

**Média (comportamento errado visível)**
- HTML/XML sem destaque de comentário: regra com padrão vazio (T2 #1).
- `MoveWordLeft` ignora o caractere à esquerda (F1b #1); `DeleteWordLeft` no início da linha põe o cursor no lugar errado (F1b #2).
- Auto-pairing sem pular o fechamento (`(` + `)` gera `())`) e sem pareamento condicional (F1c #4).
- Qualquer tecla sem Ctrl (Shift, Alt, Esc, F5...) marca o documento como sujo (T3 #1).
- "Undo"/"Redo" pela paleta não finalizam a digitação pendente (T3 #3).
- Clique no "x" da aba / zona de resize do terminal come os 15 px superiores das abas (T1 #3); divisor do terminal come cliques do editor (T3 #5).
- Modal não recebe teclado com a Busca aberta ou o Explorer focado (T3 #4).
- Filtro do Explorer só vê pastas já carregadas, mostra todos os filhos de pasta que casa e deixa `IsExpanded` alterado (T1 #1, #4).
- Troca de tema não recalcula as cores de sintaxe do editor (V4 #6).
- Não existe "Salvar como" (T3 #7).
- `PasteCommand` ignora seleção; `EditorInputTarget` cola via `TextCopy` estático (F1b #5, V4 #5).
- `BlockAnalyzer`: tag self-closing e chaves em strings/comentários (F1c #6).
- Saída do terminal antes do primeiro `$`/`#` é descartada no Linux (T1 #5).

**Baixa (cosmético, inconsistência ou robustez)**
- Colunas UTF-16 (emoji/surrogates) em buffer/cursor (F1a #6); `SetSelection` não clampa a âncora (F1a #7); cursor não re-clampa (F1a #8); `Insert` com `\n` (F1a #5).
- `SelectLineCommand.Undo` perde a coluna do anchor (F1b #4); `Undo` vazio/parcial em vários comandos de movimento (F1b #5).
- Tab após `a` expande snippet HTML em qualquer extensão (F1b #5).
- Extensão case-sensitive em `IndentationProvider` (F1c #7).
- CSS valor colore o espaço inicial (T2 #2); regex de teste duplicada e `[TestClass]` sem ícone (T2 #3); largura de scroll horizontal com 10 px fixos (T2 #6); `GetLines().Max` frágil (T2 #7).
- `KeyboardMapper.Normalize` só normaliza 0/1 (T3 #6).
- Itens do seletor de Run com `Category`/`Name` trocados (V4 #4); "run test" lê a linha seguinte (V4 #5); `RunSingle` `async void` (V4 #5).
- `TerminalService.ReadStream` bloqueante sem cancelamento (T1 #6, T3 #8); shell fixo `/bin/bash`/`powershell.exe` (F1c #5).
- `PaintCache.Shared` estático e não thread-safe (V4 #7); `EditorComponent` instancia `SyntaxProvider` direto (T2 #8).
- Seams ausentes nos testes da View (T3 #9); clipboard real sem round-trip testado (F1c #8).
- `EditorCommand` ainda em `SLText.Core.Engine` (R3 #5); `TextBuffer.GetLines()` ainda aloca strings (R4 #3).

---

## F1a

Achados dos testes de caracterização de Buffer/Cursor/Undo/Tabs (comportamento atual fixado em testes; nada corrigido).

1. `SLText.Core/Engine/TextBuffer.cs:59` — `FindNext`: variável `limit` calculada e nunca usada. O laço de wrap considera só a primeira ocorrência de cada linha e, na linha inicial, só aceita `foundIndex < startCol`. Sugestão: reescrever o wrap usando `limit` (ou removê-la) e buscar a última ocorrência antes do ponto de partida.
2. `TextBuffer.cs:55-62` — `FindNext` com `startLine >= LineCount` e sem match antes do limite lança `ArgumentOutOfRangeException` (o wrap indexa `lines[l]` até `startLine`). Sugestão: `startLine = Math.Min(startLine, lines.Count - 1)`.
3. `TextBuffer.cs:146` — `Delete(line, col)` sem guarda de linha: linha inválida lança (já `Backspace` ignora). Sugestão: mesma guarda de `Backspace`.
4. `TextBuffer.cs:~96` — `RemoveRange` sem validação de limites (linha fora do buffer lança; intervalo invertido multi-linha não foi testado e provavelmente lança/corrompe). Sugestão: clamp/normalizar.
5. `TextBuffer.Insert(line, col, string)` — string com `\n` não quebra linha (o `\n` fica como caractere na linha). Sugestão: documentar ou quebrar linhas (quem chama, ex. Paste, deve tratar).
6. `TextBuffer`/`CursorManager` — colunas em unidades UTF-16: emoji ocupa 2 colunas, cursor pode parar no meio do par surrogate e Backspace remove só metade. Sugestão: mover/apagar por elemento de texto (grapheme/rune) se Unicode for requisito.
7. `CursorManager.cs` `SetSelection` — âncora não é clampada ao buffer (só o cursor). Sugestão: clamp da âncora.
8. `CursorManager` — não re-clampa quando o buffer muda por fora (ex.: `RemoveLine`); Line/Column podem ficar inválidos até o próximo `SetPosition`. Sugestão: clamp defensivo nos getters ou nos comandos.
9. `SLText.Core/Engine/TabManager.cs` `CloseTab` — fechar aba antes da ativa não decrementa `ActiveTabIndex`; a aba ativa muda de identidade (exceto quando o clamp do fim a salva). Sugestão: decrementar quando `index < ActiveTabIndex`.
10. `TabManager.SelectTab` — com 0 abas, `Math.Clamp(i, 0, -1)` lança `ArgumentException`. Sugestão: retornar se `Tabs.Count == 0`.
11. `TabManager.CloseTab` e `TabInfo.IsDirty` — fechar aba não pergunta/trata dirty (responsabilidade fica no chamador); sem achado de código, só nota para R2.

## F1b

Achados nos comandos de `SLText.Core/Commands`. Cada um está fixado por um teste de caracterização (`*_Bug`) em `SLText.Core.Tests/Commands/`; nada foi corrigido.

1. **`MoveWordLeftCommand.cs` (~l.31)**: o laço parte de `i = col - 1`, ignorando o caractere à esquerda do cursor. Com o cursor logo após a 1a letra de uma palavra (`"foo bar"` col 5, `"foo.bar"` col 4) o cursor vai a 0 em vez de ao início da palavra (4 / 3). Sugestão: iniciar em `i = col`.
2. **`DeleteWordLeftCommand.cs` (~l.28-30)**: no início da linha (`col <= 0`), o `GetLineLength(line - 1)` é lido depois do `Backspace` que já uniu as linhas. O cursor vai para o fim da linha unida (col 4 em `"ab"+"cd"`) e não para o ponto da junção (col 2, como faz `BackspaceCommand`). Sugestão: ler o comprimento antes do `Backspace`.
3. **`DeleteLineCommand.cs`**: com buffer de 1 linha, `Execute` só limpa a linha (`RemoveLine` não remove a última), mas `Undo` faz `InsertLine`, deixando 2 linhas (`"abc\n"`). Sugestão: no Undo, restaurar via snapshot, ou substituir o conteúdo da linha 0 quando o buffer foi esvaziado.
4. **`SelectLineCommand.cs` `Undo`**: ao desfazer com seleção anterior, restaura só a linha do anchor (`UpdateSelectionRange`); a coluna do anchor fica 0. Sugestão: guardar e restaurar `_oldAnchorCol`.
5. **Observações (não são bugs confirmados)**: `PasteCommand` ignora seleção (o chamador precisa apagá-la antes); `DeleteSelectionCommand.Undo` e `MoveLineCommand.Undo` não restauram a seleção; Tab após `a` isolado expande o snippet HTML `<a href>` (inclusive em arquivos `.cs`); `MoveLine/MoveWord/MoveFourLines/SelectLine/ResetZoom/Anonymous/SearchTrigger` têm `Undo` vazio ou parcial. `PasteCommand` recebe o texto pronto, então foi testado sem tocar o `ClipboardService` estático, que só aparece em `InputHandler` (F1c/R1).


## F1c

Achados dos testes de caracterizacao de Arquivos/Input/Servicos (comportamento atual fixado em testes).

1. `OpenFileCommand`/`NewFileCommand` (Core/Commands): recebem `isDirtyCheck`, `SaveFileCommand`, `UndoManager` e `IDialogService`, mas ignoram todos. O fluxo "sujo -> perguntar -> salvar/nao/cancelar" NAO esta no Core; fica no callback `onFileAction` (View/WindowManager). Sugestao: mover o fluxo para um servico testavel (R2/V4) e remover parametros mortos.
2. `InputHandler.GetRegisteredCommands` (paleta): "Duplicate Line" e "Delete Line" executam `.Execute()` direto, sem `UndoManager`, entao nao sao desfeitos por Ctrl+Z/Undo da paleta (pelo atalho sao). Sugestao: R3 deve usar `ExecuteCommand` para comandos undoable.
3. P6 confirmado: o `UndoManager` e unico; apos `UpdateActiveData` (troca de aba), Ctrl+Z desfaz o comando da aba anterior (teste `UndoManager_IsSharedAcrossTabs_UndoAffectsWrongBuffer`). Corrigir na R2.
4. Auto-pairing sem "type-over": digitar `)` logo apos `(` gera `())`; tambem nao ha pareamento condicional (ex.: `'` dentro de palavra).
5. `TerminalService.IsProcessRunning()` lanca `InvalidOperationException` apos `Stop()` (Process descartado; o guard `_process.HasExited` fica fora do try). Tambem `ReadStream` usa `_process!.HasExited` em loop e depende do shell fixo `/bin/bash` / `powershell.exe`.
6. `BlockAnalyzer` (HTML/XML): tag self-closing `<b/>` e tratada como abertura e nunca fecha, impedindo o bloco do pai; so `br/hr/img/link` sao ignoradas. Chaves/colchetes dentro de strings/comentarios contam como blocos.
7. `IndentationProvider`: lookup de extensao e case-sensitive (`.HTML` cai na estrategia default).
8. Clipboard (TextCopy estatico): em Linux headless depende de xclip/wl-copy; `HandleCopy` engole a excecao (`catch { }`). Os testes de copy/cut verificam apenas o efeito no buffer; o roundtrip real com clipboard nao foi testado (aguarda `IClipboard` da R1).
9. `RunConfiguration` existe no Core (so POCO, testado); `RunService` (leitura de `launchSettings.json`) esta na View e fica para os testes da View.

## R2

Documentos e Undo por aba (`EditorDocument`, `DocumentManager`, `DocumentFactory`, `IActiveDocumentProvider`).

1. P6 corrigido: cada `EditorDocument` tem seu proprio `UndoManager`. O teste de caracterizacao `UndoManager_IsSharedAcrossTabs_UndoAffectsWrongBuffer` (que fixava o bug) foi trocado por `CtrlZ_InOneTab_DoesNotUndoTheOtherTab` (undo/redo isolados por aba).
2. Mudanca de comportamento (F1a #9): `DocumentManager.Close(i)` com `i < ActiveIndex` decrementa o indice ativo, entao a aba ativa continua a mesma (antes mudava de identidade).
3. Mudanca de comportamento (F1a #10): `DocumentManager.Select` com 0 abas e no-op (antes lancava `ArgumentException`). `Active` lanca `InvalidOperationException` sem abas; use `ActiveOrNull`.
4. Abrir arquivo sobre a unica aba vazia agora SUBSTITUI o documento (`DocumentManager.Replace`) em vez de recarregar o buffer na mesma aba; assim o historico de undo da aba vazia nao desfaz para dentro do arquivo carregado.
5. Bug antigo desaparecido: `WindowManager._buffer/_cursor` apontavam para o buffer da PRIMEIRA aba (busca, `HandleRunTest`); agora seguem o documento ativo. `_isDirty` era global, nunca voltava a false e so afetava o titulo; agora e `EditorDocument.IsDirty` por aba (titulo atualizado por `DocumentDirtyChanged`).
6. `OpenFileCommand`/`NewFileCommand` perderam os parametros mortos (buffer, cursor, dialogs, saveCommand, isDirtyCheck, undoManager) - F1c #1 parcialmente tratado; o fluxo "sujo -> perguntar" continua so em `WindowManager.CloseActiveTab` (V4).
7. Pendente para a View (V1-V4): `EditorComponent`, `StatusBarComponent` e `MouseHandler` ainda recebem buffer/cursor trocaveis (`SetCurrentData`, `UpdateActiveBuffer`, `UpdateActiveCursor`); `SyncActiveTab` ainda os re-liga. A leitura do arquivo inicial saiu do `OnLoad` (o `DocumentFactory` ja carrega).
8. Arquivo inicial ilegivel (excecao de leitura): `Program.cs` abre documento vazio sem caminho. Arquivo inexistente: documento vazio COM o caminho (como antes).

## R4

Busca/performance do buffer. Criado `SLText.Core/Editing/SearchSession.cs` (termo, resultados, indice, Next/Previous/MoveToNearest, `FindAll`/`FindNext` estaticos sem alocar string por linha, via `TextBuffer.GetLineSpan`). `TextBuffer.SearchAll`/`FindNext` delegam a ele; API publica inalterada (nova: `GetLineSpan`).

1. F1a #1 (`FindNext`, `limit` nao usada, wrap): corrigido; a variavel foi removida e o wrap devolve a primeira ocorrencia do documento que comeca antes do ponto de partida.
2. F1a #2 (`startLine >= LineCount` lancava): corrigido; linha fora do buffer recomeca do inicio (negativa vira 0,0). Teste de caracterizacao `FindNext_StartLineBeyondBuffer_Throws` atualizado para `..._DoesNotThrow`.
3. Pendente (V4): `WindowManager` ainda tem logica propria de busca (linhas ~305, 759-782) e `EditorComponent.cs:197` usa `SearchAll`; unificar com `SearchSession` na V4. `TextBuffer.GetLines()/GetLine()` ainda alocam strings (usados pela View/renderer).

## R3

Input, atalhos e paleta (`KeyChord`, `CommandRegistry`, `ShortcutMap`, `TypingSession`, `ClipboardOperations`, `ZoomController`, `LastDirectory`; `InputHandler` virou fachada de ~80 linhas).

1. Mudanca de comportamento (F1c #2): comandos desfaziveis ("Duplicate Line", "Delete Line") executados pela paleta agora passam pelo `UndoManager` e finalizam a digitacao pendente antes (o registro executa `Undoable` via executor unico).
2. Mudanca de comportamento: "Reset Zoom" da paleta disparava `OnZoomRequested(0)` (no-op na View, `FontSize += 0`); agora chama `ZoomController.Reset()` (mesmo efeito do Ctrl+0: `ResetZoomCommand`, fonte 16). Sem `IZoomable` registrado nada acontece.
3. Ctrl+C / Ctrl+V tambem estao registrados como chords no Core (Copy/Paste); a View continua interceptando-os antes de `HandleShortcut` (precisa marcar `IsDirty` ao colar), entao o caminho real nao mudou.
4. Ordem da paleta mudou: comandos do Core primeiro, depois os registrados pela View (Open Folder, Toggle Explorer/Terminal/Theme, abas, Run). Mesmos 27 itens/atalhos. "Interrupt Terminal" (Ctrl+Shift+C) fica fora da paleta, como antes.
5. `EditorCommand` continua no namespace `SLText.Core.Engine` (`Core/Engine/EditorCommand.cs`) para nao tocar `CommandPaletteComponent` (V1); pode ser movido para `Core/Input` depois.
6. Os `*_Bug` de MoveWordLeft/DeleteWordLeft foram preservados (a unificacao em `MoveWordCommand`/`DeleteRangeCommand` nao exigiu corrigi-los).
7. Pendente para a View: `WindowManager.RegisterViewCommands` e provisorio (V4 deve mover para um controller); zoom/scroll agora via `_inputHandler.Zoom.{ZoomRequested,ScrollRequested}`.

## V4

Controllers e composicao (`DocumentController`, `DocumentViewSync`, `SearchController`, `WorkspaceController`, `RunController`, `CompositionRoot`; `WindowManager` virou casca de ~35 linhas; `RunService` removido, substituido por `Core/Workspace/RunConfigurationScanner`).

1. Mudanca de comportamento (aceita): ao trocar de aba os destaques de busca do editor sao limpos. Antes `_searchResults` ficava com as posicoes do buffer anterior e, com a busca aberta, podia estourar `Substring` no render.
2. Mudanca de comportamento: clicar na aba que ja esta ativa deixou de chamar o `SyncActiveTab` completo (so finaliza a digitacao e garante a aba visivel). Selecionar a aba inicial no explorer so ocorre quando o documento ativo muda.
3. Ordem da paleta mudou de novo (cada controller registra seus comandos): Open Folder, Toggle Explorer, Toggle Terminal, Focus Explorer Search, (Interrupt, fora da paleta), Toggle Theme, Close/Next/Previous Tab, Run x3. Mesmos itens e atalhos.
4. Preservado: itens do seletor de Run usam `new EditorCommand(config.Name, "Run Configuration", ...)`, ou seja `Category = nome da configuracao` e `Name = "Run Configuration"` (argumentos trocados; a paleta exibe "Dev: Run Configuration"). Sugestao: inverter.
5. Preservado: `EditorInputTarget` cola com `TextCopy.ClipboardService` estatico (nao usa `IClipboard`), o "run test" le `GetLine(lineNumber + 1)` (linha seguinte ao atributo `[Fact]`), `RunSingle` continua `async void` com `Task.Delay(600)`.
6. Preservado: troca de tema nao recalcula as regras de sintaxe do editor (cores de sintaxe so mudam ao trocar de aba/arquivo).
7. `PaintCache.Shared` continua estatico e NAO e thread-safe: testes que montam componentes em paralelo falham com `Dictionary` corrompido; `SLText.View.Tests/Composition/AssemblyParallelism.cs` desliga a paralelizacao do assembly. Injetar `PaintCache` (ou torna-lo thread-safe) fica para depois (~30 pontos de uso).
8. `FileExplorerComponent`/`TerminalComponent`/`EditorComponent` estavam acima de 400 linhas; foram extraidos `FileTreeFilter`, `TerminalInstance`, `TerminalOutputParser`, `TerminalTabBar` e `Canvas/SelectionRenderer` (sem mudanca de logica). `EditorComponent` fica em 399 linhas: proxima extracao natural e a logica de scrollbars.

## T1

Testes de componentes da View (`SLText.View.Tests/Components`): Tab, StatusBar, Paleta, Search, Modal, FileExplorer/FileTreeFilter, Terminal/TerminalInstance/TerminalOutputParser, com render raster (`SKBitmap`) e checagem Light vs Dark. Nenhum codigo de producao alterado; os itens abaixo estao fixados como testes de caracterizacao.

1. `FileTreeFilter.Filter` / `FileExplorerComponent`: a busca so enxerga filhos de pastas ja carregadas (expandidas alguma vez); arquivos dentro de pasta nunca aberta nao aparecem no filtro. Sugestao: busca recursiva no `IFileSystem` ou carregar filhos sob demanda.
2. `TerminalComponent.HandleKeyDown/HandleSpecialKey/ApplyScroll`: depois de fechar a ultima aba, `ActiveTerminal` indexa lista vazia e lanca `ArgumentOutOfRangeException` (so `Render` e `InterruptActiveTerminal` checam). Sugestao: guardar `_terminals.Count == 0` nesses metodos.
3. `TerminalComponent.OnMouseDown`: a zona de resize (`|y - Top| < 15`) vem antes do teste de abas (altura 35), entao cliques nos 15 px superiores das abas iniciam resize em vez de selecionar/fechar. O codigo morto `Math.Abs(y - Top) < 5` no fim nunca executa.
4. `FileExplorerComponent`: com busca ativa, uma pasta que casa por causa de um filho mostra TODOS os filhos (o filtro nao poda `Children`; `FindNodeRecursive`/`RenderNode` percorrem `node.Children`). Alem disso `FileTreeFilter` muta `IsExpanded = true` e nao restaura ao limpar a busca.
5. `TerminalOutputParser`: fora do Windows toda saida antes do primeiro `$`/`#` e descartada, inclusive o texto do prompt que precede o `$` (`user@h:~$ ` vira `$ `). Teste de saida via `FakeProcessRunner` precisa comecar com `$`.
6. Testabilidade: `TerminalService.ReadStream` usa `Task.Run` bloqueante (2 threads do pool por aba) e `FakeShellProcess` so libera no `Kill`; processos de outros testes que nunca sao encerrados esgotavam o pool e faziam a entrega de saida passar de 5 s. O teste de terminal eleva `ThreadPool.SetMinThreads`. Sugestao: `TaskCreationOptions.LongRunning` no servico.
7. `ModalComponent.HandleClick` fora dos botoes consome o clique e mantem o modal aberto (intencional, fixado). `FileExplorerComponent.OnMouseDown` calcula a area das barras de rolagem sobre `_rootNodes`, ignorando a lista filtrada.

## T2

Testes do editor e estilos da View (`SLText.View.Tests/Editor/**`, `Styles/**`; render em `SKBitmap` raster, sem janela/GL).

1. Bug: `HtmlDefinition` (linha 15) e `XmlDefinition` (linha 11) tem a regra de comentario com padrao vazio (`@""`); provavelmente era `<!--.*?-->`. Comentarios HTML/XML nao sao destacados e a regex vazia casa tamanho 0 em toda posicao. Fixado em `SyntaxProviderTests.MarkupComment_RuleHasEmptyPattern_...`. Sugestao: restaurar o padrao `<!--.*?-->` (com `(?s)` se multilinha).
2. `SharedRules.GetCssRules` (valor): `(?<=:\s*)[^;{}]+` casa com o espaco inicial (`" red"`), colorindo o espaco. Inocuo visualmente; fixado em `Css_Value_IncludesLeadingSpace`.
3. `GutterRenderer` reconhece `[Fact]/[Test]/[TestMethod]` para o icone, mas `EditorComponent.HandleGutterClick` (e o `TestAttributeRegex` do proprio Gutter, nao usado) inclui `[TestClass]`; clicar em `[TestClass]` dispara run sem icone. Regex duplicada em dois arquivos.
4. `GutterRenderer.Render` calcula a largura pelo ultimo numero de linha *visivel* (`visibleLineNumbers[^1]`), nao pelo total; `EditorComponent` passa todas as linhas, entao coincide com `GetGutterWidth`.
5. `CursorManager.SetPosition` limita a linha ao buffer, logo `BracketRenderer` nunca recebe linha fora do intervalo na pratica.
6. `EditorComponent.ApplyScroll` usa 10px fixos por caractere (`maxChars * 10`) para o maximo horizontal, enquanto as scrollbars usam `MeasureText(" ")`: inconsistencia com fontes de largura diferente de 10.
7. `EditorComponent.Render/ApplyScroll/OnMouseDown` usam `GetLines().Max(...)`: lancam se o buffer devolvesse zero linhas (hoje o `TextBuffer` sempre tem >= 1).
8. Seam ausente: `EditorComponent` instancia `SyntaxProvider` e usa `PaintCache.Shared` diretamente; testado via render raster/hash de pixels, sem injecao.


## T3

Testes de input, controllers e composicao da View (`SLText.View.Tests/{Input,Layout,Controllers,Composition}`); comportamento atual fixado, nada de producao alterado.

1. **`EditorInputTarget.HandleKey` marca o documento como sujo por qualquer tecla sem Ctrl que nao seja de navegacao** (Shift, Alt, Esc, F5, F1...), mesmo sem editar. Fixado em `Editor_NonEditingKeys_MarkDocumentDirty_Bug`. Sugestao: marcar sujo so quando o buffer mudou (comparar versao/texto, ou o comando informar).
2. **`DocumentController.Open` descarta rascunho**: a "aba vazia" que e substituida por um arquivo aberto e decidida so por `FilePath == null` (nao pelo conteudo); texto digitado numa aba sem caminho some sem perguntar (`Open_OverPathlessTabWithUnsavedText_ReplacesItAndLosesDraft_Bug`). Sugestao: exigir `!IsDirty` / buffer vazio.
3. **"Undo" da paleta nao finaliza a digitacao pendente** (diferente do Ctrl+Z, que passa por `HandleShortcut` -> `_typing.Finish()`): logo apos digitar, "Edit: Undo" pela paleta nao desfaz nada (`Palette_Undo_AfterTyping_DoesNothing_Bug`). Redo tem o mesmo risco. Sugestao: `Undo`/`Redo` do `CoreCommands` chamarem `FinalizeTypingState` antes.
4. **Prioridades preservadas (documentadas em testes)**: com Busca aberta o Modal nunca recebe teclas nem chars (Busca vem antes); com o Explorer focado o Modal tambem nao recebe teclas (o Explorer consome tudo, inclusive Ctrl+atalhos); Busca aberta engole atalhos globais (Ctrl+B, Ctrl+Z...) mas a Paleta (Ctrl+Shift+P) passa na frente; com Terminal focado e Paleta aberta, Up/Down/Enter vao para o terminal (a paleta so recebe caracteres); chars com Ctrl vao para o termo da Busca (Busca antes do `CtrlCharGuard`).
5. **Zona do divisor do terminal come cliques do editor**: `TerminalInputTarget.HandleMouse` consome cliques a menos de 15 px acima do topo do terminal (ainda dentro do editor) sem focar o terminal (`Terminal_Mouse_DividerZone_IsEatenByTerminalBeforeEditor_PreservedQuirk`).
6. **`KeyboardMapper.Normalize`** so normaliza digitos 0 e 1; `Key.Number2`/`Keypad5` viram "Number2"/"Keypad5" (nenhum atalho usa, mas e assimetrico). O ramo `null` de `Normalize` e inalcancavel (sempre devolve string).
7. **Nao existe "Salvar como"**: so Ctrl+S; documento com caminho sempre sobrescreve, sem comando para escolher outro caminho. Falha de escrita (`WriteFailure`, pasta inexistente) e engolida com `Console.WriteLine` e o documento fica sujo sem avisar o usuario.
8. **Infra de teste**: cada `TerminalComponent` deixa 2 leitores bloqueados no thread pool (`FakeShellProcess` so libera no `Kill`); com ~300 testes isso esgotava o pool e a suite travava/derrubava o testhost. Resolvido com `Composition/TestCleanup.cs` (atributo de assembly que chama `ShutdownAllTerminals` apos cada teste via `TestApp.Created`). `TerminalService.ReadStream` com `Read` bloqueante sem cancelamento e a causa-raiz.
9. Seams faltantes (so relato): `EditorApp` nao expoe o `SearchComponent`, o `ExplorerInputTarget`/`MouseHandler` nem o `FrameRenderer`/`DocumentViewSync`; `EditorInputTarget` cola via `TextCopy.ClipboardService` estatico (Ctrl+V nao testado de ponta a ponta); `PlatformServices.HostFactory` nao e usado por `TestApp` (o `WindowHost` real e construido, sem abrir janela).


## Correções (Core)

Itens corrigidos em `SLText.Core` (testes `*_Bug` trocados por testes do comportamento correto):

- F1b #3: `DeleteLineCommand.Undo` com buffer de 1 linha restaura a linha única (não deixa 2 linhas).
- F1a #3, #4: `TextBuffer.Delete` ignora linha inválida; `RemoveRange` clampa linhas/colunas e normaliza intervalo invertido (sem lançar).
- F1b #1, #2: `MoveWordLeft` considera o caractere à esquerda; `DeleteWordLeft` no início da linha deixa o cursor no ponto da junção.
- F1c #4: auto-pairing pula o fechamento já presente (`(`+`)` -> `()`) e não pareia aspas após caractere de palavra (`don'`).
- T3 #3: "Undo"/"Redo" da paleta finalizam a digitação pendente (como Ctrl+Z/Ctrl+Y). O teste da View `Palette_Undo_AfterTyping_DoesNothing_Bug` ainda fixa o comportamento antigo e deve ser atualizado (fora do escopo do Core).
- F1b #5: `PasteCommand` substitui a seleção ativa (um único passo de undo; Undo restaura texto e seleção); `ClipboardOperations.Paste` não apaga mais a seleção antes.
- F1b #4, #5: `SelectLineCommand.Undo` restaura a coluna do anchor; `DeleteSelectionCommand.Undo` e `MoveLineCommand.Undo` restauram a seleção. Continuam com `Undo` vazio/parcial: `MoveWord`, `MoveLines` (4 linhas), `ResetZoom`, `Anonymous`, `SearchTrigger` (não alteram texto).
- F1a #7, #8: `CursorManager.SetSelection` clampa a âncora; `Line`/`Column`/âncora são re-clampados nos getters quando o buffer muda por fora. Efeito: comandos que alteram o buffer e depois leem `Column` precisam capturar a coluna antes (ajustado em `InsertTabCommand`).
- F1a #5: `TextBuffer.Insert(line, col, string)` quebra linhas em `\n`/`\r\n`.
- F1b #5 (snippet): snippets de marcação (`div`, `a`, `img`, `ul`, `html5`, `script`, `link`) só expandem em `.html/.htm/.razor/.cshtml` (case-insensitive); sem caminho ou outra extensão, Tab insere espaços. `cw`, `flex`, `media` mantêm a regra anterior. `InsertTabCommand` recebeu `filePath` opcional.
- F1c #7: `IndentationProvider` e `BlockAnalyzer` com extensão case-insensitive.
- F1c #6: `BlockAnalyzer` ignora tags self-closing (`<b/>`) e, no modo chaves, ignora `{ } [ ]` em strings de uma linha (`"`/`'`), comentários `//` e `/* */`. Limitação: strings multilinha (verbatim/raw/template) não são tratadas.

Não feitos: F1a #6 (colunas UTF-16/grapheme, mudança de modelo), `EditorCommand` no namespace `Engine` (R3 #5), `GetLines()` alocando strings (R4 #3).

## Correções (View)

Bugs da View/terminal corrigidos nesta rodada (testes de caracterização atualizados para o comportamento correto). Numeração = item da tarefa.

1. **Terminal**: `TerminalComponent` ignora teclas/rolagem/histórico sem abas (`ActiveOrNull`; T1 #2). `TerminalService.IsProcessRunning()` devolve `false` após `Stop()` (F1c #5). `ReadStream` agora termina no EOF (`Read` = 0, antes girava em laço) ou quando `Stop()` cancela o `CancellationToken`; roda em threads dedicadas (`LongRunning`), sem ocupar o thread pool; `TerminalService` ganhou `Dispose` (T1 #6, T3 #8). A suíte da View ficou estável 3 rodadas sem o `TestCleanup` e sem `SetMinThreads`; o `TestCleanup.cs` foi mantido (só libera threads). Saída antes do primeiro `$`/`#`: o ruído é descartado, mas o prompt (`user@h:~`) é preservado (T1 #5).
2. `DocumentController.Open`: se a única aba sem caminho tem rascunho (`IsDirty`), o arquivo abre em NOVA aba (mais seguro que perguntar e sem UI nova); aba vazia e limpa continua sendo substituída. "Sim" ao fechar aba suja só fecha se o salvar de fato limpou o documento (salvar cancelado/falho não perde mais o rascunho).
3. Falha de escrita ao salvar: `ReportingFileSystem` (decorator de `IFileSystem` usado só pelo `InputHandler`) mostra um aviso no `ModalComponent` (`ShowMessage`, botão único OK) e relança, mantendo o contrato do Core (que engole e deixa o documento sujo).
4. HTML/XML: comentário `<!--.*?-->` restaurado (por linha; o motor de destaque é por linha, não há multilinha). CSS: valor não colore mais o espaço inicial. `TestAttributes` único (gutter e clique usam a mesma regex; `[TestClass]` agora tem ícone). `ApplyScroll` usa a largura medida (`ContentWidth()`, igual às scrollbars) em vez de 10 px.
5. `EditorComponent.SetTheme` recalcula as regras de sintaxe do arquivo atual.
6. `EditorInputTarget` só marca sujo quando o texto do buffer mudou (comparação antes/depois; inclui Ctrl+X/Ctrl+Z, que antes não marcavam).
7. HitTest da aba soma o `scrollX` na zona do "×". Zona de resize do terminal: 4 px (`TerminalComponent.ResizeZoneHeight`), a barra de abas e o editor voltam a receber os cliques (código morto removido).
8. Prioridade (`InputRouter.Standard`): teclas = Modal, Paleta, Terminal, Explorer, Busca, Editor; chars = Modal, Paleta, Explorer, guard sem documento, Busca, guard Ctrl, Terminal, Editor. Modal tem prioridade com Busca/Explorer/Terminal; Paleta recebe Up/Down/Enter/Esc com terminal focado.
9. Filtro do Explorer (`FileTreeFilter` virou instância não mutante): carrega pastas sob demanda (máx. 300 pastas por filtro; ignora `.git`, `node_modules`, `bin`, `obj`), mostra só os filhos que casam, pasta que casa só pelo nome fica fechada, `IsExpanded` nunca é alterado e `ClearSearch` não recarrega mais a árvore (preserva as expansões do usuário). Rolagem/scrollbars usam a lista filtrada.
10. `EditorInputTarget` cola via `IClipboard` injetado (erro do clipboard é ignorado).
11. Run: itens do seletor com `Category = "Run Configuration"` e `Name = nome da configuração`; "run test" procura o alvo (`class/void/Task`) da própria linha até 5 linhas abaixo; `RunSingle` virou fire-and-forget seguro sobre `RunSingleAsync` (aguardável, exceções tratadas); `KeyboardMapper.Normalize` cobre dígitos 0-9 (linha e keypad) e `KeypadEnter`.

**Não feito (por escopo):** "Salvar como" (feature), `PaintCache` por DI, shell fixo, seams de teste. **Pendência fora da View:** o teste do Core `TerminalServiceTests.Stop_KillsProcess_AndIsProcessRunningThenThrows` afirma o comportamento antigo (lançar) e precisa ser trocado por "retorna false" (arquivo fora do meu escopo).
