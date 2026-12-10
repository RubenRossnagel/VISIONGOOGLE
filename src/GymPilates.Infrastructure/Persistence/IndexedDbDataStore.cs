using System.Text.Json;
using GymPilates.Application.Abstractions.Persistence;
using GymPilates.Domain.Entities;
using Microsoft.JSInterop;

namespace GymPilates.Infrastructure.Persistence;

public sealed class IndexedDbDataStore(IJSRuntime jsRuntime) : IDataStore
{
    private static readonly JsonSerializerOptions JsonOpts = new(JsonSerializerDefaults.Web);

    public string ProviderName => "IndexedDB Local";

    public async Task<List<T>> GetAllAsync<T>(string collectionName, CancellationToken ct = default)
    {
        var json = await jsRuntime.InvokeAsync<string?>("gymDb.getCollection", ct, collectionName);
        if (string.IsNullOrWhiteSpace(json))
            return [];

        return JsonSerializer.Deserialize<List<T>>(json, JsonOpts) ?? [];
    }

    public async Task SaveAllAsync<T>(string collectionName, IReadOnlyList<T> items, CancellationToken ct = default)
    {
        var json = JsonSerializer.Serialize(items, JsonOpts);
        await jsRuntime.InvokeVoidAsync("gymDb.saveCollection", ct, collectionName, json);
    }

    public async Task<GymDatabaseSnapshot> ExportSnapshotAsync(CancellationToken ct = default)
    {
        return new GymDatabaseSnapshot
        {
            Sucursales = await GetAllAsync<Sucursal>(CollectionNames.Sucursales, ct),
            Usuarios = await GetAllAsync<Usuario>(CollectionNames.Usuarios, ct),
            Grupos = await GetAllAsync<Grupo>(CollectionNames.Grupos, ct),
            Alumnos = await GetAllAsync<Alumno>(CollectionNames.Alumnos, ct),
            Inscripciones = await GetAllAsync<InscripcionGrupo>(CollectionNames.Inscripciones, ct),
            Pagos = await GetAllAsync<Pago>(CollectionNames.Pagos, ct),
            Asistencias = await GetAllAsync<Asistencia>(CollectionNames.Asistencias, ct),
            ExportadoUtc = DateTime.UtcNow
        };
    }

    public async Task ImportSnapshotAsync(GymDatabaseSnapshot snapshot, CancellationToken ct = default)
    {
        await SaveAllAsync(CollectionNames.Sucursales, snapshot.Sucursales, ct);
        await SaveAllAsync(CollectionNames.Usuarios, snapshot.Usuarios, ct);
        await SaveAllAsync(CollectionNames.Grupos, snapshot.Grupos, ct);
        await SaveAllAsync(CollectionNames.Alumnos, snapshot.Alumnos, ct);
        await SaveAllAsync(CollectionNames.Inscripciones, snapshot.Inscripciones, ct);
        await SaveAllAsync(CollectionNames.Pagos, snapshot.Pagos, ct);
        await SaveAllAsync(CollectionNames.Asistencias, snapshot.Asistencias, ct);
    }

    public Task<(bool Ok, string Message)> PingAsync(CancellationToken ct = default) =>
        Task.FromResult((true, "Base local IndexedDB lista y operativa."));
}
