using GymPilates.Application.Abstractions.Persistence;
using GymPilates.Application.Abstractions.Services;
using GymPilates.Application.DTOs;
using GymPilates.Domain.Entities;
using GymPilates.Domain.Services;

namespace GymPilates.Application.UseCases;

public sealed class RegistroPagoService(
    IAlumnoRepository alumnoRepo,
    IGrupoRepository grupoRepo,
    IPagoRepository pagoRepo,
    IEstadoCuotaCalculator cuotaCalculator,
    IAuthService authService)
{
    public async Task<ResultadoOperacion<List<Pago>>> RegistrarPagosAsync(RegistrarPagoRequest request)
    {
        if (request.Grupos.Count == 0)
            return ResultadoOperacion<List<Pago>>.Fail("Seleccioná al menos un grupo para registrar el pago.");

        var alumno = await alumnoRepo.GetByIdAsync(request.AlumnoId);
        if (alumno is null)
            return ResultadoOperacion<List<Pago>>.Fail("No se encontró el alumno seleccionado.");

        var grupos = (await grupoRepo.GetAllAsync()).ToDictionary(g => g.Id, StringComparer.Ordinal);
        var pagosPrevios = await pagoRepo.GetByAlumnoIdAsync(alumno.Id);
        var registrados = new List<Pago>();
        var operador = authService.UsuarioActual?.NombreUsuario ?? "Sistema";

        foreach (var item in request.Grupos)
        {
            if (item.Monto <= 0)
                return ResultadoOperacion<List<Pago>>.Fail("El monto del pago debe ser mayor a cero.");

            if (!grupos.TryGetValue(item.GrupoId, out var grupo))
                return ResultadoOperacion<List<Pago>>.Fail("Uno de los grupos seleccionados ya no existe.");

            var ultimoVencimiento = pagosPrevios
                .Where(p => p.GrupoId == item.GrupoId)
                .Select(p => (DateOnly?)p.FechaVencimiento)
                .OrderByDescending(d => d)
                .FirstOrDefault();

            var nuevaFechaVencimiento = cuotaCalculator.CalcularFechaVencimiento(request.FechaPago, ultimoVencimiento);

            var pago = new Pago
            {
                AlumnoId = alumno.Id,
                GrupoId = grupo.Id,
                SucursalId = string.IsNullOrWhiteSpace(grupo.SucursalId) ? alumno.SucursalId : grupo.SucursalId,
                Monto = item.Monto,
                FechaPago = request.FechaPago,
                FechaVencimiento = nuevaFechaVencimiento,
                Metodo = request.Metodo,
                Observaciones = request.Observaciones.Trim(),
                RegistradoPorUsuario = operador,
                FechaRegistroUtc = DateTime.UtcNow
            };

            registrados.Add(pago);
            pagosPrevios.Add(pago);
        }

        await pagoRepo.AddRangeAsync(registrados);
        return ResultadoOperacion<List<Pago>>.Ok(
            registrados,
            $"Pago registrado correctamente ({registrados.Count} cuota/s). Próximo vencimiento: {registrados.Min(p => p.FechaVencimiento):dd/MM/yyyy}.");
    }

    public async Task<ResultadoOperacion> EliminarPagoAsync(string pagoId)
    {
        await pagoRepo.DeleteAsync(pagoId);
        return ResultadoOperacion.Ok("Pago eliminado del historial.");
    }
}
