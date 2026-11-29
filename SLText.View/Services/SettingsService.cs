using System.Reflection;
using System.Text.Json;
using SLText.Core.Abstractions;

namespace SLText.View.Services;

/// <summary>Agenda uma ação para daqui a um tempo; reagendar cancela a anterior. Injetável para testes.</summary>
public interface IDebouncer : IDisposable
{
    void Schedule(TimeSpan delay, Action action);
    void Cancel();
}

public sealed class TimerDebouncer : IDebouncer
{
    private readonly object _lock = new();
    private Timer? _timer;

    public void Schedule(TimeSpan delay, Action action)
    {
        lock (_lock)
        {
            _timer?.Dispose();
            _timer = new Timer(_ => action(), null, delay, Timeout.InfiniteTimeSpan);
        }
    }

    public void Cancel()
    {
        lock (_lock) { _timer?.Dispose(); _timer = null; }
    }

    public void Dispose() => Cancel();
}

/// <summary>
/// Carrega os padrões embutidos (defaults.json), aplica por cima settings.json do usuário (só as chaves
/// presentes e válidas) e persiste o estado de sessão em session.json com save debounced.
/// </summary>
public sealed class SettingsService : IDisposable
{
    public static readonly TimeSpan DefaultDebounce = TimeSpan.FromSeconds(1);
    private const string DefaultsResource = "SLText.defaults.json";

    private readonly IFileSystem _fs;
    private readonly IDebouncer _debouncer;
    private readonly TimeSpan _delay;
    private readonly object _lock = new();
    private SessionState? _pending;
    private (float FontSize, string Theme)? _pendingSettings;

    public string ConfigDirectory { get; }
    public string SettingsPath { get; }
    public string SessionPath { get; }

    public EditorSettings Settings { get; private set; } = new();
    public SessionState Session { get; private set; } = new();

    /// <summary>~/.config/SLText no Linux (ApplicationData + "SLText").</summary>
    public static string DefaultConfigDirectory() =>
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "SLText");

    public SettingsService(IFileSystem fs, string? configDirectory = null, IDebouncer? debouncer = null, TimeSpan? debounceDelay = null)
    {
        _fs = fs;
        ConfigDirectory = configDirectory ?? DefaultConfigDirectory();
        SettingsPath = Path.Combine(ConfigDirectory, "settings.json");
        SessionPath = Path.Combine(ConfigDirectory, "session.json");
        _debouncer = debouncer ?? new TimerDebouncer();
        _delay = debounceDelay ?? DefaultDebounce;
    }

    /// <summary>Carrega configurações e sessão (migrando campos de sessão do settings.json antigo, uma vez). Nunca lança.</summary>
    public void Load()
    {
        var settings = new EditorSettings();
        Apply(settings, ReadEmbeddedDefaults());

        JsonElement? user = ReadJsonObject(SettingsPath);
        if (user != null) Apply(settings, user.Value);
        Settings = settings;

        var session = ReadSession();
        if (session == null)
        {
            session = new SessionState();
            if (user != null && MigrateLegacy(user.Value, session))
                WriteSession(session);
        }
        Session = session;
    }

    /// <summary>Atualiza a sessão em memória e agenda o save (debounced).</summary>
    public void SaveSessionDebounced(SessionState session)
    {
        lock (_lock)
        {
            Session = session;
            _pending = session;
            _debouncer.Schedule(_delay, Flush);
        }
    }

    /// <summary>
    /// Atualiza tema/fonte em memória e agenda a gravação no settings.json (debounced).
    /// Só as chaves fontSize e theme são reescritas; as demais chaves do arquivo do usuário são preservadas.
    /// </summary>
    public void SaveSettingsDebounced(float fontSize, string theme)
    {
        lock (_lock)
        {
            Settings.FontSize = fontSize;
            Settings.Theme = theme;
            _pendingSettings = (fontSize, theme);
            _debouncer.Schedule(_delay, Flush);
        }
    }

    /// <summary>Grava imediatamente o que estiver pendente (sessão e/ou configurações).</summary>
    public void Flush()
    {
        SessionState? toSave;
        (float FontSize, string Theme)? settingsToSave;
        lock (_lock)
        {
            toSave = _pending;
            settingsToSave = _pendingSettings;
            _pending = null;
            _pendingSettings = null;
            _debouncer.Cancel();
        }
        if (toSave != null) WriteSession(toSave);
        if (settingsToSave != null) WriteSettings(settingsToSave.Value.FontSize, settingsToSave.Value.Theme);
    }

    private void WriteSettings(float fontSize, string theme)
    {
        try
        {
            // Preserva chaves desconhecidas/extras do arquivo existente (ex.: tabSize).
            var map = new Dictionary<string, JsonElement>(StringComparer.OrdinalIgnoreCase);
            var existing = ReadJsonObject(SettingsPath);
            if (existing != null)
                foreach (var p in existing.Value.EnumerateObject())
                    if (!p.Name.Equals("fontSize", StringComparison.OrdinalIgnoreCase)
                        && !p.Name.Equals("theme", StringComparison.OrdinalIgnoreCase))
                        map[p.Name] = p.Value;

            var output = new Dictionary<string, object> { ["fontSize"] = fontSize, ["theme"] = theme };
            foreach (var kv in map) output[kv.Key] = kv.Value;

            _fs.CreateDirectory(ConfigDirectory);
            _fs.WriteAllText(SettingsPath, JsonSerializer.Serialize(output, new JsonSerializerOptions { WriteIndented = true }));
        }
        catch (Exception ex) { Console.Error.WriteLine($"[CONFIG] Erro ao salvar configurações: {ex.Message}"); }
    }

    public void Dispose()
    {
        Flush();
        _debouncer.Dispose();
    }

    private static bool MigrateLegacy(JsonElement root, SessionState session)
    {
        bool found = false;
        foreach (var p in root.EnumerateObject())
        {
            if (p.NameEquals("lastRootDirectory") || p.Name.Equals("lastRootDirectory", StringComparison.OrdinalIgnoreCase))
            {
                if (p.Value.ValueKind == JsonValueKind.String) { session.LastRootDirectory = p.Value.GetString(); found = true; }
            }
            else if (p.Name.Equals("activeTab", StringComparison.OrdinalIgnoreCase))
            {
                if (p.Value.ValueKind == JsonValueKind.String) session.ActiveTab = p.Value.GetString();
            }
            else if (p.Name.Equals("openTabs", StringComparison.OrdinalIgnoreCase) && p.Value.ValueKind == JsonValueKind.Array)
            {
                session.OpenTabs = p.Value.EnumerateArray()
                    .Where(e => e.ValueKind == JsonValueKind.String).Select(e => e.GetString()!).ToList();
                found = true;
            }
        }
        return found;
    }

    private SessionState? ReadSession()
    {
        var root = ReadJsonObject(SessionPath);
        if (root == null) return null;
        var s = new SessionState();
        MigrateLegacy(root.Value, s);
        return s;
    }

    private void WriteSession(SessionState session)
    {
        try
        {
            _fs.CreateDirectory(ConfigDirectory);
            var json = JsonSerializer.Serialize(session, new JsonSerializerOptions
            {
                WriteIndented = true,
                PropertyNamingPolicy = JsonNamingPolicy.CamelCase
            });
            _fs.WriteAllText(SessionPath, json);
        }
        catch (Exception ex) { Console.Error.WriteLine($"[CONFIG] Erro ao salvar sessão: {ex.Message}"); }
    }

    private JsonElement? ReadJsonObject(string path)
    {
        try
        {
            if (!_fs.FileExists(path)) return null;
            return ParseObject(_fs.ReadAllText(path));
        }
        catch { return null; }
    }

    private static JsonElement? ParseObject(string json)
    {
        try
        {
            using var doc = JsonDocument.Parse(json, new JsonDocumentOptions
            {
                AllowTrailingCommas = true,
                CommentHandling = JsonCommentHandling.Skip
            });
            return doc.RootElement.ValueKind == JsonValueKind.Object ? doc.RootElement.Clone() : null;
        }
        catch { return null; }
    }

    private static JsonElement ReadEmbeddedDefaults()
    {
        using var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream(DefaultsResource);
        if (stream == null) return default;
        using var reader = new StreamReader(stream);
        return ParseObject(reader.ReadToEnd()) ?? default;
    }

    /// <summary>Aplica as chaves presentes e válidas; as demais mantêm o valor atual.</summary>
    private static void Apply(EditorSettings target, JsonElement root)
    {
        if (root.ValueKind != JsonValueKind.Object) return;
        foreach (var p in root.EnumerateObject())
        {
            var v = p.Value;
            switch (p.Name.ToLowerInvariant())
            {
                case "fontsize":
                    if (v.ValueKind == JsonValueKind.Number && v.TryGetSingle(out var fs) && float.IsFinite(fs)
                        && fs >= EditorSettings.MinFontSize && fs <= EditorSettings.MaxFontSize)
                        target.FontSize = fs;
                    break;
                case "tabsize":
                    if (v.ValueKind == JsonValueKind.Number && v.TryGetInt32(out var ts)
                        && ts >= EditorSettings.MinTabSize && ts <= EditorSettings.MaxTabSize)
                        target.TabSize = ts;
                    break;
                case "theme":
                    if (v.ValueKind == JsonValueKind.String && !string.IsNullOrWhiteSpace(v.GetString()))
                        target.Theme = v.GetString()!;
                    break;
            }
        }
    }
}
