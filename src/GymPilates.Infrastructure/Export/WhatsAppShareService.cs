using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using GymPilates.Application.Abstractions.Services;
using GymPilates.Application.DTOs;
using GymPilates.Domain.Entities;
using GymPilates.Domain.Enums;
using Microsoft.JSInterop;

namespace GymPilates.Infrastructure.Export;

public sealed class WhatsAppShareService(IJSRuntime jsRuntime) : IWhatsAppShareService
{
    private static readonly CultureInfo EsAr = new("es-AR");

    public async Task ShareTextAsync(string mensaje, string? telefono = null)
    {
        var cleanPhone = string.IsNullOrWhiteSpace(telefono)
            ? string.Empty
            : Regex.Replace(telefono, @"[^\d]", string.Empty);

        var encoded = Uri.EscapeDataString(mensaje);
        var url = string.IsNullOrWhiteSpace(cleanPhone)
            ? $"https://wa.me/?text={encoded}"
            : $"https://wa.me/{cleanPhone}?text={encoded}";

        await jsRuntime.InvokeVoidAsync("gymStorage.openExternal", url);
    }

    public string BuildInformeMensualMessage(ResumenInformeMensualDto informe, string nombreGimnasio)
    {
        var mesNombre = new DateTime(informe.Anio, informe.Mes, 1).ToString("MMMM yyyy", EsAr);
        var sb = new StringBuilder();
        sb.AppendLine($"*{nombreGimnasio}*");
        sb.AppendLine($"Informe Mensual: *{mesNombre}*");
        sb.AppendLine($"Sucursal: {informe.SucursalLabel}");
        if (informe.GrupoLabel != "Todos los grupos")
            sb.AppendLine($"Grupo: {informe.GrupoLabel}");
        sb.AppendLine("--------------------------");
        sb.AppendLine($"Alumnos activos: *{informe.TotalAlumnosActivos}*");
        sb.AppendLine($"Pagaron en el mes: *{informe.CantidadPagaronEnMes}*");
        sb.AppendLine($"Falta pagar: *{informe.CantidadFaltaPagar}*");
        sb.AppendLine($"Recaudación total: *{informe.RecaudacionTotalMes.ToString("C0", EsAr)}*");
        sb.AppendLine($"Asistencias registradas: *{informe.AsistenciasPermitidasMes}* habilitadas / *{informe.AsistenciasDenegadasMes}* denegadas");

        if (informe.AlumnosPendientes.Count > 0)
        {
            sb.AppendLine();
            sb.AppendLine("*Pendientes de pago:*");
            foreach (var p in informe.AlumnosPendientes.Take(15))
            {
                sb.AppendLine($"- {p.NombreCompleto} (DNI {p.Dni}) · {p.GruposTexto}");
            }
            if (informe.AlumnosPendientes.Count > 15)
                sb.AppendLine($"... y {informe.AlumnosPendientes.Count - 15} alumno(s) más.");
        }

        return sb.ToString();
    }

    public string BuildRecordatorioAlumnoMessage(FichaAlumnoDto ficha, string nombreGimnasio)
    {
        var sb = new StringBuilder();
        sb.AppendLine($"Hola *{ficha.Alumno.Nombre}*! Te escribimos de *{nombreGimnasio}* ({ficha.SucursalNombre}).");
        sb.AppendLine($"Estado actual de tu cuota: *{ficha.EstadoCuota.MensajePrincipal}*.");
        foreach (var g in ficha.EstadoCuota.GruposEvaluados)
        {
            sb.AppendLine($"- {g.NombreGrupo} ({g.HorarioResumen}): {g.EstadoTexto}");
        }
        sb.AppendLine("Cualquier consulta, acercate a administración. Muchas gracias!");
        return sb.ToString();
    }

    public string BuildComprobantePagoMessage(Alumno alumno, Pago pago, string nombreGrupo, string nombreGimnasio)
    {
        var sb = new StringBuilder();
        sb.AppendLine($"*{nombreGimnasio} - Comprobante de Pago*");
        sb.AppendLine($"Alumno: {alumno.NombreCompleto} (DNI {alumno.Dni})");
        sb.AppendLine($"Plan / Grupo: {nombreGrupo}");
        sb.AppendLine($"Monto abonado: *{pago.Monto.ToString("C0", EsAr)}* ({pago.Metodo.ToDisplay()})");
        sb.AppendLine($"Fecha de pago: {pago.FechaPago:dd/MM/yyyy}");
        sb.AppendLine($"Próximo vencimiento: *{pago.FechaVencimiento:dd/MM/yyyy}*");
        sb.AppendLine("Estado: *Alumno habilitado*. Muchas gracias!");
        return sb.ToString();
    }
}
