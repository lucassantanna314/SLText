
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
