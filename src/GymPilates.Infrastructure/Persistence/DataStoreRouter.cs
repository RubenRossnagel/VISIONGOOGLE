using System.Diagnostics;
using GymPilates.Application.Abstractions.Persistence;
using GymPilates.Domain.Entities;

namespace GymPilates.Infrastructure.Persistence;

/// <summary>
/// Enrutador SOLID de persistencia: delega en IndexedDB local o en Google Sheets (Drive)
/// según la configuración activa, con caché en memoria (TTL corto) y respaldo local en IndexedDB.
/// </summary>
public sealed class DataStoreRouter(
    IndexedDbDataStore indexedDb,
    GoogleSheetsDataStore googleSheets,
    IConfiguracionRepository configRepo) : IDataStore, IDataStoreManager
{
    private static readonly TimeSpan RemoteCacheTtl = TimeSpan.FromSeconds(25);

    private ConfiguracionSistema? _currentConfig;
    private readonly Dictionary<string, (DateTime FetchedAtUtc, object Items)> _memoryCache = new(StringComparer.OrdinalIgnoreCase);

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

    public async Task WarmupAsync(CancellationToken ct = default)
    {
        var store = await ResolveStoreAsync();
        if (!ReferenceEquals(store, googleSheets))
        {
            Console.WriteLine("[GymPilates][Store] Modo local IndexedDB listo.");
            return;
        }

        var sw = Stopwatch.StartNew();
        Console.WriteLine("[GymPilates][Store] Sincronizando planilla completa (exportAll)...");
        try
        {
            var snap = await googleSheets.ExportSnapshotAsync(ct);
            var now = DateTime.UtcNow;
            _memoryCache[CollectionNames.Sucursales] = (now, snap.Sucursales);
            _memoryCache[CollectionNames.Usuarios] = (now, snap.Usuarios);
            _memoryCache[CollectionNames.Grupos] = (now, snap.Grupos);
            _memoryCache[CollectionNames.Alumnos] = (now, snap.Alumnos);
            _memoryCache[CollectionNames.Inscripciones] = (now, snap.Inscripciones);
            _memoryCache[CollectionNames.Pagos] = (now, snap.Pagos);
            _memoryCache[CollectionNames.Asistencias] = (now, snap.Asistencias);

            await indexedDb.ImportSnapshotAsync(snap, ct);
            Console.WriteLine($"[GymPilates][Store] Planilla cargada en {sw.ElapsedMilliseconds}ms: {snap.Sucursales.Count} sucursales, {snap.Usuarios.Count} usuarios, {snap.Grupos.Count} grupos, {snap.Alumnos.Count} alumnos, {snap.Pagos.Count} pagos.");
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[GymPilates][Store][WARN] No se pudo cargar planilla inicial ({ex.Message}). Usando respaldo local IndexedDB.");
        }
    }

    public async Task<List<T>> GetAllAsync<T>(string collectionName, CancellationToken ct = default)
    {
        var store = await ResolveStoreAsync();
        if (ReferenceEquals(store, googleSheets))
        {
            if (_memoryCache.TryGetValue(collectionName, out var entry) &&
                DateTime.UtcNow - entry.FetchedAtUtc < RemoteCacheTtl &&
                entry.Items is List<T> cachedList)
            {
                Console.WriteLine($"[GymPilates][Store] Cache HIT {collectionName} ({cachedList.Count} registros)");
                return [.. cachedList];
            }

            try
            {
                var remote = await googleSheets.GetAllAsync<T>(collectionName, ct);
                _memoryCache[collectionName] = (DateTime.UtcNow, remote);
                await indexedDb.SaveAllAsync(collectionName, remote, ct);
                return [.. remote];
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[GymPilates][Store][WARN] Error leyendo {collectionName} de Google Sheets ({ex.Message}). Usando respaldo local.");
                return await indexedDb.GetAllAsync<T>(collectionName, ct);
            }
        }

        return await indexedDb.GetAllAsync<T>(collectionName, ct);
    }

    public async Task SaveAllAsync<T>(string collectionName, IReadOnlyList<T> items, CancellationToken ct = default)
    {
        var listCopy = items.ToList();
        var store = await ResolveStoreAsync();
        if (ReferenceEquals(store, googleSheets))
        {
            Console.WriteLine($"[GymPilates][Store] Guardando {collectionName} ({listCopy.Count} registros) en Google Sheets...");
            await googleSheets.SaveAllAsync(collectionName, listCopy, ct);
            _memoryCache[collectionName] = (DateTime.UtcNow, listCopy);
        }

        await indexedDb.SaveAllAsync(collectionName, listCopy, ct);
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
        _memoryCache.Clear();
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
        _memoryCache.Clear();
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
            _memoryCache.Clear();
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
            _memoryCache.Clear();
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
