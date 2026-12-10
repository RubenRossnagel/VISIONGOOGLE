using GymPilates.Application.Abstractions.Persistence;
using GymPilates.Application.DTOs;
using GymPilates.Domain.Entities;
using GymPilates.Domain.Enums;
using GymPilates.Domain.Services;

namespace GymPilates.Application.UseCases;

public sealed class DashboardEstadisticasService(
    IAlumnoRepository alumnoRepo,
    IGrupoRepository grupoRepo,
    IInscripcionRepository inscripcionRepo,
    IPagoRepository pagoRepo,
    IAsistenciaRepository asistenciaRepo,
    ISucursalRepository sucursalRepo,
    IEstadoCuotaCalculator cuotaCalculator)
{
    public async Task<ResumenInformeMensualDto> GenerarInformeMensualAsync(FiltroInformeRequest filtro)
    {
        var hoy = DateOnly.FromDateTime(DateTime.Today);
        var inicioMes = new DateOnly(filtro.Anio, filtro.Mes, 1);
        var finMes = inicioMes.AddMonths(1).AddDays(-1);

        var sucursales = (await sucursalRepo.GetAllAsync()).ToDictionary(s => s.Id, s => s.Nombre, StringComparer.Ordinal);
        var todosGrupos = await grupoRepo.GetAllAsync(filtro.SucursalId);
        var gruposPorId = todosGrupos.ToDictionary(g => g.Id, StringComparer.Ordinal);

        var todosAlumnos = (await alumnoRepo.GetAllAsync(filtro.SucursalId))
            .Where(a => a.Activo)
            .ToList();

        var todasInscripciones = (await inscripcionRepo.GetAllAsync())
            .Where(i => i.Activa)
            .ToList();

        if (!string.IsNullOrWhiteSpace(filtro.GrupoId))
        {
            var alumnosEnGrupo = todasInscripciones
                .Where(i => i.GrupoId == filtro.GrupoId)
                .Select(i => i.AlumnoId)
                .ToHashSet(StringComparer.Ordinal);

            todosAlumnos = todosAlumnos.Where(a => alumnosEnGrupo.Contains(a.Id)).ToList();
        }

        var todosPagos = await pagoRepo.GetAllAsync(filtro.SucursalId);
        var pagosDelMes = todosPagos
            .Where(p => p.FechaPago >= inicioMes && p.FechaPago <= finMes)
            .Where(p => string.IsNullOrWhiteSpace(filtro.GrupoId) || p.GrupoId == filtro.GrupoId)
            .ToList();

        var todasAsistencias = (await asistenciaRepo.GetAllAsync(filtro.SucursalId))
            .Where(a =>
            {
                var d = DateOnly.FromDateTime(a.FechaHoraLocal);
                return d >= inicioMes && d <= finMes;
            })
            .Where(a => string.IsNullOrWhiteSpace(filtro.GrupoId) || a.GrupoId == filtro.GrupoId)
            .ToList();

        var alumnosQuePagaron = new List<ItemAlumnoEstadoMensualDto>();
        var alumnosPendientes = new List<ItemAlumnoEstadoMensualDto>();
        int habilitadosHoy = 0;
        int denegadosHoy = 0;

        foreach (var alumno in todosAlumnos.OrderBy(a => a.Apellido).ThenBy(a => a.Nombre))
        {
            var insAlumno = todasInscripciones
                .Where(i => i.AlumnoId == alumno.Id && (string.IsNullOrWhiteSpace(filtro.GrupoId) || i.GrupoId == filtro.GrupoId))
                .ToList();

            var pagosAlumnoTodos = todosPagos.Where(p => p.AlumnoId == alumno.Id).ToList();
            var pagosAlumnoMes = pagosDelMes.Where(p => p.AlumnoId == alumno.Id).ToList();

            var estadoHoy = cuotaCalculator.EvaluarAlumno(alumno, insAlumno, todosGrupos, pagosAlumnoTodos, hoy);
            var estaHabilitadoHoy = estadoHoy.Estado == EstadoAlumno.Habilitado;
            if (estaHabilitadoHoy) habilitadosHoy++;
            else denegadosHoy++;

            var nombresGrupos = insAlumno
                .Where(i => gruposPorId.ContainsKey(i.GrupoId))
                .Select(i => gruposPorId[i.GrupoId].Nombre)
                .ToList();

            var montoAdeudado = estadoHoy.GruposEvaluados
                .Where(g => !g.EstaAlDia)
                .Sum(g => g.PrecioMensual);

            var item = new ItemAlumnoEstadoMensualDto
            {
                AlumnoId = alumno.Id,
                Dni = alumno.Dni,
                NombreCompleto = alumno.NombreCompleto,
                Telefono = alumno.Telefono,
                SucursalNombre = sucursales.GetValueOrDefault(alumno.SucursalId, "-"),
                GruposTexto = nombresGrupos.Count > 0 ? string.Join(", ", nombresGrupos) : "Sin grupos",
                MontoPagadoMes = pagosAlumnoMes.Sum(p => p.Monto),
                MontoAdeudadoEstimado = montoAdeudado,
                UltimoPago = pagosAlumnoTodos.OrderByDescending(p => p.FechaPago).FirstOrDefault()?.FechaPago,
                ProximoVencimiento = estadoHoy.ProximoVencimiento,
                HabilitadoHoy = estaHabilitadoHoy,
                DetalleEstado = estadoHoy.Detalle
            };

            // Consideramos que pagó en el mes si registró al menos un pago en el período consultado
            // O si su cuota cubría el mes completo (vigente más allá del fin de mes).
            var pagoEnElMes = pagosAlumnoMes.Count > 0;
            if (pagoEnElMes)
                alumnosQuePagaron.Add(item);
            else
                alumnosPendientes.Add(item);
        }

        var porGrupo = todosGrupos
            .Where(g => string.IsNullOrWhiteSpace(filtro.GrupoId) || g.Id == filtro.GrupoId)
            .Select(g =>
            {
                var inscriptos = todasInscripciones.Count(i => i.GrupoId == g.Id);
                var pagosG = pagosDelMes.Where(p => p.GrupoId == g.Id).ToList();
                return new EstadisticaGrupoDto
                {
                    GrupoId = g.Id,
                    NombreGrupo = g.Nombre,
                    SucursalNombre = sucursales.GetValueOrDefault(g.SucursalId, "-"),
                    AlumnosInscriptos = inscriptos,
                    PagosEnMes = pagosG.Count,
                    RecaudacionMes = pagosG.Sum(p => p.Monto)
                };
            })
            .OrderByDescending(x => x.RecaudacionMes)
            .ToList();

        var asistenciasPorDia = todasAsistencias
            .GroupBy(a => DateOnly.FromDateTime(a.FechaHoraLocal))
            .OrderBy(g => g.Key)
            .Select(g => new EstadisticaAsistenciaDiaDto
            {
                Fecha = g.Key,
                CantidadPermitidas = g.Count(x => x.AccesoPermitido),
                CantidadDenegadas = g.Count(x => !x.AccesoPermitido)
            })
            .ToList();

        var alumnosPorId = todosAlumnos.ToDictionary(a => a.Id, StringComparer.Ordinal);
        var asistenciasPorAlumno = todasAsistencias
            .GroupBy(a => a.AlumnoId)
            .Select(g =>
            {
                alumnosPorId.TryGetValue(g.Key, out var alu);
                return new EstadisticaAsistenciaAlumnoDto
                {
                    AlumnoId = g.Key,
                    Dni = alu?.Dni ?? "-",
                    NombreCompleto = alu?.NombreCompleto ?? "Alumno eliminado",
                    SucursalNombre = alu is not null ? sucursales.GetValueOrDefault(alu.SucursalId, "-") : "-",
                    TotalAsistencias = g.Count(x => x.AccesoPermitido),
                    AccesosDenegados = g.Count(x => !x.AccesoPermitido),
                    UltimaAsistencia = g.Max(x => x.FechaHoraLocal)
                };
            })
            .OrderByDescending(x => x.TotalAsistencias)
            .ToList();

        var sucursalLabel = string.IsNullOrWhiteSpace(filtro.SucursalId)
            ? "Todas las sucursales"
            : sucursales.GetValueOrDefault(filtro.SucursalId, "Sucursal");

        var grupoLabel = string.IsNullOrWhiteSpace(filtro.GrupoId)
            ? "Todos los grupos"
            : (gruposPorId.TryGetValue(filtro.GrupoId, out var grp) ? grp.Nombre : "Grupo");

        return new ResumenInformeMensualDto
        {
            Anio = filtro.Anio,
            Mes = filtro.Mes,
            SucursalLabel = sucursalLabel,
            GrupoLabel = grupoLabel,
            TotalAlumnosActivos = todosAlumnos.Count,
            CantidadPagaronEnMes = alumnosQuePagaron.Count,
            CantidadFaltaPagar = alumnosPendientes.Count,
            CantidadHabilitadosHoy = habilitadosHoy,
            CantidadAccesoDenegadoHoy = denegadosHoy,
            RecaudacionTotalMes = pagosDelMes.Sum(p => p.Monto),
            TotalAsistenciasMes = todasAsistencias.Count,
            AsistenciasPermitidasMes = todasAsistencias.Count(a => a.AccesoPermitido),
            AsistenciasDenegadasMes = todasAsistencias.Count(a => !a.AccesoPermitido),
            AlumnosQuePagaron = alumnosQuePagaron,
            AlumnosPendientes = alumnosPendientes,
            PorGrupo = porGrupo,
            AsistenciasPorDia = asistenciasPorDia,
            AsistenciasPorAlumno = asistenciasPorAlumno
        };
    }
}
