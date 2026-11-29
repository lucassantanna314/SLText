# Pendências conhecidas

Backlog do que ficou de fora da refatoração (SOLID + testes). Os bugs achados durante a refatoração
foram corrigidos; o log detalhado de cada fase (F1a–T3, correções) está no histórico do git:
`git show 7941577:docs/ACHADOS.md`. Comentários de teste que citam "ACHADOS F1a #N" apontam para esse log.

## Decisões de escopo (não são bugs)

- **`BlockAnalyzer`:** strings multilinha (verbatim, raw, template) ainda contam chaves.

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
- **Limitações restantes do cursor por grapheme cluster:** o clique converte pixel em coluna assumindo largura
  fixa de caractere e depois encaixa na fronteira (com emoji, mais largo, o ponto clicado pode ficar levemente
  deslocado); a busca seleciona por `term.Length` (um termo que termina no meio de um cluster encaixa para
  trás); colar não encaixa o cursor depois de inserir; `GraphemeBoundaries.Snap` varre a linha desde o início
  (O(n)) quando há clusters, ASCII puro continua sem alocação.
- **Terminal integrado:** é uma emulação mínima sobre pipes (sem pty). Faz cores ANSI (16/256/truecolor, negrito,
  reverso), `\r`, `ESC[nC/D/G/K` e eco do readline, mas não tem tela alternativa, posicionamento absoluto de cursor,
  redimensionamento (SIGWINCH) nem teclas especiais; programas de tela cheia (`vim`, `htop`, Claude Code) não funcionam.
  Os ícones da Nerd Font dependem de ela estar instalada em uma pasta padrão de fontes (`NerdFontLocator`); sem ela
  aparecem os quadradinhos. O `SkiaSharp.NativeAssets.Linux.NoDependencies` não enxerga fontes do usuário nem acha
  glifos por caractere.

