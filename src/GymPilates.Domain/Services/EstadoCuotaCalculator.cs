using GymPilates.Domain.Entities;
using GymPilates.Domain.Enums;

namespace GymPilates.Domain.Services;

public interface IEstadoCuotaCalculator
{
    DateOnly CalcularFechaVencimiento(DateOnly fechaPago, DateOnly? vencimientoActual = null);

    EstadoGrupoAlumno EvaluarGrupo(
        InscripcionGrupo inscripcion,
        Grupo grupo,
        IEnumerable<Pago> pagosDelAlumno,
        DateOnly fechaReferencia);

    EstadoAlumnoResultado EvaluarAlumno(
        Alumno alumno,
        IEnumerable<InscripcionGrupo> inscripcionesActivas,
        IEnumerable<Grupo> grupos,
        IEnumerable<Pago> pagosDelAlumno,
        DateOnly fechaReferencia);
}

public sealed record EstadoGrupoAlumno(
    string GrupoId,
    string NombreGrupo,
    string HorarioResumen,
    decimal PrecioMensual,
    string ColorHex,
    bool EstaAlDia,
    DateOnly? UltimoPago,
    DateOnly? FechaVencimiento,
    int DiasRestantes,
    int DiasVencido,
    string EstadoTexto);

public sealed record EstadoAlumnoResultado(
    EstadoAlumno Estado,
    string MensajePrincipal,
    string Detalle,
    IReadOnlyList<EstadoGrupoAlumno> GruposEvaluados,
    DateOnly? ProximoVencimiento);

public sealed class EstadoCuotaCalculator : IEstadoCuotaCalculator
{
    public const string MensajeHabilitado = "Alumno habilitado";
    public const string MensajeDenegado = "Acceso denegado — hablar con administración";

    public DateOnly CalcularFechaVencimiento(DateOnly fechaPago, DateOnly? vencimientoActual = null)
    {
        if (vencimientoActual.HasValue && fechaPago < vencimientoActual.Value)
        {
            return vencimientoActual.Value.AddMonths(1);
        }

        return fechaPago.AddMonths(1);
    }

    public EstadoGrupoAlumno EvaluarGrupo(
        InscripcionGrupo inscripcion,
        Grupo grupo,
        IEnumerable<Pago> pagosDelAlumno,
        DateOnly fechaReferencia)
    {
        var ultimoPago = pagosDelAlumno
            .Where(p => p.GrupoId == inscripcion.GrupoId)
            .OrderByDescending(p => p.FechaVencimiento)
            .ThenByDescending(p => p.FechaPago)
            .FirstOrDefault();

        if (ultimoPago is null)
        {
            return new EstadoGrupoAlumno(
                grupo.Id,
                grupo.Nombre,
                grupo.FormatearHorarioCompleto(),
                grupo.PrecioMensual,
                grupo.ColorHex,
                EstaAlDia: false,
                UltimoPago: null,
                FechaVencimiento: null,
                DiasRestantes: 0,
                DiasVencido: 0,
                EstadoTexto: "Sin pagos registrados");
        }

        var estaAlDia = fechaReferencia < ultimoPago.FechaVencimiento;
        if (estaAlDia)
        {
            var diasRestantes = ultimoPago.FechaVencimiento.DayNumber - fechaReferencia.DayNumber;
            return new EstadoGrupoAlumno(
                grupo.Id,
                grupo.Nombre,
                grupo.FormatearHorarioCompleto(),
                grupo.PrecioMensual,
                grupo.ColorHex,
                EstaAlDia: true,
                UltimoPago: ultimoPago.FechaPago,
                FechaVencimiento: ultimoPago.FechaVencimiento,
                DiasRestantes: diasRestantes,
                DiasVencido: 0,
                EstadoTexto: $"Al día · vence {ultimoPago.FechaVencimiento:dd/MM/yyyy}");
        }

        var diasVencido = fechaReferencia.DayNumber - ultimoPago.FechaVencimiento.DayNumber;
        var textoVencido = diasVencido == 0
            ? $"Vence hoy ({ultimoPago.FechaVencimiento:dd/MM/yyyy}) — debe abonar"
            : $"Vencida hace {diasVencido} día(s) ({ultimoPago.FechaVencimiento:dd/MM/yyyy})";

        return new EstadoGrupoAlumno(
            grupo.Id,
            grupo.Nombre,
            grupo.FormatearHorarioCompleto(),
            grupo.PrecioMensual,
            grupo.ColorHex,
            EstaAlDia: false,
            UltimoPago: ultimoPago.FechaPago,
            FechaVencimiento: ultimoPago.FechaVencimiento,
            DiasRestantes: 0,
            DiasVencido: diasVencido,
            EstadoTexto: textoVencido);
    }

    public EstadoAlumnoResultado EvaluarAlumno(
        Alumno alumno,
        IEnumerable<InscripcionGrupo> inscripcionesActivas,
        IEnumerable<Grupo> grupos,
        IEnumerable<Pago> pagosDelAlumno,
        DateOnly fechaReferencia)
    {
        var gruposPorId = grupos.ToDictionary(g => g.Id, StringComparer.Ordinal);
        var pagosLista = pagosDelAlumno.ToList();
        var evaluaciones = new List<EstadoGrupoAlumno>();

        foreach (var ins in inscripcionesActivas.Where(i => i.Activa && i.AlumnoId == alumno.Id))
        {
            if (gruposPorId.TryGetValue(ins.GrupoId, out var grupo))
            {
                evaluaciones.Add(EvaluarGrupo(ins, grupo, pagosLista, fechaReferencia));
            }
        }

        if (evaluaciones.Count == 0)
        {
            return new EstadoAlumnoResultado(
                EstadoAlumno.AccesoDenegado,
                MensajeDenegado,
                "El alumno no tiene grupos activos asignados.",
                evaluaciones,
                ProximoVencimiento: null);
        }

        var adeudados = evaluaciones.Where(e => !e.EstaAlDia).ToList();
        var proximoVencimiento = evaluaciones
            .Where(e => e.FechaVencimiento.HasValue)
            .Select(e => e.FechaVencimiento!.Value)
            .OrderBy(d => d)
            .Cast<DateOnly?>()
            .FirstOrDefault();

        if (adeudados.Count == 0)
        {
            return new EstadoAlumnoResultado(
                EstadoAlumno.Habilitado,
                MensajeHabilitado,
                $"Cuota al día en {evaluaciones.Count} grupo(s). Próximo vencimiento: {proximoVencimiento:dd/MM/yyyy}.",
                evaluaciones,
                proximoVencimiento);
        }

        var nombresAdeudados = string.Join(", ", adeudados.Select(a => a.NombreGrupo));
        return new EstadoAlumnoResultado(
            EstadoAlumno.AccesoDenegado,
            MensajeDenegado,
            $"Cuota pendiente/vencida en: {nombresAdeudados}.",
            evaluaciones,
            proximoVencimiento);
    }
}
