using GymPilates.Application.Abstractions.Persistence;
using GymPilates.Domain.Entities;

namespace GymPilates.Infrastructure.Persistence;

public sealed class SucursalRepository(IDataStore store) : ISucursalRepository
{
    public Task<List<Sucursal>> GetAllAsync() => store.GetAllAsync<Sucursal>(CollectionNames.Sucursales);

    public async Task<Sucursal?> GetByIdAsync(string id) =>
        (await GetAllAsync()).FirstOrDefault(s => s.Id == id);

    public async Task UpsertAsync(Sucursal sucursal)
    {
        var list = await GetAllAsync();
        list.RemoveAll(s => s.Id == sucursal.Id);
        list.Add(sucursal);
        await store.SaveAllAsync(CollectionNames.Sucursales, list);
    }

    public async Task DeleteAsync(string id)
    {
        var list = await GetAllAsync();
        list.RemoveAll(s => s.Id == id);
        await store.SaveAllAsync(CollectionNames.Sucursales, list);
    }
}

public sealed class UsuarioRepository(IDataStore store) : IUsuarioRepository
{
    public Task<List<Usuario>> GetAllAsync() => store.GetAllAsync<Usuario>(CollectionNames.Usuarios);

    public async Task<Usuario?> GetByUsernameAsync(string username) =>
        (await GetAllAsync()).FirstOrDefault(u => u.NombreUsuario.Equals(username.Trim(), StringComparison.OrdinalIgnoreCase));

    public async Task<Usuario?> GetByIdAsync(string id) =>
        (await GetAllAsync()).FirstOrDefault(u => u.Id == id);

    public async Task UpsertAsync(Usuario usuario)
    {
        var list = await GetAllAsync();
        list.RemoveAll(u => u.Id == usuario.Id);
        list.Add(usuario);
        await store.SaveAllAsync(CollectionNames.Usuarios, list);
    }

    public async Task DeleteAsync(string id)
    {
        var list = await GetAllAsync();
        list.RemoveAll(u => u.Id == id);
        await store.SaveAllAsync(CollectionNames.Usuarios, list);
    }
}

public sealed class GrupoRepository(IDataStore store) : IGrupoRepository
{
    public async Task<List<Grupo>> GetAllAsync(string? sucursalId = null)
    {
        var all = await store.GetAllAsync<Grupo>(CollectionNames.Grupos);
        return string.IsNullOrWhiteSpace(sucursalId)
            ? all
            : all.Where(g => g.SucursalId == sucursalId).ToList();
    }

    public async Task<Grupo?> GetByIdAsync(string id) =>
        (await store.GetAllAsync<Grupo>(CollectionNames.Grupos)).FirstOrDefault(g => g.Id == id);

    public async Task UpsertAsync(Grupo grupo)
    {
        var list = await store.GetAllAsync<Grupo>(CollectionNames.Grupos);
        list.RemoveAll(g => g.Id == grupo.Id);
        list.Add(grupo);
        await store.SaveAllAsync(CollectionNames.Grupos, list);
    }

    public async Task DeleteAsync(string id)
    {
        var list = await store.GetAllAsync<Grupo>(CollectionNames.Grupos);
        list.RemoveAll(g => g.Id == id);
        await store.SaveAllAsync(CollectionNames.Grupos, list);
    }
}

public sealed class AlumnoRepository(IDataStore store) : IAlumnoRepository
{
    public async Task<List<Alumno>> GetAllAsync(string? sucursalId = null)
    {
        var all = await store.GetAllAsync<Alumno>(CollectionNames.Alumnos);
        return string.IsNullOrWhiteSpace(sucursalId)
            ? all
            : all.Where(a => a.SucursalId == sucursalId).ToList();
    }

    public async Task<Alumno?> GetByIdAsync(string id) =>
        (await store.GetAllAsync<Alumno>(CollectionNames.Alumnos)).FirstOrDefault(a => a.Id == id);

    public async Task<Alumno?> GetByDniAsync(string dni)
    {
        var norm = Alumno.NormalizarDni(dni);
        return (await store.GetAllAsync<Alumno>(CollectionNames.Alumnos))
            .FirstOrDefault(a => Alumno.NormalizarDni(a.Dni) == norm);
    }

    public async Task UpsertAsync(Alumno alumno)
    {
        var list = await store.GetAllAsync<Alumno>(CollectionNames.Alumnos);
        list.RemoveAll(a => a.Id == alumno.Id);
        list.Add(alumno);
        await store.SaveAllAsync(CollectionNames.Alumnos, list);
    }

    public async Task DeleteAsync(string id)
    {
        var list = await store.GetAllAsync<Alumno>(CollectionNames.Alumnos);
        list.RemoveAll(a => a.Id == id);
        await store.SaveAllAsync(CollectionNames.Alumnos, list);
    }
}

public sealed class InscripcionRepository(IDataStore store) : IInscripcionRepository
{
    public Task<List<InscripcionGrupo>> GetAllAsync() =>
        store.GetAllAsync<InscripcionGrupo>(CollectionNames.Inscripciones);

    public async Task<List<InscripcionGrupo>> GetByAlumnoIdAsync(string alumnoId) =>
        (await GetAllAsync()).Where(i => i.AlumnoId == alumnoId).ToList();

    public async Task ReplaceForAlumnoAsync(string alumnoId, IReadOnlyList<InscripcionGrupo> inscripciones)
    {
        var all = await GetAllAsync();
        all.RemoveAll(i => i.AlumnoId == alumnoId);
        all.AddRange(inscripciones);
        await store.SaveAllAsync(CollectionNames.Inscripciones, all);
    }
}

public sealed class PagoRepository(IDataStore store) : IPagoRepository
{
    public async Task<List<Pago>> GetAllAsync(string? sucursalId = null)
    {
        var all = await store.GetAllAsync<Pago>(CollectionNames.Pagos);
        return string.IsNullOrWhiteSpace(sucursalId)
            ? all
            : all.Where(p => p.SucursalId == sucursalId).ToList();
    }

    public async Task<List<Pago>> GetByAlumnoIdAsync(string alumnoId) =>
        (await store.GetAllAsync<Pago>(CollectionNames.Pagos)).Where(p => p.AlumnoId == alumnoId).ToList();

    public async Task AddAsync(Pago pago)
    {
        var all = await store.GetAllAsync<Pago>(CollectionNames.Pagos);
        all.Add(pago);
        await store.SaveAllAsync(CollectionNames.Pagos, all);
    }

    public async Task AddRangeAsync(IEnumerable<Pago> pagos)
    {
        var all = await store.GetAllAsync<Pago>(CollectionNames.Pagos);
        all.AddRange(pagos);
        await store.SaveAllAsync(CollectionNames.Pagos, all);
    }

    public async Task DeleteAsync(string id)
    {
        var all = await store.GetAllAsync<Pago>(CollectionNames.Pagos);
        all.RemoveAll(p => p.Id == id);
        await store.SaveAllAsync(CollectionNames.Pagos, all);
    }
}

public sealed class AsistenciaRepository(IDataStore store) : IAsistenciaRepository
{
    public async Task<List<Asistencia>> GetAllAsync(string? sucursalId = null)
    {
        var all = await store.GetAllAsync<Asistencia>(CollectionNames.Asistencias);
        return string.IsNullOrWhiteSpace(sucursalId)
            ? all
            : all.Where(a => a.SucursalId == sucursalId).ToList();
    }

    public async Task<List<Asistencia>> GetByAlumnoIdAsync(string alumnoId) =>
        (await store.GetAllAsync<Asistencia>(CollectionNames.Asistencias)).Where(a => a.AlumnoId == alumnoId).ToList();

    public async Task AddAsync(Asistencia asistencia)
    {
        var all = await store.GetAllAsync<Asistencia>(CollectionNames.Asistencias);
        all.Add(asistencia);
        await store.SaveAllAsync(CollectionNames.Asistencias, all);
    }
}
