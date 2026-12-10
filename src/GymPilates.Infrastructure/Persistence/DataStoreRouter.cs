using GymPilates.Application.Abstractions.Persistence;
using GymPilates.Domain.Entities;

namespace GymPilates.Infrastructure.Persistence;

/// <summary>
/// Enrutador SOLID de persistencia: delega en IndexedDB local o en Google Sheets (Drive)
/// según la configuración activa, manteniendo un caché local de respaldo cuando se usa Google Sheets.
/// </summary>
public sealed class DataStoreRouter(
    IndexedDbDataStore indexedDb,
    GoogleSheetsDataStore googleSheets,
    IConfiguracionRepository configRepo) : IDataStore, IDataStoreManager
{
    private ConfiguracionSistema? _currentConfig;

    public string ProviderName => ActiveProviderName;

    public string ActiveProviderName =>
        _currentConfig?.ModoAlmacenamiento == ConfiguracionSistema.ModoGoogleSheets &&
        !string.IsNullOrWhiteSpace(_currentConfig.GoogleSheetsWebAppUrl)
            ? googleSheets.ProviderName
            : indexedDb.ProviderName;

    private async Task<IDataStore> ResolveStoreAsync()
    {
        _currentConfig ??= await configRepo.GetAsync();

        if (_currentConfig.ModoAlmacenamiento == ConfiguracionSistema.ModoGoogleSheets &&
            !string.IsNullOrWhiteSpace(_currentConfig.GoogleSheetsWebAppUrl))
        {
            googleSheets.Configure(_currentConfig.GoogleSheetsWebAppUrl, _currentConfig.GoogleSheetsApiToken);
            return googleSheets;
        }

        return indexedDb;
    }

    public async Task<List<T>> GetAllAsync<T>(string collectionName, CancellationToken ct = default)
    {
        var store = await ResolveStoreAsync();
        if (ReferenceEquals(store, googleSheets))
        {
            var remote = await googleSheets.GetAllAsync<T>(collectionName, ct);
            // Guardar espejo local para consultas rápidas y respaldo
            await indexedDb.SaveAllAsync(collectionName, remote, ct);
            return remote;
        }

        return await indexedDb.GetAllAsync<T>(collectionName, ct);
    }

    public async Task SaveAllAsync<T>(string collectionName, IReadOnlyList<T> items, CancellationToken ct = default)
    {
        var store = await ResolveStoreAsync();
        if (ReferenceEquals(store, googleSheets))
        {
            await googleSheets.SaveAllAsync(collectionName, items, ct);
        }

        await indexedDb.SaveAllAsync(collectionName, items, ct);
    }

    public async Task<GymDatabaseSnapshot> ExportSnapshotAsync(CancellationToken ct = default)
    {
        var store = await ResolveStoreAsync();
        return await store.ExportSnapshotAsync(ct);
    }

    public async Task ImportSnapshotAsync(GymDatabaseSnapshot snapshot, CancellationToken ct = default)
    {
        var store = await ResolveStoreAsync();
        await store.ImportSnapshotAsync(snapshot, ct);
        if (ReferenceEquals(store, googleSheets))
        {
            await indexedDb.ImportSnapshotAsync(snapshot, ct);
        }
    }

    public async Task<(bool Ok, string Message)> PingAsync(CancellationToken ct = default)
    {
        var store = await ResolveStoreAsync();
        return await store.PingAsync(ct);
    }

    public async Task<ConfiguracionSistema> GetConfigAsync()
    {
        _currentConfig = await configRepo.GetAsync();
        return _currentConfig;
    }

    public async Task SaveConfigAsync(ConfiguracionSistema config)
    {
        _currentConfig = config;
        await configRepo.SaveAsync(config);
        if (!string.IsNullOrWhiteSpace(config.GoogleSheetsWebAppUrl))
        {
            googleSheets.Configure(config.GoogleSheetsWebAppUrl, config.GoogleSheetsApiToken);
        }
    }

    public async Task<(bool Ok, string Message)> TestGoogleSheetsConnectionAsync(string webAppUrl, string apiToken)
    {
        googleSheets.Configure(webAppUrl, apiToken);
        return await googleSheets.PingAsync();
    }

    public async Task<(bool Ok, string Message)> SyncLocalToGoogleSheetsAsync()
    {
        var config = await GetConfigAsync();
        if (string.IsNullOrWhiteSpace(config.GoogleSheetsWebAppUrl))
            return (false, "Configurá primero la URL del Web App de Google Sheets.");

        try
        {
            googleSheets.Configure(config.GoogleSheetsWebAppUrl, config.GoogleSheetsApiToken);
            var localSnapshot = await indexedDb.ExportSnapshotAsync();
            await googleSheets.ImportSnapshotAsync(localSnapshot);
            return (true, $"Sincronización completa: {localSnapshot.Alumnos.Count} alumnos y {localSnapshot.Pagos.Count} pagos subidos a Google Drive.");
        }
        catch (Exception ex)
        {
            return (false, $"No se pudo subir a Google Sheets: {ex.Message}");
        }
    }

    public async Task<(bool Ok, string Message)> PullGoogleSheetsToLocalAsync()
    {
        var config = await GetConfigAsync();
        if (string.IsNullOrWhiteSpace(config.GoogleSheetsWebAppUrl))
            return (false, "Configurá primero la URL del Web App de Google Sheets.");

        try
        {
            googleSheets.Configure(config.GoogleSheetsWebAppUrl, config.GoogleSheetsApiToken);
            var remoteSnapshot = await googleSheets.ExportSnapshotAsync();
            await indexedDb.ImportSnapshotAsync(remoteSnapshot);
            return (true, $"Datos actualizados desde Google Drive ({remoteSnapshot.Alumnos.Count} alumnos, {remoteSnapshot.Pagos.Count} pagos).");
        }
        catch (Exception ex)
        {
            return (false, $"No se pudo descargar desde Google Sheets: {ex.Message}");
        }
    }

    public Task<GymDatabaseSnapshot> ExportBackupAsync() => ExportSnapshotAsync();

    public Task ImportBackupAsync(GymDatabaseSnapshot snapshot) => ImportSnapshotAsync(snapshot);
}
