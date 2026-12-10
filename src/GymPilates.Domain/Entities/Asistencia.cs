namespace GymPilates.Domain.Entities;

public class Asistencia
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N");
    public string AlumnoId { get; set; } = string.Empty;
    public string? GrupoId { get; set; }
    public string SucursalId { get; set; } = string.Empty;
    public DateTime FechaHoraLocal { get; set; } = DateTime.Now;
    public bool AccesoPermitido { get; set; }
    public string Observacion { get; set; } = string.Empty;
}
