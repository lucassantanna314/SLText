using SLText.Testing.Fakes;
using SLText.View.Services;

namespace SLText.View.Tests.Services;

public class SettingsServiceTests
{
    private const string Dir = "/cfg/SLText";
    private const string SettingsFile = Dir + "/settings.json";
    private const string SessionFile = Dir + "/session.json";

    private sealed class FakeDebouncer : IDebouncer
    {
        public Action? Pending { get; private set; }
        public TimeSpan? Delay { get; private set; }
        public int ScheduleCount { get; private set; }
        public void Schedule(TimeSpan delay, Action action) { Pending = action; Delay = delay; ScheduleCount++; }
        public void Cancel() => Pending = null;
        public void Fire() { var p = Pending; Pending = null; p?.Invoke(); }
        public void Dispose() { }
    }

    private static (SettingsService svc, FakeFileSystem fs, FakeDebouncer deb) Make(string? userSettings = null, string? session = null)
    {
        var fs = new FakeFileSystem();
        if (userSettings != null) fs.AddFile(SettingsFile, userSettings);
        if (session != null) fs.AddFile(SessionFile, session);
        var deb = new FakeDebouncer();
        return (new SettingsService(fs, Dir, deb), fs, deb);
    }

    [Fact]
    public void Sem_arquivo_usa_padroes_embutidos()
    {
        var (svc, _, _) = Make();
        svc.Load();
        Assert.Equal(16f, svc.Settings.FontSize);
        Assert.Equal("Dark", svc.Settings.Theme);
        Assert.Equal(4, svc.Settings.TabSize);
        Assert.Null(svc.Session.LastRootDirectory);
    }

    [Fact]
    public void Override_parcial_so_altera_chaves_presentes()
    {
        var (svc, _, _) = Make("{ \"fontSize\": 20, \"theme\": \"Midnight\" }");
        svc.Load();
        Assert.Equal(20f, svc.Settings.FontSize);
        Assert.Equal("Midnight", svc.Settings.Theme);
        Assert.Equal(4, svc.Settings.TabSize);
    }

    [Fact]
    public void Json_corrompido_cai_no_padrao()
    {
        var (svc, _, _) = Make("{ fontSize: ");
        svc.Load();
        Assert.Equal(16f, svc.Settings.FontSize);
        Assert.Equal("Dark", svc.Settings.Theme);
    }

    [Theory]
    [InlineData("{ \"fontSize\": \"grande\" }")]
    [InlineData("{ \"fontSize\": 1000 }")]
    [InlineData("{ \"fontSize\": -3 }")]
    [InlineData("[1,2,3]")]
    public void Valor_invalido_cai_no_padrao(string json)
    {
        var (svc, _, _) = Make(json);
        svc.Load();
        Assert.Equal(16f, svc.Settings.FontSize);
    }

    [Fact]
    public void Valor_invalido_nao_afeta_chaves_validas()
    {
        var (svc, _, _) = Make("{ \"tabSize\": 0, \"theme\": 5, \"fontSize\": 18 }");
        svc.Load();
        Assert.Equal(4, svc.Settings.TabSize);
        Assert.Equal("Dark", svc.Settings.Theme);
        Assert.Equal(18f, svc.Settings.FontSize);
    }

    [Fact]
    public void Migra_sessao_do_settings_antigo_sem_apagar_o_arquivo()
    {
        const string legacy = "{ \"FontSize\": 14, \"LastRootDirectory\": \"/proj\", \"Theme\": \"Midnight\", \"OpenTabs\": [\"/proj/a.cs\", \"/proj/b.cs\"] }";
        var (svc, fs, _) = Make(legacy);
        svc.Load();

        Assert.Equal("/proj", svc.Session.LastRootDirectory);
        Assert.Equal(new[] { "/proj/a.cs", "/proj/b.cs" }, svc.Session.OpenTabs);
        Assert.Equal(14f, svc.Settings.FontSize);
        Assert.True(fs.FileExists(SettingsFile));
        Assert.Equal(legacy, fs.Files[SettingsFile]);
        Assert.True(fs.FileExists(SessionFile));
    }

    [Fact]
    public void Migracao_acontece_uma_vez()
    {
        var (svc, fs, _) = Make("{ \"LastRootDirectory\": \"/velho\" }");
        svc.Load();
        svc.SaveSessionDebounced(new SessionState { LastRootDirectory = "/novo" });
        svc.Flush();

        var svc2 = new SettingsService(fs, Dir, new FakeDebouncer());
        svc2.Load();
        Assert.Equal("/novo", svc2.Session.LastRootDirectory);
    }

    [Fact]
    public void Sessao_existente_tem_precedencia_sobre_campos_antigos()
    {
        var (svc, _, _) = Make("{ \"LastRootDirectory\": \"/velho\" }", "{ \"lastRootDirectory\": \"/sessao\" }");
        svc.Load();
        Assert.Equal("/sessao", svc.Session.LastRootDirectory);
    }

    [Fact]
    public void Save_debounced_so_grava_ao_disparar_e_agrega()
    {
        var (svc, fs, deb) = Make();
        svc.Load();
        svc.SaveSessionDebounced(new SessionState { LastRootDirectory = "/a" });
        svc.SaveSessionDebounced(new SessionState { LastRootDirectory = "/b", OpenTabs = { "/b/x.cs" } });

        Assert.Empty(fs.Writes);
        Assert.Equal(SettingsService.DefaultDebounce, deb.Delay);

        deb.Fire();
        Assert.Single(fs.Writes);
        Assert.Equal(SessionFile, fs.Writes[0].Path);
        Assert.Contains("\"/b\"", fs.Writes[0].Contents);
        Assert.Contains("/b/x.cs", fs.Writes[0].Contents);
    }

    [Fact]
    public void Flush_grava_na_hora_e_e_idempotente()
    {
        var (svc, fs, deb) = Make();
        svc.Load();
        svc.SaveSessionDebounced(new SessionState { LastRootDirectory = "/a" });
        svc.Flush();
        svc.Flush();
        Assert.Single(fs.Writes);
        Assert.Null(deb.Pending);
    }

    [Fact]
    public void Falha_de_escrita_nao_lanca()
    {
        var (svc, fs, _) = Make();
        svc.Load();
        fs.WriteFailure = new IOException("disco cheio");
        svc.SaveSessionDebounced(new SessionState { LastRootDirectory = "/a" });
        var ex = Record.Exception(svc.Flush);
        Assert.Null(ex);
    }

    [Fact]
    public void SaveSettingsDebounced_grava_tema_e_fonte_preservando_outras_chaves()
    {
        var (svc, fs, deb) = Make("{ \"fontSize\": 12, \"theme\": \"Dark\", \"tabSize\": 2 }");
        svc.Load();
        svc.SaveSettingsDebounced(20f, "Midnight");
                deb.Fire();

        var reloaded = new SettingsService(fs, Dir, new FakeDebouncer());
        reloaded.Load();
        Assert.Equal(20f, reloaded.Settings.FontSize);
        Assert.Equal("Midnight", reloaded.Settings.Theme);
        Assert.Equal(2, reloaded.Settings.TabSize);
    }

    [Fact]
    public void Sessao_guarda_aba_ativa()
    {
        var (svc, fs, deb) = Make();
        svc.Load();
        svc.SaveSessionDebounced(new SessionState { OpenTabs = { "/a.cs", "/b.cs" }, ActiveTab = "/a.cs" });
        deb.Fire();

        var reloaded = new SettingsService(fs, Dir, new FakeDebouncer());
        reloaded.Load();
        Assert.Equal("/a.cs", reloaded.Session.ActiveTab);
        Assert.Equal(2, reloaded.Session.OpenTabs.Count);
    }
}
