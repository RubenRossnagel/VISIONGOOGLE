using GymPilates.Domain.Enums;

namespace GymPilates.Domain.Entities;

public class Grupo
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N");
    public string SucursalId { get; set; } = string.Empty;
    public string Nombre { get; set; } = string.Empty;
    public string Descripcion { get; set; } = string.Empty;
    public decimal PrecioMensual { get; set; }
    public List<DiaSemana> Dias { get; set; } = [];
    public string HoraInicio { get; set; } = "19:00";
    public string HoraFin { get; set; } = "21:00";
    public int? CupoMaximo { get; set; }
    public string ColorHex { get; set; } = "#2D6A4F";
    public bool Activo { get; set; } = true;
    public DateTime FechaCreacionUtc { get; set; } = DateTime.UtcNow;

    public string FormatearDias()
    {
        if (Dias.Count == 0)
            return "Sin días asignados";

        return string.Join(", ", Dias.Distinct().OrderBy(d => (int)d).Select(d => d.ToNombreCorto()));
    }

    public string FormatearHorarioCompleto() => $"{FormatearDias()} · {HoraInicio} a {HoraFin} hs";
}
