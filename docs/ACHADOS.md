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
