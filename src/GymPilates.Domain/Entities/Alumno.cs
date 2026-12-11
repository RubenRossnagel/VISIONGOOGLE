using System.Text.RegularExpressions;
using GymPilates.Domain.Enums;

namespace GymPilates.Domain.Entities;

public class Alumno
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N");
    public string Dni { get; set; } = string.Empty;
    public string Nombre { get; set; } = string.Empty;
    public string Apellido { get; set; } = string.Empty;
    public string Telefono { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string SucursalId { get; set; } = string.Empty;
    public string Observaciones { get; set; } = string.Empty;
    public bool Activo { get; set; } = true;
    public EstadoAprobacionAlumno EstadoAprobacion { get; set; } = EstadoAprobacionAlumno.Aprobado;
    public DateTime FechaAltaUtc { get; set; } = DateTime.UtcNow;

    public string NombreCompleto => $"{Nombre.Trim()} {Apellido.Trim()}".Trim();

    public static string NormalizarDni(string? dni)
    {
        if (string.IsNullOrWhiteSpace(dni))
            return string.Empty;

        return Regex.Replace(dni.Trim(), @"[^\d]", string.Empty);
    }
}
