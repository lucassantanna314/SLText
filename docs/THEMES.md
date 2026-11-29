# Temas

Os temas são arquivos JSON. Oito vêm embutidos em `SLText.View/Assets/Themes/` (`Dark`, `Light`, `Graphite`, `Paper`, `Midnight`, `Nordic`, `Sepia`, `Rose`) e você pode adicionar os seus.

## Onde colocar temas do usuário

`~/.config/SLText/themes/*.json` (Linux/macOS; no Windows, `%APPDATA%\SLText\themes`). Cada arquivo define um tema. Se o diretório não existir, só os embutidos são usados.

## Formato

- `name` (obrigatório): nome do tema, sem diferenciar maiúsculas/minúsculas. Um tema do usuário com o nome de um existente o substitui.
- `base` (opcional): nome de um tema já existente (`Dark`, `Light` ou outro tema carregado antes). Só as cores presentes no arquivo são sobrescritas; as demais vêm da base. Sem `base`, as cores ausentes usam as do `Dark`.
- Cores: `"#RRGGBB"` ou `"#AARRGGBB"` (alfa primeiro).

Cor inválida, arquivo corrompido ou base inexistente nunca derrubam o editor: a entrada é ignorada e um aviso é registrado (`ThemeLoadResult.Warnings`).

## Chaves de cor

- Editor: `Background`, `Foreground`, `GutterBackground`, `GutterForeground`, `Cursor`, `SelectionBackground`, `StatusBarBackground`, `LineHighlight`
- Explorer: `ExplorerBackground`, `ExplorerItemActive`, `ExplorerSelection`, `FolderIcon`, `FileIconDefault`, `FileIconCSharp`
- Abas: `TabActiveAccent`, `TabDirtyBackground`, `TabDirtyForeground`
- Sintaxe: `Keyword`, `Type`, `Method`, `String`, `Comment`, `Number`, `Operator`, `Attribute`

## Exemplo

`~/.config/SLText/themes/solar.json`:

```json
{
  "name": "Solar",
  "base": "Dark",
  "Background": "#002B36",
  "Foreground": "#93A1A1",
  "Keyword": "#859900",
  "String": "#2AA198",
  "SelectionBackground": "#80073642"
}
```

## Uso

`Ctrl+T` passa para o próximo tema da lista, em sequência. A paleta de comandos lista `View: Theme: <nome>` para cada tema disponível.
