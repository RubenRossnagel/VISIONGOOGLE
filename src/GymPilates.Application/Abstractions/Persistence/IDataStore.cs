using GymPilates.Domain.Entities;

namespace GymPilates.Application.Abstractions.Persistence;

public static class CollectionNames
{
    public const string Sucursales = "Sucursales";
    public const string Usuarios = "Usuarios";
    public const string Grupos = "Grupos";
    public const string Alumnos = "Alumnos";
    public const string Inscripciones = "Inscripciones";
    public const string Pagos = "Pagos";
    public const string Asistencias = "Asistencias";
}

/// <summary>
/// Abstracción principal de almacenamiento (Principio de Inversión de Dependencias).
/// Permite intercambiar IndexedDB local por Google Sheets (Drive) o un backend REST sin alterar la lógica de negocio.
/// </summary>
public interface IDataStore
{
    string ProviderName { get; }
    Task<List<T>> GetAllAsync<T>(string collectionName, CancellationToken ct = default);
    Task SaveAllAsync<T>(string collectionName, IReadOnlyList<T> items, CancellationToken ct = default);
    Task<GymDatabaseSnapshot> ExportSnapshotAsync(CancellationToken ct = default);
    Task ImportSnapshotAsync(GymDatabaseSnapshot snapshot, CancellationToken ct = default);
    Task<(bool Ok, string Message)> PingAsync(CancellationToken ct = default);
}

public interface IConfiguracionRepository
{
    Task<ConfiguracionSistema> GetAsync();
    Task SaveAsync(ConfiguracionSistema config);
}

public interface IDataStoreManager
{
    string ActiveProviderName { get; }
    Task WarmupAsync(CancellationToken ct = default);
    Task<ConfiguracionSistema> GetConfigAsync();
    Task SaveConfigAsync(ConfiguracionSistema config);
    Task<(bool Ok, string Message)> TestGoogleSheetsConnectionAsync(string webAppUrl, string apiToken);
    Task<(bool Ok, string Message)> SyncLocalToGoogleSheetsAsync();
    Task<(bool Ok, string Message)> PullGoogleSheetsToLocalAsync();
    Task<GymDatabaseSnapshot> ExportBackupAsync();
    Task ImportBackupAsync(GymDatabaseSnapshot snapshot);
}
