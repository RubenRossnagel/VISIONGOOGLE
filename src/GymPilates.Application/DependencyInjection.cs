using GymPilates.Application.UseCases;
using GymPilates.Domain.Services;
using Microsoft.Extensions.DependencyInjection;

namespace GymPilates.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplicationServices(this IServiceCollection services)
    {
        services.AddScoped<IEstadoCuotaCalculator, EstadoCuotaCalculator>();
        services.AddScoped<SeedDataService>();
        services.AddScoped<RegistroPagoService>();
        services.AddScoped<AtencionRapidaDniService>();
        services.AddScoped<ControlAccesoService>();
        services.AddScoped<GestionUsuariosService>();
        services.AddScoped<DashboardEstadisticasService>();
        return services;
    }
}
