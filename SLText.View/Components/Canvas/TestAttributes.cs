using System.Text.RegularExpressions;

namespace SLText.View.Components.Canvas;

/// <summary>Reconhece linhas com atributos de teste; usado pelo ícone do gutter e pelo clique de "run test".</summary>
public static class TestAttributes
{
    private static readonly Regex Pattern = new(@"\[(Test|Fact|TestMethod|TestClass)\]", RegexOptions.Compiled);

    public static bool IsTestLine(string line) => line.Contains('[') && Pattern.IsMatch(line);
}
