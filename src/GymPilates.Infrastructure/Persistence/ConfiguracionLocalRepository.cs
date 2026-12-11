using System.Text.Json;
using GymPilates.Application.Abstractions.Persistence;
using GymPilates.Domain.Entities;
using Microsoft.JSInterop;

namespace GymPilates.Infrastructure.Persistence;

public sealed class ConfiguracionLocalRepository(IJSRuntime jsRuntime, HttpClient httpClient) : IConfiguracionRepository
{
    private const string StorageKey = "gym_pilates_config_v1";
    private static readonly JsonSerializerOptions JsonOpts = new(JsonSerializerDefaults.Web);

    private ConfiguracionSistema? _cached;

    public async Task<ConfiguracionSistema> GetAsync()
    {
        if (_cached is not null)
            return _cached;

        ConfiguracionSistema? fromFile = null;
        try
        {
            var response = await httpClient.GetAsync("appsettings.json");
            if (response.IsSuccessStatusCode)
            {
                var json = await response.Content.ReadAsStringAsync();
                fromFile = JsonSerializer.Deserialize<ConfiguracionSistema>(json, JsonOpts);
            }
        }
        catch
        {
            // Sin appsettings.json o inaccesible; continuar con configuración local
        }

        ConfiguracionSistema? fromLocal = null;
        try
        {
            var raw = await jsRuntime.InvokeAsync<string?>("gymStorage.getLocal", StorageKey);
            if (!string.IsNullOrWhiteSpace(raw))
            {
                fromLocal = JsonSerializer.Deserialize<ConfiguracionSistema>(raw, JsonOpts);
            }
        }
        catch
        {
            // Ignorar errores iniciales de lectura local
        }

        var merged = fromLocal ?? fromFile ?? new ConfiguracionSistema();

        if (string.Equals(merged.NombreGimnasio, "Estudio Pilates & Bienestar", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(merged.NombreGimnasio, "Estudio Pilates", StringComparison.OrdinalIgnoreCase))
        {
            merged.NombreGimnasio = fromFile?.NombreGimnasio ?? "Kontrolle Pilates";
        }

        // Si appsettings.json define Google Sheets, forzar siempre esa conexión en todos los navegadores
        if (fromFile is not null &&
            fromFile.ModoAlmacenamiento == ConfiguracionSistema.ModoGoogleSheets &&
            !string.IsNullOrWhiteSpace(fromFile.GoogleSheetsWebAppUrl))
        {
            merged.ModoAlmacenamiento = ConfiguracionSistema.ModoGoogleSheets;
            merged.GoogleSheetsWebAppUrl = fromFile.GoogleSheetsWebAppUrl;
            merged.GoogleSheetsApiToken = fromFile.GoogleSheetsApiToken;
        }

        _cached = merged;
        Console.WriteLine($"[GymPilates][Config] Modo activo: {merged.ModoAlmacenamiento} | Estudio: {merged.NombreGimnasio}");
        return _cached;
    }

    public async Task SaveAsync(ConfiguracionSistema config)
    {
        _cached = config;
        var json = JsonSerializer.Serialize(config, JsonOpts);
        await jsRuntime.InvokeVoidAsync("gymStorage.setLocal", StorageKey, json);
    }
}
