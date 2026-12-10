using System.Text;
using System.Text.Json;
using GymPilates.Application.Abstractions.Persistence;
using GymPilates.Domain.Entities;

namespace GymPilates.Infrastructure.Persistence;

/// <summary>
/// Persistencia remota contra una planilla de Google Sheets en Google Drive mediante Google Apps Script Web App.
/// Envía peticiones POST con Content-Type text/plain para evitar bloqueos CORS preflight desde Blazor WebAssembly.
/// </summary>
public sealed class GoogleSheetsDataStore(HttpClient httpClient) : IDataStore
{
    private static readonly JsonSerializerOptions JsonOpts = new(JsonSerializerDefaults.Web);

    private string _webAppUrl = string.Empty;
    private string _apiToken = string.Empty;

    public string ProviderName => "Google Sheets (Google Drive)";

    public void Configure(string webAppUrl, string apiToken)
    {
        _webAppUrl = webAppUrl.Trim();
        _apiToken = apiToken.Trim();
    }

    public async Task<List<T>> GetAllAsync<T>(string collectionName, CancellationToken ct = default)
    {
        var resp = await SendAsync<SheetsCollectionResponse<T>>(new
        {
            action = "getCollection",
            token = _apiToken,
            collection = collectionName
        }, ct);

        return resp.Data ?? [];
    }

    public async Task SaveAllAsync<T>(string collectionName, IReadOnlyList<T> items, CancellationToken ct = default)
    {
        await SendAsync<SheetsGenericResponse>(new
        {
            action = "saveCollection",
            token = _apiToken,
            collection = collectionName,
            items
        }, ct);
    }

    public async Task<GymDatabaseSnapshot> ExportSnapshotAsync(CancellationToken ct = default)
    {
        var resp = await SendAsync<SheetsSnapshotResponse>(new
        {
            action = "exportAll",
            token = _apiToken
        }, ct);

        return resp.Data ?? new GymDatabaseSnapshot();
    }

    public async Task ImportSnapshotAsync(GymDatabaseSnapshot snapshot, CancellationToken ct = default)
    {
        await SendAsync<SheetsGenericResponse>(new
        {
            action = "importAll",
            token = _apiToken,
            snapshot
        }, ct);
    }

    public async Task<(bool Ok, string Message)> PingAsync(CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(_webAppUrl))
            return (false, "Ingresá la URL del Web App de Google Apps Script.");

        try
        {
            var resp = await SendAsync<SheetsGenericResponse>(new
            {
                action = "ping",
                token = _apiToken
            }, ct);

            return (resp.Ok, resp.Message ?? "Conexión exitosa con Google Sheets.");
        }
        catch (Exception ex)
        {
            return (false, $"Error conectando con Google Sheets: {ex.Message}");
        }
    }

    private async Task<TResponse> SendAsync<TResponse>(object payload, CancellationToken ct)
        where TResponse : SheetsBaseResponse
    {
        if (string.IsNullOrWhiteSpace(_webAppUrl))
            throw new InvalidOperationException("No está configurada la URL de Google Sheets.");

        var json = JsonSerializer.Serialize(payload, JsonOpts);
        using var content = new StringContent(json, Encoding.UTF8, "text/plain");
        using var response = await httpClient.PostAsync(_webAppUrl, content, ct);

        var responseText = await response.Content.ReadAsStringAsync(ct);
        if (!response.IsSuccessStatusCode)
            throw new InvalidOperationException($"Google Sheets respondió HTTP {(int)response.StatusCode}.");

        var parsed = JsonSerializer.Deserialize<TResponse>(responseText, JsonOpts)
            ?? throw new InvalidOperationException("Respuesta inválida de Google Apps Script.");

        if (!parsed.Ok)
            throw new InvalidOperationException(parsed.Error ?? parsed.Message ?? "Error desconocido en Google Sheets.");

        return parsed;
    }

    private class SheetsBaseResponse
    {
        public bool Ok { get; set; }
        public string? Message { get; set; }
        public string? Error { get; set; }
    }

    private sealed class SheetsGenericResponse : SheetsBaseResponse { }

    private sealed class SheetsCollectionResponse<T> : SheetsBaseResponse
    {
        public List<T>? Data { get; set; }
    }

    private sealed class SheetsSnapshotResponse : SheetsBaseResponse
    {
        public GymDatabaseSnapshot? Data { get; set; }
    }
}
