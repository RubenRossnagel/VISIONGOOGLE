using GymPilates.Application.DTOs;
using GymPilates.Domain.Entities;

namespace GymPilates.Application.Abstractions.Services;

public interface IPasswordHasher
{
    string GenerateSalt();
    Task<string> HashAsync(string password, string salt);
    Task<bool> VerifyAsync(string password, string salt, string expectedHash);
}

public interface IAuthService
{
    Usuario? UsuarioActual { get; }
    bool EstaAutenticado { get; }
    bool EsAdmin { get; }
    string? SucursalActivaId { get; }
    event Action? OnAuthChanged;

    Task InitializeAsync();
    Task<ResultadoOperacion<Usuario>> LoginAsync(string nombreUsuario, string password);
    Task LogoutAsync();
    void SetSucursalActiva(string? sucursalId);
}

public interface IChartInteropService
{
    Task RenderDoughnutAsync(string canvasId, string[] labels, double[] values, string[] colors);
    Task RenderBarAsync(string canvasId, string[] labels, double[] values, string datasetLabel, string colorHex);
    Task RenderLineAsync(string canvasId, string[] labels, double[] values, string datasetLabel, string colorHex);
    Task<string?> CaptureChartImageAsync(string canvasId);
    Task DestroyChartAsync(string canvasId);
}

public interface IPdfExportService
{
    Task ExportInformeMensualAsync(
        ResumenInformeMensualDto informe,
        string nombreGimnasio,
        string? chartPagosBase64 = null,
        string? chartGruposBase64 = null);

    Task ExportInformeAsistenciasAsync(
        ResumenInformeMensualDto informe,
        string nombreGimnasio,
        string? chartAsistenciasBase64 = null);

    Task ExportFichaAlumnoAsync(
        FichaAlumnoDto ficha,
        string nombreGimnasio,
        string mensajePie);
}

public interface IWhatsAppShareService
{
    Task ShareTextAsync(string mensaje, string? telefono = null);
    string BuildInformeMensualMessage(ResumenInformeMensualDto informe, string nombreGimnasio);
    string BuildRecordatorioAlumnoMessage(FichaAlumnoDto ficha, string nombreGimnasio);
    string BuildComprobantePagoMessage(Alumno alumno, Pago pago, string nombreGrupo, string nombreGimnasio);
}
