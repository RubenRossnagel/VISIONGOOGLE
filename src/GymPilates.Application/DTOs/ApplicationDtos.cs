using GymPilates.Domain.Entities;
using GymPilates.Domain.Enums;
using GymPilates.Domain.Services;

namespace GymPilates.Application.DTOs;

public sealed record ResultadoOperacion(bool Exito, string Mensaje)
{
    public static ResultadoOperacion Ok(string mensaje = "Operación realizada con éxito.") => new(true, mensaje);
    public static ResultadoOperacion Fail(string mensaje) => new(false, mensaje);
}

public sealed record ResultadoOperacion<T>(bool Exito, string Mensaje, T? Data = default)
{
    public static ResultadoOperacion<T> Ok(T data, string mensaje = "Operación realizada con éxito.") => new(true, mensaje, data);
    public static ResultadoOperacion<T> Fail(string mensaje) => new(false, mensaje, default);
}

public sealed class FichaAlumnoDto
{
    public required Alumno Alumno { get; init; }
    public string SucursalNombre { get; init; } = string.Empty;
    public required EstadoAlumnoResultado EstadoCuota { get; init; }
    public List<InscripcionGrupo> InscripcionesActivas { get; init; } = [];
    public List<PagoHistorialItemDto> HistorialPagos { get; init; } = [];
    public List<Asistencia> HistorialAsistencias { get; init; } = [];
}

public sealed class PagoHistorialItemDto
{
    public required Pago Pago { get; init; }
    public string NombreGrupo { get; init; } = string.Empty;
    public string NombreSucursal { get; init; } = string.Empty;
}

public sealed class RegistroAlumnoRequest
{
    public string Dni { get; set; } = string.Empty;
    public string Nombre { get; set; } = string.Empty;
    public string Apellido { get; set; } = string.Empty;
    public EstadoAprobacionAlumno EstadoAprobacionInicial { get; set; } = EstadoAprobacionAlumno.Aprobado;
    public string Telefono { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string SucursalId { get; set; } = string.Empty;
    public string Observaciones { get; set; } = string.Empty;
    public List<string> GrupoIds { get; set; } = [];
    public bool RegistrarPagoInicial { get; set; } = true;
    public DateOnly FechaPagoInicial { get; set; } = DateOnly.FromDateTime(DateTime.Today);
    public MetodoPago MetodoPagoInicial { get; set; } = MetodoPago.Efectivo;
}

public sealed class RegistrarPagoRequest
{
    public string AlumnoId { get; set; } = string.Empty;
    public List<PagoGrupoItemRequest> Grupos { get; set; } = [];
    public DateOnly FechaPago { get; set; } = DateOnly.FromDateTime(DateTime.Today);
    public MetodoPago Metodo { get; set; } = MetodoPago.Efectivo;
    public string Observaciones { get; set; } = string.Empty;
}

public sealed class PagoGrupoItemRequest
{
    public string GrupoId { get; set; } = string.Empty;
    public decimal Monto { get; set; }
}

public sealed class FiltroInformeRequest
{
    public int Anio { get; set; } = DateTime.Today.Year;
    public int Mes { get; set; } = DateTime.Today.Month;
    public string? SucursalId { get; set; }
    public string? GrupoId { get; set; }
}

public sealed class ResumenInformeMensualDto
{
    public int Anio { get; init; }
    public int Mes { get; init; }
    public string SucursalLabel { get; init; } = "Todas las sucursales";
    public string GrupoLabel { get; init; } = "Todos los grupos";
    public int TotalAlumnosActivos { get; init; }
    public int CantidadPagaronEnMes { get; init; }
    public int CantidadFaltaPagar { get; init; }
    public int CantidadHabilitadosHoy { get; init; }
    public int CantidadAccesoDenegadoHoy { get; init; }
    public decimal RecaudacionTotalMes { get; init; }
    public int TotalAsistenciasMes { get; init; }
    public int AsistenciasPermitidasMes { get; init; }
    public int AsistenciasDenegadasMes { get; init; }
    public List<ItemAlumnoEstadoMensualDto> AlumnosQuePagaron { get; init; } = [];
    public List<ItemAlumnoEstadoMensualDto> AlumnosPendientes { get; init; } = [];
    public List<EstadisticaGrupoDto> PorGrupo { get; init; } = [];
    public List<EstadisticaAsistenciaDiaDto> AsistenciasPorDia { get; init; } = [];
    public List<EstadisticaAsistenciaAlumnoDto> AsistenciasPorAlumno { get; init; } = [];
}

public sealed class ItemAlumnoEstadoMensualDto
{
    public string AlumnoId { get; init; } = string.Empty;
    public string Dni { get; init; } = string.Empty;
    public string NombreCompleto { get; init; } = string.Empty;
    public string Telefono { get; init; } = string.Empty;
    public string SucursalNombre { get; init; } = string.Empty;
    public string GruposTexto { get; init; } = string.Empty;
    public decimal MontoPagadoMes { get; init; }
    public decimal MontoAdeudadoEstimado { get; init; }
    public DateOnly? UltimoPago { get; init; }
    public DateOnly? ProximoVencimiento { get; init; }
    public bool HabilitadoHoy { get; init; }
    public string DetalleEstado { get; init; } = string.Empty;
}

public sealed class EstadisticaGrupoDto
{
    public string GrupoId { get; init; } = string.Empty;
    public string NombreGrupo { get; init; } = string.Empty;
    public string SucursalNombre { get; init; } = string.Empty;
    public int AlumnosInscriptos { get; init; }
    public int PagosEnMes { get; init; }
    public decimal RecaudacionMes { get; init; }
}

public sealed class EstadisticaAsistenciaDiaDto
{
    public DateOnly Fecha { get; init; }
    public int CantidadPermitidas { get; init; }
    public int CantidadDenegadas { get; init; }
}

public sealed class EstadisticaAsistenciaAlumnoDto
{
    public string AlumnoId { get; init; } = string.Empty;
    public string Dni { get; init; } = string.Empty;
    public string NombreCompleto { get; init; } = string.Empty;
    public string SucursalNombre { get; init; } = string.Empty;
    public int TotalAsistencias { get; init; }
    public int AccesosDenegados { get; init; }
    public DateTime? UltimaAsistencia { get; init; }
}
