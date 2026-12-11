using GymPilates.Application.Abstractions.Persistence;
using GymPilates.Application.DTOs;
using GymPilates.Domain.Entities;
using GymPilates.Domain.Enums;
using GymPilates.Domain.Services;

namespace GymPilates.Application.UseCases;

public sealed class AtencionRapidaDniService(
    IAlumnoRepository alumnoRepo,
    IGrupoRepository grupoRepo,
    IInscripcionRepository inscripcionRepo,
    IPagoRepository pagoRepo,
    IAsistenciaRepository asistenciaRepo,
    ISucursalRepository sucursalRepo,
    IEstadoCuotaCalculator cuotaCalculator,
    RegistroPagoService registroPagoService)
{
    public async Task<FichaAlumnoDto?> BuscarFichaPorDniAsync(string dni, DateOnly? fechaReferencia = null)
    {
        var normalizado = Alumno.NormalizarDni(dni);
        if (string.IsNullOrWhiteSpace(normalizado))
            return null;

        var alumno = await alumnoRepo.GetByDniAsync(normalizado);
        if (alumno is null)
            return null;

        return await ConstruirFichaAsync(alumno, fechaReferencia ?? DateOnly.FromDateTime(DateTime.Today));
    }

    public async Task<FichaAlumnoDto?> ObtenerFichaPorIdAsync(string alumnoId, DateOnly? fechaReferencia = null)
    {
        var alumno = await alumnoRepo.GetByIdAsync(alumnoId);
        if (alumno is null)
            return null;

        return await ConstruirFichaAsync(alumno, fechaReferencia ?? DateOnly.FromDateTime(DateTime.Today));
    }

    public async Task<ResultadoOperacion<FichaAlumnoDto>> RegistrarAlumnoAsync(RegistroAlumnoRequest request)
    {
        var dni = Alumno.NormalizarDni(request.Dni);
        if (dni.Length < 6)
            return ResultadoOperacion<FichaAlumnoDto>.Fail("Ingresá un DNI válido (al menos 6 dígitos).");

        if (string.IsNullOrWhiteSpace(request.Nombre) || string.IsNullOrWhiteSpace(request.Apellido))
            return ResultadoOperacion<FichaAlumnoDto>.Fail("Nombre y Apellido son obligatorios.");

        var existente = await alumnoRepo.GetByDniAsync(dni);
        if (existente is not null)
            return ResultadoOperacion<FichaAlumnoDto>.Fail($"Ya existe un alumno registrado con el DNI {dni} ({existente.NombreCompleto}).");

        if (string.IsNullOrWhiteSpace(request.SucursalId))
        {
            var sucursales = await sucursalRepo.GetAllAsync();
            request.SucursalId = sucursales.FirstOrDefault()?.Id ?? string.Empty;
        }

        var alumno = new Alumno
        {
            Dni = dni,
            Nombre = request.Nombre.Trim(),
            Apellido = request.Apellido.Trim(),
            Telefono = request.Telefono.Trim(),
            Email = request.Email.Trim(),
            SucursalId = request.SucursalId,
            Observaciones = request.Observaciones.Trim(),
            Activo = request.EstadoAprobacionInicial != EstadoAprobacionAlumno.Rechazado,
            EstadoAprobacion = request.EstadoAprobacionInicial,
            FechaAltaUtc = DateTime.UtcNow
        };

        await alumnoRepo.UpsertAsync(alumno);

        var todosGrupos = (await grupoRepo.GetAllAsync()).ToDictionary(g => g.Id, StringComparer.Ordinal);
        var inscripciones = request.GrupoIds
            .Distinct()
            .Where(todosGrupos.ContainsKey)
            .Select(gid => new InscripcionGrupo
            {
                AlumnoId = alumno.Id,
                GrupoId = gid,
                SucursalId = todosGrupos[gid].SucursalId,
                FechaInscripcion = DateOnly.FromDateTime(DateTime.Today),
                Activa = true
            })
            .ToList();

        await inscripcionRepo.ReplaceForAlumnoAsync(alumno.Id, inscripciones);

        if (request.RegistrarPagoInicial && inscripciones.Count > 0)
        {
            var pagoReq = new RegistrarPagoRequest
            {
                AlumnoId = alumno.Id,
                FechaPago = request.FechaPagoInicial,
                Metodo = request.MetodoPagoInicial,
                Observaciones = "Pago inicial de inscripción",
                Grupos = inscripciones
                    .Select(i => new PagoGrupoItemRequest
                    {
                        GrupoId = i.GrupoId,
                        Monto = todosGrupos[i.GrupoId].PrecioMensual
                    })
                    .Where(x => x.Monto > 0)
                    .ToList()
            };

            if (pagoReq.Grupos.Count > 0)
            {
                await registroPagoService.RegistrarPagosAsync(pagoReq);
            }
        }

        var ficha = await ConstruirFichaAsync(alumno, DateOnly.FromDateTime(DateTime.Today));
        return ResultadoOperacion<FichaAlumnoDto>.Ok(ficha, $"Alumno {alumno.NombreCompleto} registrado correctamente.");
    }

    public async Task<ResultadoOperacion<FichaAlumnoDto>> ActualizarAlumnoYGruposAsync(
        Alumno alumnoEditado,
        IReadOnlyList<string> grupoIds)
    {
        var dni = Alumno.NormalizarDni(alumnoEditado.Dni);
        if (dni.Length < 6)
            return ResultadoOperacion<FichaAlumnoDto>.Fail("Ingresá un DNI válido.");

        if (string.IsNullOrWhiteSpace(alumnoEditado.Nombre) || string.IsNullOrWhiteSpace(alumnoEditado.Apellido))
            return ResultadoOperacion<FichaAlumnoDto>.Fail("Nombre y Apellido son obligatorios.");

        var duplicado = await alumnoRepo.GetByDniAsync(dni);
        if (duplicado is not null && duplicado.Id != alumnoEditado.Id)
            return ResultadoOperacion<FichaAlumnoDto>.Fail($"El DNI {dni} pertenece a otro alumno ({duplicado.NombreCompleto}).");

        alumnoEditado.Dni = dni;
        alumnoEditado.Nombre = alumnoEditado.Nombre.Trim();
        alumnoEditado.Apellido = alumnoEditado.Apellido.Trim();
        alumnoEditado.Telefono = alumnoEditado.Telefono.Trim();
        alumnoEditado.Email = alumnoEditado.Email.Trim();
        alumnoEditado.Observaciones = alumnoEditado.Observaciones.Trim();

        await alumnoRepo.UpsertAsync(alumnoEditado);

        var todosGrupos = (await grupoRepo.GetAllAsync()).ToDictionary(g => g.Id, StringComparer.Ordinal);
        var previas = (await inscripcionRepo.GetByAlumnoIdAsync(alumnoEditado.Id))
            .ToDictionary(i => i.GrupoId, StringComparer.Ordinal);

        var nuevas = grupoIds
            .Distinct()
            .Where(todosGrupos.ContainsKey)
            .Select(gid =>
            {
                if (previas.TryGetValue(gid, out var existe))
                {
                    existe.Activa = true;
                    return existe;
                }

                return new InscripcionGrupo
                {
                    AlumnoId = alumnoEditado.Id,
                    GrupoId = gid,
                    SucursalId = todosGrupos[gid].SucursalId,
                    FechaInscripcion = DateOnly.FromDateTime(DateTime.Today),
                    Activa = true
                };
            })
            .ToList();

        await inscripcionRepo.ReplaceForAlumnoAsync(alumnoEditado.Id, nuevas);

        var ficha = await ConstruirFichaAsync(alumnoEditado, DateOnly.FromDateTime(DateTime.Today));
        return ResultadoOperacion<FichaAlumnoDto>.Ok(ficha, "Datos y grupos actualizados.");
    }

    public async Task<List<FichaAlumnoDto>> ListarFichasAsync(string? sucursalId = null, DateOnly? fechaReferencia = null)
    {
        var hoy = fechaReferencia ?? DateOnly.FromDateTime(DateTime.Today);
        var alumnos = await alumnoRepo.GetAllAsync(sucursalId);
        var grupos = await grupoRepo.GetAllAsync();
        var inscripciones = await inscripcionRepo.GetAllAsync();
        var pagos = await pagoRepo.GetAllAsync();
        var asistencias = await asistenciaRepo.GetAllAsync();
        var sucursales = (await sucursalRepo.GetAllAsync()).ToDictionary(s => s.Id, s => s.Nombre, StringComparer.Ordinal);
        var gruposPorId = grupos.ToDictionary(g => g.Id, StringComparer.Ordinal);

        var resultado = new List<FichaAlumnoDto>(alumnos.Count);
        foreach (var alumno in alumnos.OrderBy(a => a.Apellido).ThenBy(a => a.Nombre))
        {
            var insAlumno = inscripciones.Where(i => i.AlumnoId == alumno.Id && i.Activa).ToList();
            var pagosAlumno = pagos.Where(p => p.AlumnoId == alumno.Id).OrderByDescending(p => p.FechaPago).ThenByDescending(p => p.FechaRegistroUtc).ToList();
            var asisAlumno = asistencias.Where(a => a.AlumnoId == alumno.Id).OrderByDescending(a => a.FechaHoraLocal).ToList();

            var estado = cuotaCalculator.EvaluarAlumno(alumno, insAlumno, grupos, pagosAlumno, hoy);

            resultado.Add(new FichaAlumnoDto
            {
                Alumno = alumno,
                SucursalNombre = sucursales.GetValueOrDefault(alumno.SucursalId, "Sin sucursal"),
                EstadoCuota = estado,
                InscripcionesActivas = insAlumno,
                HistorialPagos = pagosAlumno.Select(p => new PagoHistorialItemDto
                {
                    Pago = p,
                    NombreGrupo = gruposPorId.TryGetValue(p.GrupoId, out var g) ? g.Nombre : "Grupo eliminado",
                    NombreSucursal = sucursales.GetValueOrDefault(p.SucursalId, "-")
                }).ToList(),
                HistorialAsistencias = asisAlumno
            });
        }

        return resultado;
    }

    private async Task<FichaAlumnoDto> ConstruirFichaAsync(Alumno alumno, DateOnly fechaReferencia)
    {
        var grupos = await grupoRepo.GetAllAsync();
        var inscripciones = (await inscripcionRepo.GetByAlumnoIdAsync(alumno.Id)).Where(i => i.Activa).ToList();
        var pagos = (await pagoRepo.GetByAlumnoIdAsync(alumno.Id))
            .OrderByDescending(p => p.FechaPago)
            .ThenByDescending(p => p.FechaRegistroUtc)
            .ToList();
        var asistencias = (await asistenciaRepo.GetByAlumnoIdAsync(alumno.Id))
            .OrderByDescending(a => a.FechaHoraLocal)
            .ToList();
        var sucursales = (await sucursalRepo.GetAllAsync()).ToDictionary(s => s.Id, s => s.Nombre, StringComparer.Ordinal);
        var gruposPorId = grupos.ToDictionary(g => g.Id, StringComparer.Ordinal);

        var estado = cuotaCalculator.EvaluarAlumno(alumno, inscripciones, grupos, pagos, fechaReferencia);

        return new FichaAlumnoDto
        {
            Alumno = alumno,
            SucursalNombre = sucursales.GetValueOrDefault(alumno.SucursalId, "Sin sucursal"),
            EstadoCuota = estado,
            InscripcionesActivas = inscripciones,
            HistorialPagos = pagos.Select(p => new PagoHistorialItemDto
            {
                Pago = p,
                NombreGrupo = gruposPorId.TryGetValue(p.GrupoId, out var g) ? g.Nombre : "Grupo eliminado",
                NombreSucursal = sucursales.GetValueOrDefault(p.SucursalId, "-")
            }).ToList(),
            HistorialAsistencias = asistencias
        };
    }
}
