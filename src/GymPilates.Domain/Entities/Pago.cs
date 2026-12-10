using GymPilates.Domain.Enums;

namespace GymPilates.Domain.Entities;

public class Pago
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N");
    public string AlumnoId { get; set; } = string.Empty;
    public string GrupoId { get; set; } = string.Empty;
    public string SucursalId { get; set; } = string.Empty;
    public decimal Monto { get; set; }
    public DateOnly FechaPago { get; set; } = DateOnly.FromDateTime(DateTime.Today);
    public DateOnly FechaVencimiento { get; set; }
    public MetodoPago Metodo { get; set; } = MetodoPago.Efectivo;
    public string Observaciones { get; set; } = string.Empty;
    public string RegistradoPorUsuario { get; set; } = string.Empty;
    public DateTime FechaRegistroUtc { get; set; } = DateTime.UtcNow;
}
