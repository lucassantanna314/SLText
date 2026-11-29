namespace SLText.Core.Input;

/// <summary>Último diretório usado em diálogos de arquivo.</summary>
public sealed class LastDirectory
{
    public string Path { get; private set; } = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);

    /// <summary>Atualiza para a pasta do arquivo informado; vazio ou sem diretório é ignorado.</summary>
    public void Update(string path)
    {
        if (string.IsNullOrEmpty(path)) return;
        try
        {
            var directory = System.IO.Path.GetDirectoryName(path);
            if (!string.IsNullOrEmpty(directory)) Path = directory;
        }
        catch { }
    }
}
