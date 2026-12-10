using GymPilates.Application.Abstractions.Persistence;
using GymPilates.Application.DTOs;
using GymPilates.Domain.Entities;
using GymPilates.Domain.Enums;

namespace GymPilates.Application.UseCases;

public sealed class ControlAccesoService(
    AtencionRapidaDniService atencionService,
    IAsistenciaRepository asistenciaRepo)
{
    public async Task<ResultadoOperacion<FichaAlumnoDto>> ValidarIngresoPorDniAsync(
        string dni,
        string? sucursalId = null,
        bool registrarAsistencia = true)
    {
        var normalizado = Alumno.NormalizarDni(dni);
        if (normalizado.Length < 6)
            return ResultadoOperacion<FichaAlumnoDto>.Fail("Ingresá tu número de DNI sin puntos.");

        var ficha = await atencionService.BuscarFichaPorDniAsync(normalizado);
        if (ficha is null)
            return ResultadoOperacion<FichaAlumnoDto>.Fail($"No encontramos un alumno registrado con DNI {normalizado}. Consultá en recepción.");

        if (!ficha.Alumno.Activo)
            return ResultadoOperacion<FichaAlumnoDto>.Fail("El perfil del alumno se encuentra inactivo. Hablar con administración.");

        var habilitado = ficha.EstadoCuota.Estado == EstadoAlumno.Habilitado;

        if (registrarAsistencia)
        {
            var hoy = DateTime.Today;
            var yaIngresoHoy = ficha.HistorialAsistencias.Any(a =>
                a.FechaHoraLocal.Date == hoy &&
                a.AccesoPermitido == habilitado &&
                (DateTime.Now - a.FechaHoraLocal).TotalMinutes < 30);

            if (!yaIngresoHoy)
            {
                var asistencia = new Asistencia
                {
                    AlumnoId = ficha.Alumno.Id,
                    GrupoId = ficha.InscripcionesActivas.FirstOrDefault()?.GrupoId,
                    SucursalId = string.IsNullOrWhiteSpace(sucursalId) ? ficha.Alumno.SucursalId : sucursalId,
                    FechaHoraLocal = DateTime.Now,
                    AccesoPermitido = habilitado,
                    Observacion = habilitado ? "Ingreso habilitado por DNI" : "Acceso denegado por cuota vencida"
                };

                await asistenciaRepo.AddAsync(asistencia);
                ficha.HistorialAsistencias.Insert(0, asistencia);
            }
        }

        return ResultadoOperacion<FichaAlumnoDto>.Ok(ficha, ficha.EstadoCuota.MensajePrincipal);
    }
}
