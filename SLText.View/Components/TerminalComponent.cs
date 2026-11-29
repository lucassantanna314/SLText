using Silk.NET.Input;
using SLText.View.Rendering;
using SkiaSharp;
using SLText.Core.Abstractions;
using SLText.Core.Engine;
using SLText.View.Abstractions;
using SLText.View.Styles;

namespace SLText.View.Components;

public class TerminalComponent : IComponent, IThemeable
{
    public SKRect Bounds { get; set; }
    public bool IsVisible { get; set; } = false;
    public float Height { get; set; } = 200;
    
    private readonly SKFont _font = PaintCache.Shared.Font(13);
    private EditorTheme _theme = EditorTheme.Dark;
    private const float LineSpacing = 5;
    private const float TabHeight = 35; 
    private const float TabWidth = 140;
    
    private readonly List<TerminalInstance> _terminals = new();
    private int _activeTabIndex = 0;
    private TerminalInstance ActiveTerminal => _terminals[_activeTabIndex];
    private TerminalInstance? ActiveOrNull => _activeTabIndex >= 0 && _activeTabIndex < _terminals.Count ? _terminals[_activeTabIndex] : null;
    private const float ResizeZone = 4;
    public const float ResizeZoneHeight = ResizeZone;
    
    private bool _cursorVisible = true;
    private double _cursorTimer = 0;
    private bool _isResizing = false;
    public bool IsResizing => _isResizing;
    private float _lastMouseY;
    private bool _isDraggingVertical = false;
    
    private string? _currentWorkingDirectory;
    public void SetWorkingDirectory(string? path) => _currentWorkingDirectory = path;
    
    private readonly IProcessRunner _runner;
    private readonly IFileSystem? _fileSystem;

    public TerminalComponent(IProcessRunner runner, IFileSystem? fileSystem = null)
    {
        _runner = runner;
        _fileSystem = fileSystem;
        CreateNewTab("bash", forceNew: true);
    }
    
    public TerminalInstance CreateNewTab(string title, string? workingDirectory = null, bool forceNew = false)
    {
        lock(_terminals)
        {
            if (!forceNew)
            {
                var existing = _terminals.FirstOrDefault(t => t.Title == title);
            
                if (existing != null)
                {
                    _activeTabIndex = _terminals.IndexOf(existing);
                    lock(existing.OutputLines)
                    {
                        existing.OutputLines.Clear();
                        existing.OutputLines.Add("");
                    }
                    existing.Service.Restart(workingDirectory ?? _currentWorkingDirectory);
                    existing.InitialCleanupDone = false;
                    existing.PendingPromptLine = "";
                    existing.CursorColumn = -1;
                    existing.IsInEscape = false;
                    existing.IsInOsc = false;
                    existing.EscapeBuffer = "";
                    existing.LastDataReceived = DateTime.MinValue; 
                    return existing;
                }
            }
        }

        string finalTitle = title;
    
        if (title == "bash")
        {
            string folderName = !string.IsNullOrEmpty(_currentWorkingDirectory) 
                ? Path.GetFileName(_currentWorkingDirectory.TrimEnd(Path.DirectorySeparatorChar)) 
                : "bash";
        
            int count = _terminals.Count(t => t.Title.Contains(folderName)) + 1;
            finalTitle = $"{folderName} ({count})";
        }
    
        var terminal = new TerminalInstance(finalTitle, _runner, fileSystem: _fileSystem);
        terminal.Service.OnDataReceived += (data) => ProcessTerminalData(terminal, data);
        terminal.Service.Start(workingDirectory ?? _currentWorkingDirectory);
    
        lock(_terminals)
        {
            _terminals.Add(terminal);
            _activeTabIndex = _terminals.Count - 1;
        }
        return terminal;
    }

    private void ProcessTerminalData(TerminalInstance term, string data)
    {
        TerminalOutputParser.Append(term, data, () =>
        {
            if (term == ActiveOrNull) AutoScrollToBottom();
        });
    }

    public void HandleKeyDown(string text)
    {
        if (ActiveOrNull is not { } term) return;
        if (text == "\n" || text == "\r")
        {
            string cmd = term.CurrentInput.Trim().ToLower();
            if (cmd == "clear") {
                lock (term.OutputLines) { term.OutputLines.Clear(); term.OutputLines.Add(""); }
                term.Service.SendCommand("\n");
                term.CurrentInput = "";
                return;
            }
            if (!string.IsNullOrWhiteSpace(term.CurrentInput)) term.CommandHistory.Add(term.CurrentInput);
            term.HistoryIndex = -1;
            term.Service.SendCommand("\n"); 
            term.CurrentInput = "";
        }
        else if (text == "Backspace")
        {
            if (term.Input.Backspace())
                term.Service.SendCommand("\x7f");
        }
        else if (text.Length == 1) 
        {
            term.Input.Insert(text);
            term.Service.SendCommand(text);
        }
    }

    public void Render(SKCanvas canvas)
    {
        if (!IsVisible || _terminals.Count == 0) return;

        // Fundo
        var cache = PaintCache.Shared;
        canvas.DrawRect(Bounds, cache.Fill(_theme.Background.WithAlpha(235), antiAlias: false));

        // Borda superior (Splitter)
        canvas.DrawLine(Bounds.Left, Bounds.Top, Bounds.Right, Bounds.Top, cache.Fill(_theme.LineHighlight, antiAlias: false));
        
        TerminalTabBar.Render(canvas, Bounds, _terminals, _activeTabIndex, _cursorVisible, _font, _theme, TabHeight, TabWidth);
        
        var contentBounds = new SKRect(Bounds.Left, Bounds.Top + TabHeight, Bounds.Right, Bounds.Bottom);
        canvas.Save();
        canvas.ClipRect(contentBounds);
        
        float x = Bounds.Left + 10;
        float lineHeight = _font.Size + LineSpacing;
        float startY = contentBounds.Top + 20 - ActiveTerminal.ScrollY;

        lock (ActiveTerminal.OutputLines)
        {
            for (int i = 0; i < ActiveTerminal.OutputLines.Count; i++)
            {
                float lineY = startY + (i * lineHeight);
                if (lineY < contentBounds.Top - lineHeight || lineY > contentBounds.Bottom + lineHeight) continue;

                string line = ActiveTerminal.OutputLines[i];
                float currentX = x;

                if (line.Contains("@") && line.Contains(":"))
                {
                    canvas.DrawText(line, currentX, lineY, _font, cache.Fill(_theme.Keyword));
                    continue;
                }

                string[] words = line.Split(' ');
                foreach (var word in words)
                {
                    string upperWord = word.ToUpper();
        
                    SKColor wordColor;
                    if (upperWord.Contains("ERROR") || upperWord.Contains("FAIL") || upperWord.Contains("FATAL"))
                        wordColor = SKColors.Salmon; 
                    else if (upperWord.Contains("WARN") || upperWord.Contains("WARNING"))
                        wordColor = SKColors.Khaki; 
                    else if (upperWord.Contains("INFO") || upperWord.Contains("SUCCESS"))
                        wordColor = SKColors.LightGreen; 
                    else if (word.StartsWith("http://") || word.StartsWith("https://") || word.Contains("/"))
                        wordColor = SKColors.SkyBlue; 
                    else if (upperWord.Contains("SHEDULER") || upperWord.Contains("TASK"))
                        wordColor = _theme.Method; 
                    else
                        wordColor = _theme.Foreground; 

                    canvas.DrawText(word + " ", currentX, lineY, _font, cache.Fill(wordColor));
                    currentX += _font.MeasureText(word + " ");
                }
            }

            if (_cursorVisible && ActiveTerminal.OutputLines.Count > 0)
            {
                string lastLine = ActiveTerminal.OutputLines[^1];
                float lastLineY = startY + ((ActiveTerminal.OutputLines.Count - 1) * lineHeight);
                float lineWidth = _font.MeasureText(lastLine);
                canvas.DrawRect(x + lineWidth + 2, lastLineY + 2, 8, 2, cache.Fill(_theme.Cursor, antiAlias: false));
            }
        }
        
        canvas.Restore();

        DrawScrollbar(canvas);
    }
    
    private void DrawScrollbar(SKCanvas canvas)
    {
        if (_terminals.Count == 0) return;
    
        var term = ActiveTerminal;
        float contentHeight = Bounds.Height - TabHeight;
        float totalHeight = term.OutputLines.Count * (_font.Size + LineSpacing) + 20;
    
        if (totalHeight <= contentHeight) return;

        var scrollPaint = PaintCache.Shared.Fill(_theme.LineHighlight.WithAlpha(150));

        float viewRatio = contentHeight / totalHeight;
        float barHeight = Math.Max(20, contentHeight * viewRatio);
        float barY = Bounds.Top + TabHeight + (term.ScrollY / totalHeight) * contentHeight;

        var vBar = new SKRect(Bounds.Right - 7, barY, Bounds.Right - 1, barY + barHeight);
        canvas.DrawRoundRect(vBar, 3, 3, scrollPaint);
    }
    
    private void AutoScrollToBottom() {
        if (ActiveOrNull == null) return;
        float totalHeight = ActiveTerminal.OutputLines.Count * (_font.Size + LineSpacing);
        ActiveTerminal.ScrollY = Math.Max(0, totalHeight - (Bounds.Height - TabHeight - 30));
    }
    
    public void ApplyScroll(float deltaY) {
        if (ActiveOrNull == null) return;
        float totalHeight = ActiveTerminal.OutputLines.Count * (_font.Size + LineSpacing) + 20;
        float maxScroll = Math.Max(0, totalHeight - (Bounds.Height - TabHeight));
        ActiveTerminal.ScrollY = Math.Clamp(ActiveTerminal.ScrollY + deltaY, 0, maxScroll);
    }
    
    public void HandleSpecialKey(Key key) {
        if (ActiveOrNull is not { } term) return;
        if (key == Key.Up && term.CommandHistory.Count > 0 && term.HistoryIndex < term.CommandHistory.Count - 1) {
            term.HistoryIndex++;
            ClearCurrentLineAndSet(term.CommandHistory[^(term.HistoryIndex + 1)]);
        }
        else if (key == Key.Down) {
            if (term.HistoryIndex > 0) {
                term.HistoryIndex--;
                ClearCurrentLineAndSet(term.CommandHistory[^(term.HistoryIndex + 1)]);
            } else if (term.HistoryIndex == 0) {
                term.HistoryIndex = -1;
                ClearCurrentLineAndSet("");
            }
        }
    }
    
    private void ClearCurrentLineAndSet(string cmd) {
        if (ActiveOrNull is not { } term) return;
        while(term.CurrentInput.Length > 0) HandleKeyDown("Backspace");
        foreach(char c in cmd) HandleKeyDown(c.ToString());
    }
    
    public void OnMouseDown(float x, float y)
    {
        // Zona de resize mínima (o splitter); o resto da barra de abas é clicável.
        if (Math.Abs(y - Bounds.Top) < ResizeZone)
        {
            _isResizing = true;
            _lastMouseY = y;
            return; 
        }
        
        if (y >= Bounds.Top && y <= Bounds.Top + TabHeight)
        {
            float relX = x - Bounds.Left;
        
            for (int i = 0; i < _terminals.Count; i++)
            {
                float tabStartX = i * (TabWidth + 1);
                float tabEndX = tabStartX + TabWidth;

                if (relX >= tabStartX && relX <= tabEndX)
                {
                    if (relX > tabEndX - 25)
                    {
                        CloseTab(i);
                    }
                    else
                    {
                        _activeTabIndex = i;
                    }
                    return;
                }
            }

            float plusBtnStart = _terminals.Count * (TabWidth + 1);
            if (relX > plusBtnStart && relX < plusBtnStart + 40)
            {
                CreateNewTab("bash", forceNew: true);
            }
            return;
        }
    }
    
    public void CloseTab(int index)
    {
        if (index < 0 || index >= _terminals.Count) return;

        lock (_terminals)
        {
            try {
                _terminals[index].Service.SendCommand("exit\n");
                _terminals[index].Service.Stop();
            } catch { /* Ignora erros ao fechar */ }

            _terminals.RemoveAt(index);

            if (_activeTabIndex >= _terminals.Count)
            {
                _activeTabIndex = Math.Max(0, _terminals.Count - 1);
            }
        
            if (_terminals.Count == 0)
            {
                //CreateNewTab("bash");
                IsVisible = false;
            }
        }
    }
    
    public void ShutdownAllTerminals()
    {
        lock (_terminals)
        {
            foreach (var terminal in _terminals)
            {
                terminal.Service.Stop();
            }
            _terminals.Clear();
        }
    }
    
    public void InterruptActiveTerminal()
    {
        if (_terminals.Count > 0)
        {
            ActiveTerminal.Service.SendInterrupt();
        }
    }
    
    public void OnMouseMove(float x, float y, float windowHeight)
    {
        if (_isResizing)
        {
            float deltaY = _lastMouseY - y; 
            Height = Math.Clamp(Height + deltaY, 100, windowHeight - 200);
            _lastMouseY = y;
            return;
        }
        
        if (_isDraggingVertical && _terminals.Count > 0)
        {
            var term = ActiveTerminal;
            lock (term.OutputLines)
            {
                float totalHeight = term.OutputLines.Count * (_font.Size + LineSpacing) + 20;
                float deltaY = y - _lastMouseY;
                float contentHeight = Bounds.Height - TabHeight;
                float scrollDelta = (deltaY / contentHeight) * totalHeight;
            
                ApplyScroll(scrollDelta);
                _lastMouseY = y;
            }
        }
    }
    public void OnMouseUp() 
    {
        _isResizing = false;
        _isDraggingVertical = false;
    }
    
    public void ApplyTheme(EditorTheme theme) => _theme = theme;
    
    public void Update(double deltaTime)
    {
        _cursorTimer += deltaTime;
        if (_cursorTimer > 0.5) { _cursorVisible = !_cursorVisible; _cursorTimer = 0; }
    }
}