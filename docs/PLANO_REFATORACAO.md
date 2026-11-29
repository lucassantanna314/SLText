# Plano de Refatoração do SLText

> Objetivo: aplicar SOLID (interfaces, responsabilidade única, inversão de dependência), eliminar
> código repetido, tornar a `View` sustentável e criar projetos de teste para `Core` e `View`
> cobrindo todas as funções operacionais do editor.
>
> Este documento é o contrato para os sub-agentes (Sonnet 5.5). Cada fase tem escopo, arquivos
> que o agente "possui", critérios de aceite e dependências. **Leia as Regras Gerais antes de começar.**

---

## 0. Contexto para retomar (leia primeiro se o contexto foi limpo)

### 0.1 Estado do repositório (28/11/2026)
- Repo: `/home/lucas/Dev/SLText` (GitHub `lucassantanna314/SLText`), branch `main` == `origin/main` no commit `1e5e5e6`.
- Solução `SLText.slnx` com **2 projetos**: `SLText.Core` e `SLText.View`, ambos `net10.0`. SDK local: .NET 10.0.401. **Não existe nenhum projeto de teste** (qualquer pasta `SLText.Core.Tests` antiga não está no repo).
- `docs/` (este plano) está **não commitado**. Commitar na branch `refactor`, não na `main`.
- Esta versão é o SLText **sem compilador/Roslyn**: o usuário removeu o LSP de propósito (consumo de RAM; ele já desligou o C# Dev Kit do VS Code pelo mesmo motivo). **Não reintroduzir Roslyn/LSP/IntelliSense.** A versão antiga está na tag local+remota `com-compilador`.
- Plataforma de desenvolvimento: Fedora, **Wayland**, GNOME. O usuário fala português.

### 0.2 Armadilhas já conhecidas (não repetir)
1. **Qualquer push na `main` dispara o release** (`.github/workflows/release.yml` gera `.deb`, `.rpm`, `.exe` e uma tag `v0.<run_number>`). Por isso: trabalhar em branch `refactor`, **nunca fazer push sem o usuário pedir**, e só mergear na `main` no fim de fase aprovada.
2. **`OnLoad` do `WindowManager` (Wayland/GL)**: usa `GRGlInterface.Create(proc => glContext.GetProcAddress(proc))` do GLFW. O `GRGlInterface.Create()` sem argumentos retorna `null` em Wayland e derruba o app com `ArgumentNullException (context)`. **Preservar essa lógica exatamente** ao extrair o `WindowHost`.
3. **`.rpm`**: o publish single-file traz `libSkiaSharp.so`, `libnfd.so`, `libglfw.so.3` e `Assets/` ao lado do executável. O RPM instala a pasta inteira em `/usr/lib/sltext` com launcher em `/usr/bin/sltext` (`Installer/sltext.spec`). Não mexer nisso na refatoração.
4. O workflow usa .NET `10.0.x` (antes estava 8.0 e quebrava).
5. Ferramentas: `Edit` exige `Read` prévio do arquivo; `pkill -f` pode matar o próprio shell; `rpmbuild` não está instalado localmente.
6. `gtk-launch`/`dotnet run` abrem a janela e ficam rodando: use `timeout` em smoke tests (código 124 = app ficou vivo = ok).

### 0.3 Decisões já tomadas com o usuário
- Refatorar com SOLID, interfaces e reuso; criar `SLText.Core.Tests` e `SLText.View.Tests`; cobrir todas as funções operacionais (matriz na seção 5).
- Sub-agentes: **Sonnet 5.5** (`model: "sonnet"` no `Agent`), cada um em `isolation: "worktree"`, conforme seção 9.
- Sem features novas; bugs achados vão para `docs/ACHADOS.md`.
- **Pendente de confirmação do usuário** (perguntar ao retomar): (a) fase por fase com revisão a cada merge (recomendado) ou tudo em sequência; (b) trabalhar na branch `refactor` (recomendado); (c) metas de cobertura (Core ≥ 80%, View-lógica ≥ 60%).

### 0.4 Como o orquestrador (Claude principal) deve conduzir
1. `git switch -c refactor` a partir da `main`; commitar este plano.
2. Para cada fase: lançar os agentes (paralelos só onde a seção 6 permite), usando o template da seção 9 **mais** o trecho da fase copiado no prompt (o agente não vê esta conversa).
3. Ao terminar cada agente: ler o relatório, fazer merge do worktree na `refactor`, rodar `dotnet build SLText.slnx && dotnet test SLText.slnx`, conferir o "Aceite" da fase e atualizar o **Quadro de progresso** abaixo.
4. Ao fim das fases F3 (V1–V4): pedir ao usuário um smoke manual (`dotnet run --project SLText.View`).
5. Nunca fazer push nem mergear na `main` sem pedido explícito do usuário.

### 0.5 Quadro de progresso (atualizar a cada fase)
- [x] F0 Fundação de testes
- [x] F1a Buffer/Cursor/Undo · [x] F1b Comandos · [x] F1c Arquivos/Input/Serviços
- [x] R1 Abstrações · [x] R2 Documentos · [x] R3 Input/Registry · [x] R4 Busca/Buffer
- [x] V1 Base de componentes · [x] V2 Layout/Hosting · [x] V3 Roteamento · [x] V4 Controllers/Composição
- [x] T1 Componentes · [x] T2 Editor/Render · [x] T3 Input/Controllers
- [x] F5 Fechamento (README, cobertura, CI)

### 0.6 Mapa rápido do código atual (para os agentes não precisarem redescobrir)
- `SLText.Core/Engine/`: `TextBuffer` (List<List<char>>), `CursorManager`, `UndoManager` (limite 200), `TabManager`+`Model/TabInfo`, `InputHandler` (tabela de atalhos + eventos), `EditorCommand`, `TerminalService`, `BlockAnalyzer`, `Strategies/*` (indentação).
- `SLText.Core/Commands/*`: ~25 comandos `ICommand` (Typing, Backspace, Delete, MoveLine, MoveWord*, MoveFourLines*, Save/Open/New file, Enter, InsertTab, Paste, etc.) + `Helper/SnippetProvider`.
- `SLText.Core/Interfaces/`: `ICommand`, `IDialogService`, `IIndentationStrategy`, `IZoomable`.
- `SLText.View/UI/WindowManager.cs` (1125 linhas; `OnLoad` 256–606 registra teclado/mouse; `ProcessKeyPress` 683–842; `SetCurrentFile`/`SyncActiveTab` ~926–995), `UI/Input/{MouseHandler,KeyboardMapper}`.
- `SLText.View/Components/`: `Canvas/EditorComponent` + renderers, `TabComponent`, `FileExplorerComponent`, `TerminalComponent`, `StatusBarComponent`, `CommandPaletteComponent`, `SearchComponent`, `ModalComponent`, `Abstractions/IComponent`. (Pastas `Components/{Editor,Explorer,StatusBar,TabBar}` existem, mas não têm arquivos versionados.)
- `SLText.View/Services/`: `NativeDialogService`, `RunService` (lê `launchSettings.json`), `Styles/` (`EditorTheme`, `SyntaxProvider`, `Languages/*Definition`).
- `Program.cs` monta tudo com `null!` e lambdas circulares (`input` ↔ `windowManager`).

---

## 1. Diagnóstico (estado atual)

~6.600 linhas de C#, 2 projetos (`SLText.Core`, `SLText.View`), **0 testes**.

### 1.1 Problemas estruturais

| # | Problema | Onde | Impacto |
|---|----------|------|---------|
| P1 | **God class**: `WindowManager` com 1125 linhas mistura janela/GL, render, layout, teclado, mouse, foco, abas, arquivos, tema, terminal, run, P/Invoke do Windows | `View/UI/WindowManager.cs` | Impossível testar ou alterar sem quebrar outra coisa |
| P2 | **God class**: `InputHandler` (375 linhas) mistura tabela de atalhos, undo, clipboard, digitação agrupada, zoom, último diretório, diálogos, 13 eventos `OnXRequested` | `Core/Engine/InputHandler.cs` | Core conhece conceitos de UI (terminal, explorer, tema) |
| P3 | **Fonte dupla de verdade para comandos**: atalhos em `_immediateShortcuts/_undoableShortcuts` e lista da paleta em `GetRegisteredCommands()` (duplicada à mão) | `InputHandler` | Atalho e paleta divergem |
| P4 | **Core com I/O direto e estático**: `File.WriteAllText`, `Directory.Exists` (no construtor de `FileNode`), `ClipboardService`, `Process`, `Environment` | `SaveFileCommand`, `FileNode`, `InputHandler`, `TerminalService` | Não testável sem tocar disco/clipboard; viola DIP |
| P5 | **Estado re-ligado manualmente ao trocar de aba**: `SyncActiveTab` chama 6 `UpdateActive*` em objetos diferentes; `InputHandler`/`MouseHandler`/`StatusBar` guardam referência própria a buffer/cursor | `WindowManager.SyncActiveTab` | Bug-prone; esquecer um quebra a aba |
| P6 | **Undo compartilhado entre abas** (um único `UndoManager` criado em `Program.cs`) — *suspeita, confirmar com teste de caracterização* | `Program.cs`, `InputHandler` | Ctrl+Z pode desfazer ação de outra aba |
| P7 | **Dirty duplicado**: `WindowManager._isDirty` e `TabInfo.IsDirty` | `WindowManager`, `TabInfo` | Estados divergentes |
| P8 | **Dois `EditorComponent` criados** no construtor (linhas 92 e 100) e o primeiro é descartado | `WindowManager` ctor | Código morto / confusão |
| P9 | **Lógica de busca triplicada** (KeyChar, Backspace, Enter com `FindNext` + `SetSelection` quase idênticos) | `WindowManager` | Repetição |
| P10 | **Campo de texto reimplementado** em Search, CommandPalette, Explorer(search), Terminal | `Components/*` | Repetição |
| P11 | **`ApplyTheme` repetido** em 7 componentes sem interface comum | `Components/*` | Repetição, esquecer um tema |
| P12 | **55 alocações `new SKPaint/SKFont`** espalhadas | `Components/*` | Repetição + custo por frame |
| P13 | **Roteamento de input por `if` em cascata** (terminal → paleta → explorer → busca → modal → editor) duplicado entre `KeyDown`, `KeyChar` e `MouseDown` | `WindowManager` | Ordem de prioridade implícita e frágil |
| P14 | **Geometria hardcoded no handler de mouse** (`130 + 2`, `relativeX > 100` para o botão "x" da aba) | `WindowManager.OnLoad` | Deve ser `TabComponent.HitTest` |
| P15 | **Criação repetida** de `TextBuffer + CursorManager` e leitura `File.ReadAllText(...).Replace("\t","    ")` | `SetCurrentFile` | Repetição |
| P16 | **Comandos quase idênticos**: MoveWordLeft/Right, MoveFourLinesUp/Down, Backspace/Delete/DeleteWordLeft | `Core/Commands/*` | Candidatos a base/parametrização |
| P17 | `.csproj` do Core com `Reference` + `HintPath` quebrado **e** `PackageReference` do TextCopy; pasta `IO\` vazia; TextCopy referenciado em Core e View | `*.csproj` | Sujeira de build |
| P18 | `TextBuffer.FindNext`: variável `limit` não usada, segundo laço com lógica confusa; `GetLines()` aloca string por linha a cada chamada (busca percorre `ToList()` inteiro) | `TextBuffer` | Bug potencial + performance |
| P19 | Composição em `Program.cs` com `null!` e ciclos via lambdas (`input` ↔ `windowManager`) | `Program.cs` | Dependência circular escondida |
| P20 | P/Invoke `DwmSetWindowAttribute` dentro de `WindowManager` (Windows-only) | `WindowManager` | Plataforma misturada com UI |

### 1.2 O que já está bom (preservar)
- `ICommand` + `UndoManager` (padrão Command) e `IDialogService`, `IIndentationStrategy`, `IZoomable`.
- Componentes de render separados em `Canvas/` (`GutterRenderer`, `TextRenderer`, `BracketRenderer`…).
- `SyntaxProvider` + `Languages/*Definition`.

---

## 2. Arquitetura alvo

```
SLText.Core            (puro, sem Skia/Silk; só abstrações + domínio)
├─ Abstractions/       IFileSystem, IClipboard, IDialogService, IProcessRunner, IIndentationStrategy…
├─ Documents/          EditorDocument (Buffer + Cursor + Undo + FilePath + IsDirty), DocumentManager (substitui TabManager)
├─ Editing/            TextBuffer, CursorManager, UndoManager, TypingSession, SearchSession
├─ Commands/           ICommand + comandos (com bases/parametrização onde há duplicação)
├─ Input/              KeyChord, ShortcutMap, CommandRegistry (ÚNICA fonte p/ atalhos e paleta), EditorInput (fachada fina)
├─ Workspace/          FileNode/FileTree (usa IFileSystem), RunConfiguration, RunConfigurationScanner
└─ Terminal/           TerminalService (usa IProcessRunner)

SLText.View            (Skia + Silk; "humble objects" na borda)
├─ Hosting/            WindowHost (janela+GL+surface+loop), PlatformWindowService (Dwm no Windows)
├─ Composition/        CompositionRoot (monta o grafo; Program.cs fica com ~10 linhas)
├─ Layout/             LayoutManager (calcula Bounds de cada componente a partir do tamanho da janela)
├─ Input/              InputRouter (cadeia de IInputTarget por prioridade), FocusManager, KeyboardMapper, MouseRouter
├─ Controllers/        DocumentController (abrir/salvar/novo/fechar/abas), WorkspaceController, RunController, ThemeController, SearchController
├─ Components/         IComponent + IThemeable + IInputTarget; TextInputField (reuso); componentes enxutos
├─ Rendering/          PaintCache / ThemePalette (centraliza SKPaint/SKFont)
└─ Services/           NativeDialogService, SystemClipboard, SystemFileSystem, SystemProcessRunner

SLText.Core.Tests      xUnit; sem I/O real (fakes)
SLText.View.Tests      xUnit; sem janela/GL (SKBitmap raster + fakes)
SLText.Testing         (lib compartilhada) FakeFileSystem, FakeClipboard, FakeDialogService, FakeProcessRunner, builders
```

### 2.1 Decisões de design
- **DI manual** (sem container). Um único `CompositionRoot` na View.
- **Eventos `OnXRequested` do `InputHandler` somem**: viram comandos registrados no `CommandRegistry`
  pela View/Controllers (`registry.Register(new EditorCommand(...))`). O Core não conhece "terminal" nem "tema".
- **`EditorDocument` tem seu próprio `UndoManager`**; trocar de aba = trocar `DocumentManager.Active`.
  Componentes leem `DocumentManager.Active` (ou recebem `IActiveDocumentProvider`) em vez de guardar buffer/cursor.
- **Roteamento por prioridade** via `IInputTarget` (`bool HandleKey(...)`, `bool HandleChar(...)`, `bool HandleMouse(...)`):
  Modal → Paleta → Terminal (se focado) → Explorer (se focado) → Busca → Editor. Ordem declarada em um lugar só.
- **`WindowHost` é "humble"**: só Silk/GL/loop e repassa eventos ao `InputRouter`/`LayoutManager`/render. Sem regra de negócio.
- **Testabilidade da View sem GPU**: `SKSurface.Create(SKImageInfo)` / `SKBitmap` (raster) para renderizar componentes em teste.

---

## 3. Regras Gerais (valem para TODOS os sub-agentes)

1. **Comportamento não muda** sem teste dizendo. Antes de refatorar um trecho, escreva/garanta um *teste de caracterização* do comportamento atual. Se descobrir bug, **não corrija escondido**: registre em `docs/ACHADOS.md` (arquivo, linha, comportamento, sugestão) e corrija só se a fase disser.
2. **Build e testes verdes ao final da sua fase**: `dotnet build` (0 erros) e `dotnet test` (tudo passando). Não deixe a árvore quebrada.
3. **Escopo fechado**: mexa só nos arquivos listados em "Possui". Precisa de algo fora? Pare e relate.
4. **Sem duplicação**: antes de criar helper, procure (`grep`) se já existe. Se o mesmo trecho aparece 2+ vezes, extraia.
5. **SOLID prático**: classe com um motivo para mudar; depender de interface onde há I/O ou plataforma; sem interface "por esporte" (uma interface precisa de 2+ implementações **ou** de um fake em teste).
6. **Core não referencia Skia/Silk/TextCopy/`System.Diagnostics.Process`/`File`/`Directory` diretamente** — via abstração.
7. **Nomes e comentários em português ou inglês de forma consistente com o arquivo**; comentários só para o "porquê".
8. **Um commit por fase** (mensagem descritiva, termina com a linha `Co-Authored-By` padrão do projeto). **Não fazer push.**
9. Cada sub-agente trabalha em **git worktree próprio** (`isolation: worktree`) e o merge é feito na ordem das fases.
10. **Relatório final** do agente (curto): o que mudou, testes adicionados (contagem), achados, o que ficou pendente.

### Comandos de verificação
```bash
dotnet build SLText.slnx
dotnet test SLText.slnx
dotnet run --project SLText.View        # smoke manual (abre a janela)
```

---

## 4. Fases e Sub-agentes

Legenda: **Possui** = arquivos que só este agente edita. **Depende** = fases que precisam estar mergeadas.

### Fase 0 — Fundação de testes  *(1 agente, sequencial, antes de tudo)*

**Agente F0 — Scaffolding**
- Criar `SLText.Testing`, `SLText.Core.Tests`, `SLText.View.Tests` (net10.0, xUnit, `Microsoft.NET.Test.Sdk`, `coverlet.collector`) e adicioná-los em `SLText.slnx`.
- `SLText.Testing`: fakes mínimos (por enquanto `FakeDialogService` sobre o `IDialogService` existente) e `TextBufferBuilder` (`Buffer.With("a\nb")`).
- Limpar `SLText.Core.csproj` (P17): remover `Reference/HintPath` e `Folder IO`; manter um único `PackageReference` consciente.
- CI: adicionar job `test` em `.github/workflows/release.yml` (`dotnet test`) e fazer `build-linux`/`build-windows` dependerem dele (`needs: test`).
- **Aceite**: `dotnet test` roda (1 teste de sanidade por projeto) e o workflow é YAML válido.
- **Possui**: `SLText.slnx`, `SLText.Testing/**`, `SLText.*.Tests/*.csproj`, `SLText.Core.csproj`, `.github/workflows/release.yml`.

### Fase 1 — Testes de caracterização do Core  *(3 agentes em paralelo; depende F0)*

Escrevem testes do comportamento **atual** (devem passar sem alterar código de produção; achados vão para `ACHADOS.md`).

| Agente | Cobre | Possui |
|--------|-------|--------|
| **F1a – Buffer/Cursor/Undo** | `TextBuffer` (insert/delete/split/join de linha, `LoadText`, `GetAllText`, `SearchAll`, `FindNext` com wrap, limites/clamp, linha vazia, Unicode/emoji), `CursorManager` (movimento, seleção, `SetSelection`, `ClearSelection`, clamp ao editar), `UndoManager` (execute/undo/redo, limite 200, limpar redo ao executar), `TabManager` (add/close/next/prev/select, índices extremos) | `Core.Tests/Editing/**`, `Core.Tests/Tabs/**` |
| **F1b – Comandos** | Cada comando de `Core/Commands/*`: Typing, Backspace, Delete, DeleteWordLeft, DeleteSelection, DeleteLine, DuplicateLine, MoveLine (±1), MoveWordLeft/Right, MoveFourLines, SelectLine, InsertTab, Enter (indentação, expansão de `{}`), Paste, ResetZoom — **Execute e Undo** com e sem seleção, início/fim de arquivo, buffer vazio | `Core.Tests/Commands/**` |
| **F1c – Arquivos/Input/Serviços** | `SaveFileCommand`/`OpenFileCommand`/`NewFileCommand` (com `FakeDialogService`; fluxo "sujo → perguntar → salvar/não/cancelar"), `InputHandler` (cada atalho da tabela, auto-pairing `() [] {} "" ''`, digitação agrupada no undo, copy/cut/paste, zoom por scroll, `GetRegisteredCommands`), `IndentationProvider`/Strategies, `BlockAnalyzer`, `SnippetProvider` (`cw`, `html5`, `|` do cursor), `FileNode`, `RunConfiguration`, `TerminalService` (com processo trivial `echo`) | `Core.Tests/Files/**`, `Core.Tests/Input/**`, `Core.Tests/Services/**` |

- **Aceite**: ≥ 1 teste por comando e por atalho do README; todos verdes; cobertura de linhas do Core ≥ 70% (`dotnet test --collect:"XPlat Code Coverage"`).

### Fase 2 — Refatoração do Core  *(sequencial por dependência; depende F1)*

**Agente R1 — Abstrações de plataforma (P4, P17-resto)**
- Criar `IFileSystem` (`ReadAllText`, `WriteAllText`, `Exists`, `DirectoryExists`, `EnumerateEntries`…), `IClipboard`, `IProcessRunner`.
- Implementações reais na **View** (`Services/SystemFileSystem` etc.) e fakes em `SLText.Testing`.
- Injetar em `SaveFileCommand`, `OpenFileCommand`, `FileNode`/`FileTree`, `InputHandler` (clipboard), `TerminalService`. Remover `TextCopy` do Core.
- **Aceite**: `grep -rE "File\.|Directory\.|ClipboardService|new Process" SLText.Core` sem resultados; testes da F1 adaptados e verdes.
- **Possui**: `Core/Abstractions/**`, `Core/Commands/{Save,Open,New}FileCommand.cs`, `Core/Engine/Model/FileNode.cs`, `Core/Engine/TerminalService.cs`, `View/Services/System*.cs`, `SLText.Testing/Fakes/**`.

**Agente R2 — Documentos e Undo por aba (P5, P6, P7, P8, P15)** *(depende R1)*
- Criar `EditorDocument` (Buffer, Cursor, `UndoManager` próprio, FilePath, IsDirty, scroll salvo) e `DocumentManager` (substitui `TabManager`/`TabInfo`, com eventos `ActiveChanged`, `DocumentDirtyChanged`).
- Fábrica única `DocumentFactory.Create(path?)` (lê arquivo via `IFileSystem`, normaliza tab → 4 espaços **num lugar só**).
- Comandos e `InputHandler` passam a operar sobre `IActiveDocumentProvider` em vez de guardar buffer/cursor (`UpdateActiveData` deixa de existir).
- Teste novo que prova: **Ctrl+Z numa aba não desfaz a outra** (se P6 for real, corrigir aqui).
- **Aceite**: nenhuma classe do Core guarda `TextBuffer`/`CursorManager` "trocável"; testes de abas/undo verdes.
- **Possui**: `Core/Documents/**`, `Core/Engine/{TabManager,UndoManager}.cs`, `Core/Engine/Model/TabInfo.cs`, `Core/Commands/**` (assinaturas).

**Agente R3 — Input, atalhos e paleta (P2, P3, P16)** *(depende R2)*
- `KeyChord` (ctrl, shift, alt, key) no lugar da tupla `(bool,bool,string)`.
- `CommandRegistry`: registra `EditorCommand` (nome, categoria, `KeyChord?`, ação, `bool Undoable`). **Atalhos e paleta leem do mesmo registro** (some `GetRegisteredCommands` manual).
- Quebrar `InputHandler`: `ShortcutMap` (resolução de chord), `TypingSession` (agrupamento undo + auto-pairing), `ClipboardOperations` (copy/cut/paste), `ZoomController`/scroll. `InputHandler` vira fachada ≤ 100 linhas.
- Remover os 13 eventos `OnXRequested`: viram `registry.Register(...)` feitos pela View (comandos "Toggle Explorer", "New Terminal", "Toggle Theme", "Run", etc.).
- Consolidar duplicações de comandos (P16): `MoveWordCommand(direction)`, `MoveLinesCommand(count)`, base para delete (`DeleteRangeCommand`) mantendo os nomes públicos/atalhos.
- **Aceite**: um atalho novo se adiciona em 1 linha e aparece na paleta; testes F1b/F1c verdes (adaptados); `InputHandler` sem referência a terminal/explorer/tema.
- **Possui**: `Core/Input/**`, `Core/Engine/InputHandler.cs`, `Core/Commands/Move*`, `Core/Commands/Delete*`, `Core/Commands/Backspace*`.

**Agente R4 — Busca e performance do buffer (P9 parcial, P18)** *(depende R2; paralelo a R3)*
- `SearchSession` no Core (termo, resultados, índice atual, `Next/Previous`, wrap-around) usado por `FindNext`/`SearchAll`; remover lógica duplicada. Corrigir `FindNext` (variável `limit`, laço de wrap) **com teste antes**.
- Evitar `GetLines().ToList()` por busca (iterar sem alocar).
- **Aceite**: testes de busca (incluindo wrap, termo no fim da linha, multi-linha, case-insensitive) verdes; benchmark simples opcional.
- **Possui**: `Core/Editing/{TextBuffer,SearchSession}.cs`, `Core.Tests/Editing/Search*`.

### Fase 3 — Refatoração da View  *(sequencial: todos tocam `WindowManager`; depende F2)*

Ordem obrigatória (cada passo deixa o app **funcionando**; fazer smoke manual `dotnet run` ao fim de cada um).

**Agente V1 — Base de componentes (P10, P11, P12)**
- `IThemeable` (`ApplyTheme`), `IInputTarget`, `TextInputField` (estado do texto, cursor, backspace, colar) reutilizado por Search/CommandPalette/Explorer/Terminal-input.
- `Rendering/PaintCache` (ou `ThemePalette`) criando `SKPaint/SKFont` uma vez por tema/fonte; remover os 55 `new` por frame.
- `ThemeController` aplica tema a todos os `IThemeable` registrados (some a lista manual do `ApplyTheme`).
- **Possui**: `View/Components/**`, `View/Rendering/**`, `View/Abstractions/**`, `View/Styles/**`.

**Agente V2 — Layout e Hosting (P1 parcial, P20)** *(depende V1)*
- `LayoutManager`: recebe tamanho da janela + visibilidade (explorer, terminal, busca) e define `Bounds` de todos os componentes (tirar essa conta de `OnRender/OnUpdate`).
- `WindowHost`: janela Silk, contexto GL/Skia, `OnLoad/OnRender/OnResize`, ícone; `PlatformWindowService` isola `DwmSetWindowAttribute` (Windows) e é no-op em Linux.
- `WindowManager` passa a delegar; ainda existe, mas menor.
- **Possui**: `View/Hosting/**`, `View/Layout/**`, `View/UI/WindowManager.cs` (trechos de render/layout).

**Agente V3 — Roteamento de input (P13, P14)** *(depende V2)*
- `InputRouter` com cadeia de `IInputTarget` e prioridade declarada; `FocusManager` (foco único: Editor | Explorer | Terminal | Paleta | Busca | Modal) substitui `_isTerminalFocused`, `IsFocused` espalhados.
- `MouseRouter`: `HitTest` por componente (`TabComponent.HitTest` devolve `{Index, IsCloseButton}` — acaba com `130 + 2`).
- Repetição de teclas (`_repeatTimer`, `_lastPressedKey`) extraída para `KeyRepeatController` testável (recebe `dt`).
- **Possui**: `View/Input/**`, `View/UI/Input/**`, `View/UI/WindowManager.cs` (trechos de teclado/mouse).

**Agente V4 — Controllers e composição (P1 resto, P7, P8, P9, P19)** *(depende V3)*
- `DocumentController` (novo/abrir/salvar/fechar com confirmação, sincronização com UI via eventos de `DocumentManager` — **fim do `SyncActiveTab` manual**), `WorkspaceController` (abrir pasta → explorer + terminal + scan de run), `RunController` (+ `RunConfigurationScanner` no Core), `SearchController` (usa `SearchSession`; **uma** implementação da lógica de busca), `ThemeController`.
- `CompositionRoot` monta tudo; `Program.cs` ≤ 15 linhas, sem `null!` nem lambdas circulares.
- Apagar `WindowManager` (ou reduzir a casca ≤ 150 linhas).
- **Aceite**: nenhum arquivo da View > 400 linhas; `WindowManager` removido/mínimo; app idêntico no smoke manual.
- **Possui**: `View/Controllers/**`, `View/Composition/**`, `View/Program.cs`, `View/UI/WindowManager.cs`.

### Fase 4 — Testes da View  *(3 agentes em paralelo; depende V4, mas F4 pode começar após V1 para componentes)*

Sem janela/GL. Render em `SKBitmap`; teclado/mouse por fakes.

| Agente | Cobre | Possui |
|--------|-------|--------|
| **T1 – Componentes** | `TabComponent` (render, `HitTest`, `EnsureActiveTabVisible`), `StatusBarComponent` (posição, linguagem, zoom, `SelectorBounds/PlayButtonBounds`), `CommandPaletteComponent` (filtro, seleção, executar), `SearchComponent`, `ModalComponent`, `FileExplorerComponent` (árvore em `FakeFileSystem`, expandir, selecionar, busca, resize), `TerminalComponent`/`TerminalService` (abas, interrupt), `TextInputField`; **render smoke**: desenhar em `SKBitmap` e verificar que não lança e que pixels mudam com tema Light/Dark | `View.Tests/Components/**` |
| **T2 – Editor/Render** | `EditorComponent` + `Canvas/*` (`ViewportManager` scroll/clamp, `GutterRenderer` largura por nº de linhas, `BracketRenderer`, `IndentGuideRenderer`, `TextRenderer`), `SyntaxProvider` + todas as `*Definition` (tokens corretos por linguagem: C#, HTML, Razor, CSS, JS, JSON, XML, G-Code), `EditorTheme` | `View.Tests/Editor/**`, `View.Tests/Styles/**` |
| **T3 – Input/Controllers** | `InputRouter` (prioridade correta entre alvos), `FocusManager`, `KeyboardMapper`, `KeyRepeatController`, `MouseRouter`, `LayoutManager` (tamanhos com explorer/terminal visíveis/ocultos), `DocumentController` (abrir/salvar/fechar sujo), `WorkspaceController`, `RunController`/`RunService` (`launchSettings.json` → configurações), `ThemeController`, `CompositionRoot` (o grafo resolve sem `null`) | `View.Tests/Input/**`, `View.Tests/Controllers/**`, `View.Tests/Composition/**` |

### Fase 5 — Fechamento  *(1 agente; depende de tudo)*
- Rodar cobertura; preencher lacunas da matriz da seção 5.
- Atualizar `README.md` (seção "Arquitetura" e "Como rodar testes") e `docs/ACHADOS.md` (resolvidos vs pendentes).
- CI roda `dotnet test` com cobertura e publica o relatório como artefato.
- Remover código morto restante (`grep` por membros não usados).
- **Possui**: `README.md`, `docs/**`, `.github/workflows/release.yml`.

---

## 5. Matriz de cobertura (funções operacionais)

Cada linha precisa de ≥ 1 teste automatizado ao final (✓ = onde fica).

| Função | Core | View |
|--------|:----:|:----:|
| Inserir/apagar texto, Enter, Tab (4 espaços), Backspace/Delete | ✓ | |
| Auto-pairing `() [] {} "" ''` | ✓ | |
| Undo/Redo (limite 200, agrupamento de digitação, **por aba**) | ✓ | |
| Selecionar tudo/linha, Shift+setas, duplicar/mover/apagar linha, pular palavra, bloco de 4 linhas | ✓ | |
| Copiar/Colar/Recortar (via `IClipboard`) | ✓ | |
| Novo / Abrir / Salvar / fluxo "arquivo sujo" | ✓ | ✓ |
| Abas (abrir, fechar, próxima/anterior, selecionar, rolagem salva, fechar com "x") | ✓ | ✓ |
| Explorer (abrir pasta, expandir, selecionar, filtrar, redimensionar) | ✓ | ✓ |
| Busca (Ctrl+F, próxima, wrap, limpar, destaque) | ✓ | ✓ |
| Paleta de comandos (Ctrl+Shift+P: listar, filtrar, executar; mesmos atalhos) | ✓ | ✓ |
| Terminal integrado (abrir aba, entrada, histórico ↑/↓, Ctrl+Shift+C, encerrar) | ✓ | ✓ |
| Run/Stop/Seletor (F5, Ctrl+F5, `launchSettings.json`, config padrão) | ✓ | ✓ |
| Zoom (Ctrl+scroll, Ctrl+0) | ✓ | ✓ |
| Tema Dark/Light (Ctrl+T) aplicado a todos os componentes | | ✓ |
| Syntax highlight por linguagem + snippets (`cw`, `html5`, `|`) | ✓ | ✓ |
| Gutter, guias de indentação, destaque de colchetes, status bar | | ✓ |
| Roteamento de foco (modal > paleta > terminal > explorer > busca > editor) | | ✓ |
| Layout com explorer/terminal visíveis/ocultos e resize | | ✓ |

---

## 6. Grafo de dependências e paralelismo

```
F0 ─► F1a ┐
      F1b ├─► R1 ─► R2 ─► R3 ┐
      F1c ┘            └► R4 ┤
                              ▼
                  V1 ─► V2 ─► V3 ─► V4 ─► T1 ┐
                   │                         ├─► F5
                   └──────────(T1 após V1)   │
                                  T2, T3 ────┘
```
- **Paralelo seguro**: F1a/F1b/F1c; R3 ∥ R4; T1/T2/T3.
- **Estritamente sequencial**: R1→R2→R3, V1→V2→V3→V4 (mesmos arquivos).
- Merge sempre na ordem acima; após cada merge: `dotnet build && dotnet test`.

## 7. Riscos e mitigação

| Risco | Mitigação |
|-------|-----------|
| Regressão visual/de input que testes não pegam | Smoke manual `dotnet run` ao fim de V1–V4; testes de render com `SKBitmap` |
| Refatorar `WindowManager` quebrar Wayland/GL | `WindowHost` mantém exatamente o `OnLoad` atual (resolver GLFW); não mexer nessa lógica |
| Skia nativo ausente no runner de CI | Pacote `SkiaSharp.NativeAssets.Linux.NoDependencies` já presente; Windows runner usa assets padrão |
| Sub-agentes conflitando nos mesmos arquivos | Worktrees + "Possui" + ordem sequencial das fases |
| Escopo crescer | Nada de features novas; achados vão para `docs/ACHADOS.md` |
| Core `net10.0` + testes | Mesmo TFM nos projetos de teste |

## 8. Definição de pronto
- [x] `dotnet build SLText.slnx` 0 erros / 0 warnings novos
- [x] `dotnet test SLText.slnx` verde; cobertura Core ≥ 80%, View (lógica) ≥ 60%
- [x] Matriz da seção 5 completa
- [x] Nenhum arquivo da View > 400 linhas; `InputHandler` ≤ 100 linhas; `Program.cs` ≤ 15 linhas
- [x] Core sem referência a Skia/Silk/TextCopy/`File`/`Directory`/`Process`
- [x] CI roda testes antes de gerar `.deb`/`.rpm`/`.exe`
- [x] README atualizado; `docs/ACHADOS.md` triado
- [ ] App abre e funciona (smoke manual) em Wayland — pendente: usuário

---

## 9. Template de prompt para cada sub-agente

```
Você é o agente <ID> do plano docs/PLANO_REFATORACAO.md. Leia o documento inteiro (principalmente
"Regras Gerais" e a sua fase). Seu escopo e arquivos "Possui" estão na seção da sua fase.
Trabalhe no seu worktree. Não altere arquivos fora de "Possui". Siga o "Aceite" da fase.
Antes de refatorar, escreva/garanta testes de caracterização. Termine com build e test verdes,
um commit (sem push) e um relatório curto: o que mudou, nº de testes, achados, pendências.
```
