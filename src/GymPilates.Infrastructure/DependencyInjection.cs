using GymPilates.Application.Abstractions.Persistence;
using GymPilates.Application.Abstractions.Services;
using GymPilates.Infrastructure.Export;
using GymPilates.Infrastructure.Persistence;
using GymPilates.Infrastructure.Security;
using Microsoft.Extensions.DependencyInjection;

namespace GymPilates.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructureServices(this IServiceCollection services)
    {
        services.AddScoped<IConfiguracionRepository, ConfiguracionLocalRepository>();
        services.AddScoped<IndexedDbDataStore>();
        services.AddScoped<GoogleSheetsDataStore>();
        services.AddScoped<DataStoreRouter>();
        services.AddScoped<IDataStore>(sp => sp.GetRequiredService<DataStoreRouter>());
        services.AddScoped<IDataStoreManager>(sp => sp.GetRequiredService<DataStoreRouter>());

        services.AddScoped<ISucursalRepository, SucursalRepository>();
        services.AddScoped<IUsuarioRepository, UsuarioRepository>();
        services.AddScoped<IGrupoRepository, GrupoRepository>();
        services.AddScoped<IAlumnoRepository, AlumnoRepository>();
        services.AddScoped<IInscripcionRepository, InscripcionRepository>();
        services.AddScoped<IPagoRepository, PagoRepository>();
        services.AddScoped<IAsistenciaRepository, AsistenciaRepository>();

        services.AddScoped<IPasswordHasher, Sha256PasswordHasher>();
        services.AddScoped<IAuthService, ClientAuthService>();
        services.AddScoped<IChartInteropService, ChartInteropService>();
        services.AddScoped<IPdfExportService, JsPdfExportService>();
        services.AddScoped<IWhatsAppShareService, WhatsAppShareService>();

        return services;
    }
}
