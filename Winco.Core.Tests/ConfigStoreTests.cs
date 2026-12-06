using Winco.Core.Config;
using Winco.Core.Rules;

namespace Winco.Core.Tests;

public sealed class ConfigStoreTests : IDisposable
{
    private readonly DirectoryInfo directory = Directory.CreateTempSubdirectory("Winco-");

    [Fact]
    public void GuardarECarregar_PreservaOPerfilEAsRegrasDaVersao1()
    {
        string fixture = Path.Combine(AppContext.BaseDirectory, "fixtures", "config-v1.json");
        string path = Path.Combine(directory.FullName, "config.json");
        File.Copy(fixture, path);
        var store = new ConfigStore(directory.FullName);

        WincoConfig original = store.Load();
        store.Save(original);
        WincoConfig loaded = store.Load();

        Assert.Equal(1, loaded.SchemaVersion);
        Profile profile = Assert.Single(loaded.Profiles);
        Assert.Equal(profile.Id, loaded.ActiveProfileId);
        Rule rule = Assert.Single(profile.Rules);
        Assert.Equal("notepad.exe", rule.Match.ProcessName);
        Assert.Equal(RgbColor.Parse("#FF0000"), rule.Style.BorderColor);
        Assert.Equal(CornerPreference.Square, rule.Style.Corners);
        Assert.Equal(File.ReadAllText(fixture).TrimEnd(), File.ReadAllText(path));
        Assert.False(File.Exists(path + ".tmp"));
    }

    [Fact]
    public void CarregarSemFicheiro_DevolvePerfilPredefinido()
    {
        WincoConfig config = new ConfigStore(directory.FullName).Load();

        AssertDefaultProfile(config);
    }

    [Theory]
    [InlineData("{ inválido")]
    [InlineData("null")]
    public void CarregarFicheiroInvalido_GuardaCopiaEDevolvePredefinido(string json)
    {
        string path = Path.Combine(directory.FullName, "config.json");
        File.WriteAllText(path, json);

        WincoConfig config = new ConfigStore(directory.FullName).Load();

        AssertDefaultProfile(config);
        Assert.False(File.Exists(path));
        Assert.Equal(json, File.ReadAllText(Path.Combine(directory.FullName, "config.corrupt.json")));
    }

    [Fact]
    public void CarregarComPropriedadeDesconhecida_IgnoraAPropriedade()
    {
        string path = Path.Combine(directory.FullName, "config.json");
        string fixture = Path.Combine(AppContext.BaseDirectory, "fixtures", "config-v1.json");
        string json = File.ReadAllText(fixture);
        File.WriteAllText(path, json.Insert(json.IndexOf('{') + 1, "\"propriedadeFutura\": true,"));

        WincoConfig config = new ConfigStore(directory.FullName).Load();

        Assert.Equal("notepad.exe", Assert.Single(Assert.Single(config.Profiles).Rules).Match.ProcessName);
        Assert.True(File.Exists(path));
    }

    private static void AssertDefaultProfile(WincoConfig config)
    {
        Assert.Equal(1, config.SchemaVersion);
        Profile profile = Assert.Single(config.Profiles);
        Assert.NotEqual(Guid.Empty, profile.Id);
        Assert.Equal(profile.Id, config.ActiveProfileId);
        Assert.Equal("Predefinido", profile.Name);
        Assert.Empty(profile.Rules);
    }

    public void Dispose() => directory.Delete(recursive: true);
}
