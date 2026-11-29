# Configurações

Os padrões ficam embutidos no executável (`SLText.View/Assets/defaults.json`). O usuário sobrescreve
apenas o que quiser em `settings.json`; chaves ausentes mantêm o padrão.

## Localização

- Linux: `~/.config/SLText/settings.json` (configurações) e `~/.config/SLText/session.json` (sessão)
- Windows: `%APPDATA%\SLText\`

## Chaves de `settings.json`

| Chave      | Tipo    | Padrão   | Valores válidos                |
|------------|---------|----------|--------------------------------|
| `fontSize` | número  | `16`     | 8 a 72                         |
| `theme`    | texto   | `"Dark"` | nome de um tema existente      |
| `tabSize`  | inteiro | `4`      | 1 a 16                         |

JSON corrompido ou valor inválido (tipo errado, fora da faixa) é ignorado, sem erro: vale o padrão
daquela chave. Comentários e vírgula final são aceitos.

```json
{
  "fontSize": 18,
  "theme": "Midnight"
}
```

## Sessão (`session.json`)

Guarda `lastRootDirectory` e `openTabs`; é gravado automaticamente (com atraso de 1 s após a última
mudança) e não deve ser editado à mão.

## Migração

Se `session.json` ainda não existir e o `settings.json` antigo tiver `LastRootDirectory`/`OpenTabs`,
esses campos são copiados para a sessão uma única vez. O `settings.json` não é alterado nem apagado.
