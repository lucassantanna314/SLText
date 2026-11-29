using SLText.Core.Engine.Model;

namespace SLText.View.Components;

/// <summary>Filtro da árvore do explorer: mantém nós cujo nome contém o termo ou que têm filhos que contêm.</summary>
public static class FileTreeFilter
{
    /// <param name="query">Termo já em minúsculas.</param>
    public static List<FileNode> Filter(List<FileNode> nodes, string query)
    {
        var result = new List<FileNode>();
        foreach (var node in nodes)
        {
            bool matches = node.Name.ToLower().Contains(query);
            List<FileNode> matchedChildren = new();

            if (node.IsDirectory)
            {
                matchedChildren = Filter(node.Children, query);
            }

            if (matches || matchedChildren.Count > 0)
            {
                if (matchedChildren.Count > 0) node.IsExpanded = true;
                result.Add(node);
            }
        }
        return result;
    }
}
