# Pendências conhecidas

Backlog do que ficou de fora da refatoração (SOLID + testes). Os bugs achados durante a refatoração
foram corrigidos; o log detalhado de cada fase (F1a–T3, correções) está no histórico do git:
`git show 7941577:docs/ACHADOS.md`. Comentários de teste que citam "ACHADOS F1a #N" apontam para esse log.

## Decisões de escopo (não são bugs)

- **Colunas em UTF-16:** emoji/surrogates ocupam 2 colunas no cursor e o Backspace pode apagar só metade.
  Corrigir exige mudar o modelo do buffer (grapheme/rune).
- **"Salvar como":** não existe (feature nova). Falha de escrita já avisa o usuário.
- **`BlockAnalyzer`:** strings multilinha (verbatim, raw, template) ainda contam chaves.
- **Terminal:** shell fixo (`/bin/bash` no Linux, `powershell.exe` no Windows).

## Dívida técnica

- `PaintCache.Shared` é estático e não é thread-safe (a paralelização dos testes da View está desligada
  por isso); `EditorComponent` instancia `SyntaxProvider` direto, sem injeção.
- Testes da View que montam o `CompositionRoot` precisam de display (não rodam no CI; o CI roda só o Core).
  `WindowHost`, `FrameRenderer`, `WindowInputBinder`, `PointerInteraction` e os serviços nativos
  (`SystemClipboard`, `SystemProcessRunner`, `NativeDialogService`) têm pouca ou nenhuma cobertura.
- `EditorCommand` ainda está em `SLText.Core.Engine` (poderia ir para `Core/Input`).
- `TextBuffer.GetLines()` ainda aloca uma string por linha (a View e os renderers dependem dele).
- `InputHandler._dialogs` só é atribuído, nunca lido.
- `Undo` vazio nos comandos que não alteram texto (`MoveWord`, `MoveLines`, `ResetZoom`, `Anonymous`,
  `SearchTrigger`) — por desenho.
