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

        try
        {
            var raw = await jsRuntime.InvokeAsync<string?>("gymStorage.getLocal", StorageKey);
            if (!string.IsNullOrWhiteSpace(raw))
            {
                var parsed = JsonSerializer.Deserialize<ConfiguracionSistema>(raw, JsonOpts);
                if (parsed is not null)
                {
                    _cached = parsed;
                    return _cached;
                }
            }
        }
        catch
        {
            // Ignorar errores iniciales de lectura local
        }

        // Intentar cargar defaults opcionales de wwwroot/appsettings.json
        try
        {
            var response = await httpClient.GetAsync("appsettings.json");
            if (response.IsSuccessStatusCode)
            {
                var json = await response.Content.ReadAsStringAsync();
                var fromFile = JsonSerializer.Deserialize<ConfiguracionSistema>(json, JsonOpts);
                if (fromFile is not null)
                {
                    _cached = fromFile;
                    return _cached;
                }
            }
        }
        catch
        {
            // Sin appsettings.json o inaccesible; usar valores por defecto
        }

        _cached = new ConfiguracionSistema();
        return _cached;
    }

    public async Task SaveAsync(ConfiguracionSistema config)
    {
        _cached = config;
        var json = JsonSerializer.Serialize(config, JsonOpts);
        await jsRuntime.InvokeVoidAsync("gymStorage.setLocal", StorageKey, json);
    }
}
