using System.Text.Json;

namespace Winco.Core.Config;

public sealed class ConfigStore
{
    private static readonly object FileLock = new();
    private readonly string configPath;
    private readonly string corruptPath;

    public ConfigStore(string? directory = null)
    {
        directory ??= Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Winco");
        configPath = Path.Combine(directory, "config.json");
        corruptPath = Path.Combine(directory, "config.corrupt.json");
    }

    public WincoConfig Load()
    {
        lock (FileLock)
        {
            try
            {
                return JsonSerializer.Deserialize<WincoConfig>(File.ReadAllText(configPath), WincoJson.Options)
                    ?? throw new JsonException("A configuração está vazia.");
            }
            catch (FileNotFoundException)
            {
                return CreateDefault();
            }
            catch (DirectoryNotFoundException)
            {
                return CreateDefault();
            }
            catch (JsonException)
            {
                try
                {
                    File.Move(configPath, corruptPath, overwrite: true);
                }
                catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
                {
                    // A configuração em memória continua disponível se o disco recusar o backup.
                    System.Diagnostics.Trace.TraceWarning(exception.Message);
                }

                return CreateDefault();
            }
        }
    }

    public void Save(WincoConfig config)
    {
        string json = JsonSerializer.Serialize(config, WincoJson.Options);
        string temporaryPath = configPath + ".tmp";

        lock (FileLock)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(configPath)!);
            FileStream stream;
            try
            {
                stream = new FileStream(temporaryPath, FileMode.CreateNew, FileAccess.Write, FileShare.None);
            }
            catch (IOException) when (File.Exists(temporaryPath))
            {
                // Outra execução pode estar a escrever ou ter deixado um temporário após uma interrupção.
                temporaryPath += "." + Guid.NewGuid().ToString("N");
                stream = new FileStream(temporaryPath, FileMode.CreateNew, FileAccess.Write, FileShare.None);
            }

            try
            {
                using (stream)
                using (var writer = new StreamWriter(stream))
                {
                    writer.Write(json);
                }

                File.Move(temporaryPath, configPath, overwrite: true);
            }
            catch
            {
                File.Delete(temporaryPath);
                throw;
            }
        }
    }

    private static WincoConfig CreateDefault()
    {
        var profile = new Profile { Id = Guid.NewGuid(), Name = "Predefinido" };
        return new WincoConfig { ActiveProfileId = profile.Id, Profiles = [profile] };
    }
}
