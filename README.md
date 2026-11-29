SLText

SLText é um editor de texto moderno e de alto desempenho desenvolvido em C# 
utilizando a biblioteca SkiaSharp para renderização acelerada por GPU. 
O projeto foca em oferecer uma experiência de digitação fluida e 
uma interface minimalista para desenvolvedores.

> **Leve por design:** o SLText não embute compilador nem language server (Roslyn/LSP).
> Isso mantém o consumo de memória baixo, sem crescimento a cada compilação. Para compilar,
> use o terminal integrado (`dotnet build`). A versão antiga com IntelliSense/Roslyn continua
> disponível no histórico do Git pela tag `com-compilador`.

🛠️ Instalação
Linux (Debian/Ubuntu)

O pacote .deb agora gerencia todas as dependências automaticamente.

    Baixe a versão mais recente em Releases.

    Instale usando o comando:
    Bash

    sudo apt install ./SLText_0.x_Linux_x64.deb

Linux (Fedora)

    Baixe o pacote .rpm mais recente em Releases.

    Instale usando o comando:
    Bash

    sudo dnf install ./SLText_0.x_Fedora_x64.rpm

Os pacotes .deb e .rpm são gerados automaticamente pelo GitHub Actions a cada push na main.
Testado em Fedora com sessão Wayland.

Windows

    Baixe o instalador .exe em Releases.

    Execute o assistente de instalação (Inno Setup).

    O editor será adicionado ao seu Menu Iniciar e ao Menu de Contexto (Botão direito: "Open with SLText").

🛠️ Tecnologias Utilizadas

    C# / .NET 10

    SkiaSharp: Para renderização gráfica de alta performance.

    Silk.NET: Para gerenciamento de janelas e entrada via GLFW.

    TextCopy: Para integração com a área de transferência do sistema.

💻 Funcionalidades de Edição

O SLText não é apenas um visualizador de texto; ele inclui inteligência para auxiliar na escrita de código:

    Syntax Highlighting: Realce de sintaxe baseado em definições de linguagem integradas para melhor legibilidade.

    Auto-Pairing (Auto-Fechamento): Inserção automática de caracteres de fechamento para manter a integridade do código. Os pares suportados incluem:

        Parênteses () e Colchetes [].

        Chaves {}.

        Aspas simples '' e duplas "".

    Gutter de Linhas: Barra lateral com numeração de linhas para fácil navegação pelo arquivo.

    Abas, Explorador de Arquivos e Terminal Integrado: múltiplas abas, barra lateral de arquivos
    e terminal embutido para rodar comandos como `dotnet build` sem sair do editor.


📚 Linguagens Suportadas

Graças ao provedor de sintaxe (SyntaxProvider), o editor reconhece e processa as seguintes linguagens nativamente:
Linguagem	Descrição
C#	Suporte completo para desenvolvimento .NET.
HTML / Razor	Estruturação web e componentes Blazor/ASP.NET.
CSS	Estilização de interfaces.
JavaScript	Lógica de programação para web.
XML	Arquivos de configuração e metadados.
G-Code	Instruções para máquinas CNC e impressão 3D.

⚡ Produtividade com Snippets

O SLText conta com um sistema de Snippets inteligentes que permitem expandir abreviações em blocos de código complexos, economizando tempo de digitação:

    C#: Atalhos rápidos como cw para expandir Console.WriteLine().

    HTML5: Estruturação completa com um clique, incluindo html5 para o boilerplate inicial, 
    
    além de div, ul, img, e links de scripts/estilos.

    CSS Moderno: Snippets para flexbox e media queries, facilitando o design responsivo.

    Cursor Inteligente: O caractere | nos snippets define a posição automática onde o cursor será posicionado 
    
    após a expansão, permitindo continuar a escrita sem interrupções.

⌨️ Atalhos de Teclado - SLText

📄 Gestão de Arquivos

Atalho	Ação

Ctrl + N	Criar um Novo Arquivo (limpa o buffer e reseta o desfazer).

Ctrl + O	Abrir um arquivo existente do disco.

Ctrl + S	Salvar as alterações no arquivo atual.
Ctrl + Shift + S	Salvar como (escolher um novo arquivo/local).

✏️ Edição e Seleção

Atalho	Ação

Ctrl + C	Copiar o texto selecionado para a área de transferência.

Ctrl + V	Colar o texto da área de transferência na posição do cursor.

Ctrl + X	Recortar o texto selecionado.

Ctrl + A	Selecionar Tudo o que há no documento.

Ctrl + D	Duplicar a linha atual (ou a seleção).

Ctrl + Z	Desfazer a última ação.

Ctrl + Y	Refazer a última ação desfeita.

Shift + Setas	Selecionar texto caractere por caractere ou linha por linha.

Ctrl + L	Selecionar Linha atual por completo.

Ctrl + Shift + K	Deletar Linha atual completamente.

🚀 Movimentação e Navegação

Atalho	Ação

Ctrl + ← / →	Pular uma palavra inteira para a esquerda ou direita.

Ctrl + ↑ / ↓	Mover a visualização em bloco (4 linhas por vez).

Ctrl + Shift + ↑ / ↓	Mover a Linha atual para cima ou para baixo (troca de posição).

🔍 Visualização (Zoom)

Atalho	Ação

Ctrl + Mouse Scroll	Aumentar ou diminuir o Zoom (tamanho da fonte).

Ctrl + 0 (Zero)	Resetar Zoom para o padrão (16pt).

💡 Dicas de Uso

    Seleção de Bloco: Você pode combinar Ctrl + Shift + Setas Laterais para selecionar palavras inteiras rapidamente.

    Auto-Parênteses: Ao digitar (, [, {, " ou ', o editor insere automaticamente o par de fechamento para você.

    Barra de Status: Acompanhe o tamanho atual da fonte (zoom) e a posição exata do cursor no canto inferior direito.



🏗️ Arquitetura

A solução (`SLText.slnx`) tem quatro projetos de código e dois de teste:

    SLText.Core   (domínio puro; sem Skia/Silk/TextCopy, sem File/Directory/Process diretos)
    ├─ Abstractions/  IFileSystem, IClipboard, IDialogService, IProcessRunner, IIndentationStrategy…
    ├─ Documents/     EditorDocument (buffer + cursor + undo por aba), DocumentManager, DocumentFactory
    ├─ Editing/       TextBuffer, CursorManager, UndoManager, TypingSession, SearchSession
    ├─ Commands/      ICommand e os comandos de edição/arquivo
    ├─ Input/         KeyChord, ShortcutMap, CommandRegistry (fonte única de atalhos e paleta)
    ├─ Workspace/     FileNode, RunConfiguration, RunConfigurationScanner
    └─ Engine/        InputHandler (fachada fina), TerminalService, BlockAnalyzer, estratégias de indentação

    SLText.View   (Skia + Silk.NET; objetos "humildes" na borda)
    ├─ Hosting/       WindowHost (janela, GL, loop), PlatformWindowService
    ├─ Composition/   CompositionRoot (monta o grafo; Program.cs tem 3 linhas)
    ├─ Layout/        LayoutManager (calcula os limites de cada componente)
    ├─ Input/         InputRouter (cadeia de alvos por prioridade: modal > paleta > terminal > explorer > busca > editor)
    ├─ Controllers/   Document, Workspace, Run, Search…
    ├─ Components/    Editor (Canvas/*), abas, explorer, terminal, barra de status, paleta, busca, modal
    ├─ Rendering/     PaintCache (SKPaint/SKFont centralizados)
    └─ Services/      Implementações reais: arquivos, clipboard, processos, diálogos nativos

    SLText.Testing       fakes compartilhados (FakeFileSystem, FakeClipboard, FakeDialogService, FakeProcessRunner…)
    SLText.Core.Tests    xUnit, sem I/O real
    SLText.View.Tests    xUnit, sem janela/GL (render em SKBitmap raster)

O Core só enxerga interfaces; a View injeta as implementações reais em `CompositionRoot`
e os testes injetam os fakes de `SLText.Testing`. O histórico de desfazer é por aba.
Achados e bugs conhecidos estão em `docs/ACHADOS.md`.

🧪 Como rodar testes

Bash

dotnet build SLText.slnx
dotnet test SLText.slnx
dotnet test SLText.slnx --collect:"XPlat Code Coverage" --results-directory ./coverage

Os relatórios de cobertura (`coverage.cobertura.xml`) ficam em `./coverage`.

O CI de release roda só `SLText.Core.Tests` (rápido, sem janela) antes de gerar os pacotes. Os testes da
View ficam para rodar localmente: parte deles monta o `CompositionRoot` e precisa de ambiente gráfico
(display), então não rodam num runner sem tela. Rode `dotnet test SLText.slnx` antes de subir na `main`.
A paralelização do assembly de testes da View está desligada (o `PaintCache.Shared` é estático e não é
thread-safe).

🤝 Como Contribuir

Contribuições são muito bem-vindas! Se queres ajudar a melhorar o SLText:

    Faz um Fork do projeto.

    Cria uma Branch para a tua funcionalidade (git checkout -b feature/NovaFuncionalidade).

    Faz Commit das tuas alterações (git commit -m 'Adiciona nova funcionalidade').

    Faz Push para a Branch (git push origin feature/NovaFuncionalidade).

    Abre um Pull Request.

⚖️ Licença

Este projeto está licenciado sob a GNU General Public License v3.0 (GPL-3.0).
Notas Adicionais para o Linux

Embora o pacote .deb já inclua as dependências necessárias, caso você esteja compilando o código-fonte 
manualmente, ainda poderá precisar das bibliotecas de desenvolvimento do sistema:

Bash

sudo apt update
sudo apt install libglfw3-dev libgles2 libx11-dev libxcursor-dev libxi-dev libxinerama-dev libxrandr-dev xclip xsel

No Fedora:

Bash

sudo dnf install glfw mesa-libGL mesa-libGLES libX11 libXcursor libXi libXinerama libXrandr fontconfig xclip xsel

Para compilar o projeto é necessário o .NET 10 SDK:

Bash

dotnet run --project SLText.View

Em Wayland o contexto OpenGL é criado via EGL; o SLText já resolve as funções GL pelo GLFW,
então não é necessário forçar uma sessão X11.
