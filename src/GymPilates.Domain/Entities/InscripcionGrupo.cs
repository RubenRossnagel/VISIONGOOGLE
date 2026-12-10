namespace GymPilates.Domain.Entities;

public class InscripcionGrupo
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N");
    public string AlumnoId { get; set; } = string.Empty;
    public string GrupoId { get; set; } = string.Empty;
    public string SucursalId { get; set; } = string.Empty;
    public DateOnly FechaInscripcion { get; set; } = DateOnly.FromDateTime(DateTime.Today);
    public bool Activa { get; set; } = true;
}
