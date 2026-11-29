using SLText.Core.Engine.Model;

namespace SLText.View.Components;

/// <summary>
/// Filtro da árvore do explorer. Não muda os nós: guarda quais são visíveis (nome casa ou tem descendente que casa)
/// e quais pastas ficam abertas por causa do filtro, então limpar a busca restaura o estado do usuário.
/// Pastas ainda não carregadas são lidas sob demanda (com limite de custo) para que a busca as enxergue.
/// </summary>
public sealed class FileTreeFilter
{
    private const int MaxDirectoriesToLoad = 300;
    private static readonly string[] SkippedDirectories = { ".git", "node_modules", "bin", "obj" };

    private readonly HashSet<FileNode> _visible = new();
    private readonly HashSet<FileNode> _openByFilter = new();
    private readonly HashSet<FileNode> _loaded = new();

    public bool Active { get; private set; }

    public void Clear()
    {
        Active = false;
        _visible.Clear();
        _openByFilter.Clear();
    }

    /// <param name="query">Termo já em minúsculas.</param>
    /// <param name="loadChildren">Carrega os filhos de uma pasta (sob demanda).</param>
    public void Apply(IEnumerable<FileNode> roots, string query, Action<FileNode>? loadChildren = null)
    {
        Clear();
        Active = true;
        int budget = MaxDirectoriesToLoad;
        foreach (var node in roots) Visit(node, query, loadChildren, ref budget);
    }

    private bool Visit(FileNode node, string query, Action<FileNode>? load, ref int budget)
    {
        bool matches = node.Name.ToLower().Contains(query);
        bool childMatches = false;

        if (node.IsDirectory)
        {
            if (load != null && node.Children.Count == 0 && budget > 0 && !_loaded.Contains(node)
                && !SkippedDirectories.Contains(node.Name))
            {
                budget--;
                _loaded.Add(node);
                load(node);
            }

            foreach (var child in node.Children)
                childMatches |= Visit(child, query, load, ref budget);
        }

        if (childMatches) _openByFilter.Add(node);
        if (matches || childMatches) _visible.Add(node);
        return matches || childMatches;
    }

    public IEnumerable<FileNode> Roots(List<FileNode> roots) => Active ? roots.Where(_visible.Contains) : roots;

    public IEnumerable<FileNode> Children(FileNode node) =>
        Active ? node.Children.Where(_visible.Contains) : node.Children;

    public bool IsOpen(FileNode node) => node.IsDirectory && (node.IsExpanded || (Active && _openByFilter.Contains(node)));
}
