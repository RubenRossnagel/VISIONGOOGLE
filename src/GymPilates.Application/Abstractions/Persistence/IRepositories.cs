using GymPilates.Domain.Entities;

namespace GymPilates.Application.Abstractions.Persistence;

public interface ISucursalRepository
{
    Task<List<Sucursal>> GetAllAsync();
    Task<Sucursal?> GetByIdAsync(string id);
    Task UpsertAsync(Sucursal sucursal);
    Task DeleteAsync(string id);
}

public interface IUsuarioRepository
{
    Task<List<Usuario>> GetAllAsync();
    Task<Usuario?> GetByUsernameAsync(string username);
    Task<Usuario?> GetByIdAsync(string id);
    Task UpsertAsync(Usuario usuario);
    Task DeleteAsync(string id);
}

public interface IGrupoRepository
{
    Task<List<Grupo>> GetAllAsync(string? sucursalId = null);
    Task<Grupo?> GetByIdAsync(string id);
    Task UpsertAsync(Grupo grupo);
    Task DeleteAsync(string id);
}

public interface IAlumnoRepository
{
    Task<List<Alumno>> GetAllAsync(string? sucursalId = null);
    Task<Alumno?> GetByIdAsync(string id);
    Task<Alumno?> GetByDniAsync(string dni);
    Task UpsertAsync(Alumno alumno);
    Task DeleteAsync(string id);
}

public interface IInscripcionRepository
{
    Task<List<InscripcionGrupo>> GetAllAsync();
    Task<List<InscripcionGrupo>> GetByAlumnoIdAsync(string alumnoId);
    Task ReplaceForAlumnoAsync(string alumnoId, IReadOnlyList<InscripcionGrupo> inscripciones);
}

public interface IPagoRepository
{
    Task<List<Pago>> GetAllAsync(string? sucursalId = null);
    Task<List<Pago>> GetByAlumnoIdAsync(string alumnoId);
    Task AddAsync(Pago pago);
    Task AddRangeAsync(IEnumerable<Pago> pagos);
    Task DeleteAsync(string id);
}

public interface IAsistenciaRepository
{
    Task<List<Asistencia>> GetAllAsync(string? sucursalId = null);
    Task<List<Asistencia>> GetByAlumnoIdAsync(string alumnoId);
    Task AddAsync(Asistencia asistencia);
}
