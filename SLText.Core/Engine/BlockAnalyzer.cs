using System.Text.RegularExpressions;

namespace SLText.Core.Engine;

public record CodeBlock(int StartLine, int EndLine, int IndentLevel);

public class BlockAnalyzer
{
    public List<CodeBlock> AnalyzeBlocks(TextBuffer buffer, string extension)
    {
        var blocks = new List<CodeBlock>();
        var lines = buffer.GetLines().ToList();
        
        if (string.Equals(extension, ".html", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(extension, ".xml", StringComparison.OrdinalIgnoreCase))
            return AnalyzeHtmlBlocks(lines);
        
        return AnalyzeCurlyBraceBlocks(lines);
    }

    /// <summary>Devolve o índice do fecho da string que abre em <paramref name="start"/> (ou o fim da linha).</summary>
    private static int SkipString(string text, int start)
    {
        char quote = text[start];
        for (int i = start + 1; i < text.Length; i++)
        {
            if (text[i] == '\\') i++;
            else if (text[i] == quote) return i;
        }
        return text.Length;
    }

    private List<CodeBlock> AnalyzeCurlyBraceBlocks(List<string> lines)
    {
        bool inBlockComment = false;
        var blocks = new List<CodeBlock>();
        var stack = new Stack<(int line, int indent, char type)>(); 

        for (int i = 0; i < lines.Count; i++)
        {
            string text = lines[i];
            for (int col = 0; col < text.Length; col++)
            {
                char c = text[col];

                // Comentários e strings não abrem/fecham blocos.
                if (inBlockComment)
                {
                    if (c == '*' && col + 1 < text.Length && text[col + 1] == '/') { inBlockComment = false; col++; }
                    continue;
                }
                if (c == '/' && col + 1 < text.Length)
                {
                    if (text[col + 1] == '/') break;
                    if (text[col + 1] == '*') { inBlockComment = true; col++; continue; }
                }
                if (c == '"' || c == '\'')
                {
                    col = SkipString(text, col);
                    continue;
                }

                if (c == '{' || c == '[')
                {
                    stack.Push((i, GetIndentLevel(text), c));
                }
                else if (stack.Count > 0)
                {
                    var start = stack.Peek();
                    
                    if ((c == '}' && start.type == '{') || (c == ']' && start.type == '['))
                    {
                        stack.Pop();
                        if (i > start.line) 
                            blocks.Add(new CodeBlock(start.line, i, start.indent));
                    }
                }
            }
        }
        return blocks;
    }

    private List<CodeBlock> AnalyzeHtmlBlocks(List<string> lines)
    {
        var blocks = new List<CodeBlock>();
        
        var stack = new Stack<(int line, int indent, string tagName)>();

        var tagRegex = new Regex(@"<(/?)([a-zA-Z0-9]+)[^>]*>", RegexOptions.Compiled);

        for (int i = 0; i < lines.Count; i++)
        {
            string text = lines[i];
            var matches = tagRegex.Matches(text);

            foreach (Match match in matches)
            {
                bool isClosing = match.Groups[1].Value == "/";
                string tagName = match.Groups[2].Value;

                if (match.Value.EndsWith("/>")) continue;
                if (tagName == "br" || tagName == "hr" || tagName == "img" || tagName == "link") continue;

                if (!isClosing)
                {
                    stack.Push((i, GetIndentLevel(text), tagName));
                }
                else if (stack.Count > 0 && stack.Peek().tagName == tagName)
                {
                    var start = stack.Pop();
                    if (i > start.line)
                    {
                        blocks.Add(new CodeBlock(start.line, i, start.indent));
                    }
                }
            }
        }
        return blocks;
    }

    private int GetIndentLevel(string line)
    {
        int count = 0;
        foreach (var c in line) {
            if (c == ' ') count++;
            else if (c == '\t') count += 4;
            else break;
        }
        return count;
    }
}