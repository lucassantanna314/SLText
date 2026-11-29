using System.Text.Json;
using SLText.Core.Abstractions;
using SLText.Core.Engine.Model;

namespace SLText.Core.Workspace;

/// <summary>Descobre configurações de execução de uma pasta (launchSettings.json), sem I/O direto.</summary>
public class RunConfigurationScanner
{
    private readonly IFileSystem _fileSystem;

    public RunConfigurationScanner(IFileSystem fileSystem) => _fileSystem = fileSystem;

    /// <summary>Perfis de cada launchSettings.json; se não houver nenhum, uma configuração "Default Run".</summary>
    public List<RunConfiguration> Scan(string rootPath)
    {
        var configurations = new List<RunConfiguration>();
        if (string.IsNullOrEmpty(rootPath) || !_fileSystem.DirectoryExists(rootPath)) return configurations;

        foreach (var file in _fileSystem.FindFiles(rootPath, "launchSettings.json"))
            ParseLaunchSettings(file, configurations);

        if (configurations.Count == 0)
        {
            configurations.Add(new RunConfiguration
            {
                Name = "Default Run",
                Command = "dotnet run",
                WorkingDirectory = rootPath
            });
        }
        return configurations;
    }

    private void ParseLaunchSettings(string filePath, List<RunConfiguration> into)
    {
        try
        {
            using var doc = JsonDocument.Parse(_fileSystem.ReadAllText(filePath));
            if (!doc.RootElement.TryGetProperty("profiles", out var profiles)) return;

            string? workingDir = Path.GetDirectoryName(Path.GetDirectoryName(filePath)); // sobe 1 nível de 'Properties'

            foreach (var profile in profiles.EnumerateObject())
            {
                var config = new RunConfiguration
                {
                    Name = profile.Name,
                    WorkingDirectory = workingDir ?? "",
                    IsGenerated = true
                };

                if (profile.Value.TryGetProperty("commandName", out var cmd))
                    config.Command = cmd.GetString() == "Project" ? "dotnet run" : cmd.GetString() ?? "";

                into.Add(config);
            }
        }
        catch { /* arquivo ilegível ou JSON inválido: ignorado, como antes */ }
    }
}
