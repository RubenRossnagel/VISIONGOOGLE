using System.Globalization;
using GymPilates.Application.Abstractions.Services;
using GymPilates.Application.DTOs;
using GymPilates.Domain.Enums;
using Microsoft.JSInterop;

namespace GymPilates.Infrastructure.Export;

public sealed class JsPdfExportService(IJSRuntime jsRuntime) : IPdfExportService
{
    private static readonly CultureInfo EsAr = new("es-AR");

    public async Task ExportInformeMensualAsync(
        ResumenInformeMensualDto informe,
        string nombreGimnasio,
        string? chartPagosBase64 = null,
        string? chartGruposBase64 = null)
    {
        var mesNombre = new DateTime(informe.Anio, informe.Mes, 1).ToString("MMMM yyyy", EsAr);
        var payload = new
        {
            titulo = $"{nombreGimnasio} - Informe Mensual de Pagos",
            subtitulo = $"Período: {CultureInfo.CurrentCulture.TextInfo.ToTitleCase(mesNombre)} · {informe.SucursalLabel} · {informe.GrupoLabel}",
            generado = DateTime.Now.ToString("dd/MM/yyyy HH:mm"),
            kpis = new object[]
            {
                new { label = "Alumnos Activos", value = informe.TotalAlumnosActivos.ToString() },
                new { label = "Pagaron en el Mes", value = informe.CantidadPagaronEnMes.ToString() },
                new { label = "Falta Pagar", value = informe.CantidadFaltaPagar.ToString() },
                new { label = "Recaudación", value = informe.RecaudacionTotalMes.ToString("C0", EsAr) }
            },
            chart1 = chartPagosBase64,
            chart2 = chartGruposBase64,
            pagaron = informe.AlumnosQuePagaron.Select(a => new[]
            {
                a.Dni,
                a.NombreCompleto,
                a.GruposTexto,
                a.MontoPagadoMes.ToString("C0", EsAr),
                a.ProximoVencimiento?.ToString("dd/MM/yyyy") ?? "-"
            }).ToArray(),
            pendientes = informe.AlumnosPendientes.Select(a => new[]
            {
                a.Dni,
                a.NombreCompleto,
                a.GruposTexto,
                a.MontoAdeudadoEstimado.ToString("C0", EsAr),
                a.DetalleEstado
            }).ToArray(),
            fileName = $"informe-pagos-{informe.Anio}-{informe.Mes:00}.pdf"
        };

        await jsRuntime.InvokeVoidAsync("gymPdf.exportInformeMensual", payload);
    }

    public async Task ExportInformeAsistenciasAsync(
        ResumenInformeMensualDto informe,
        string nombreGimnasio,
        string? chartAsistenciasBase64 = null)
    {
        var mesNombre = new DateTime(informe.Anio, informe.Mes, 1).ToString("MMMM yyyy", EsAr);
        var payload = new
        {
            titulo = $"{nombreGimnasio} - Informe de Asistencias",
            subtitulo = $"Período: {CultureInfo.CurrentCulture.TextInfo.ToTitleCase(mesNombre)} · {informe.SucursalLabel} · {informe.GrupoLabel}",
            generado = DateTime.Now.ToString("dd/MM/yyyy HH:mm"),
            kpis = new object[]
            {
                new { label = "Total Registros", value = informe.TotalAsistenciasMes.ToString() },
                new { label = "Ingresos Habilitados", value = informe.AsistenciasPermitidasMes.ToString() },
                new { label = "Accesos Denegados", value = informe.AsistenciasDenegadasMes.ToString() }
            },
            chart1 = chartAsistenciasBase64,
            filas = informe.AsistenciasPorAlumno.Select(a => new[]
            {
                a.Dni,
                a.NombreCompleto,
                a.SucursalNombre,
                a.TotalAsistencias.ToString(),
                a.AccesosDenegados.ToString(),
                a.UltimaAsistencia?.ToString("dd/MM/yyyy HH:mm") ?? "-"
            }).ToArray(),
            fileName = $"informe-asistencias-{informe.Anio}-{informe.Mes:00}.pdf"
        };

        await jsRuntime.InvokeVoidAsync("gymPdf.exportInformeAsistencias", payload);
    }

    public async Task ExportFichaAlumnoAsync(FichaAlumnoDto ficha, string nombreGimnasio, string mensajePie)
    {
        var payload = new
        {
            titulo = $"{nombreGimnasio} - Ficha e Historial del Alumno",
            subtitulo = $"Sucursal: {ficha.SucursalNombre} · Emitido: {DateTime.Now:dd/MM/yyyy HH:mm}",
            alumno = new
            {
                nombre = ficha.Alumno.NombreCompleto,
                dni = ficha.Alumno.Dni,
                telefono = string.IsNullOrWhiteSpace(ficha.Alumno.Telefono) ? "-" : ficha.Alumno.Telefono,
                estado = ficha.EstadoCuota.MensajePrincipal,
                detalle = ficha.EstadoCuota.Detalle,
                habilitado = ficha.EstadoCuota.Estado == EstadoAlumno.Habilitado
            },
            grupos = ficha.EstadoCuota.GruposEvaluados.Select(g => new[]
            {
                g.NombreGrupo,
                g.HorarioResumen,
                g.PrecioMensual.ToString("C0", EsAr),
                g.EstadoTexto
            }).ToArray(),
            pagos = ficha.HistorialPagos.Take(25).Select(p => new[]
            {
                p.Pago.FechaPago.ToString("dd/MM/yyyy"),
                p.NombreGrupo,
                p.Pago.Monto.ToString("C0", EsAr),
                p.Pago.FechaVencimiento.ToString("dd/MM/yyyy"),
                p.Pago.Metodo.ToDisplay()
            }).ToArray(),
            pie = mensajePie,
            fileName = $"ficha-alumno-{ficha.Alumno.Dni}.pdf"
        };

        await jsRuntime.InvokeVoidAsync("gymPdf.exportFichaAlumno", payload);
    }
}
