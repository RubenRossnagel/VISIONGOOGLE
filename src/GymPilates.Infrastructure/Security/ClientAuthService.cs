using GymPilates.Application.Abstractions.Persistence;
using GymPilates.Application.Abstractions.Services;
using GymPilates.Application.DTOs;
using GymPilates.Application.UseCases;
using GymPilates.Domain.Entities;
using GymPilates.Domain.Enums;
using Microsoft.JSInterop;

namespace GymPilates.Infrastructure.Security;

public sealed class ClientAuthService(
    IUsuarioRepository usuarioRepo,
    IPasswordHasher passwordHasher,
    SeedDataService seedDataService,
    IJSRuntime jsRuntime) : IAuthService
{
    private const string SessionKey = "gym_pilates_session_user_id";
    private bool _initialized;

    public Usuario? UsuarioActual { get; private set; }
    public bool EstaAutenticado => UsuarioActual is not null;
    public bool EsAdmin => UsuarioActual?.Rol == RolUsuario.Admin;
    public string? SucursalActivaId { get; private set; }

    public event Action? OnAuthChanged;

    public async Task InitializeAsync()
    {
        if (_initialized) return;

        Console.WriteLine("[GymPilates][Auth] Inicializando autenticación y datos base...");
        await seedDataService.EnsureSeededAsync();

        try
        {
            var userId = await jsRuntime.InvokeAsync<string?>("gymStorage.getSession", SessionKey);
            if (!string.IsNullOrWhiteSpace(userId))
            {
                var user = await usuarioRepo.GetByIdAsync(userId);
                if (user is not null && user.Activo)
                {
                    UsuarioActual = user;
                    SucursalActivaId = user.Rol == RolUsuario.Admin
                        ? null
                        : user.SucursalIds.FirstOrDefault();
                    Console.WriteLine($"[GymPilates][Auth] Sesión restaurada: {user.NombreUsuario} ({user.Rol})");
                }
            }
            else
            {
                Console.WriteLine("[GymPilates][Auth] Sin sesión previa. Redirigiendo a login.");
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[GymPilates][Auth][WARN] Error leyendo sesión: {ex.Message}");
        }

        _initialized = true;
        OnAuthChanged?.Invoke();
    }

    public async Task<ResultadoOperacion<Usuario>> LoginAsync(string nombreUsuario, string password)
    {
        Console.WriteLine($"[GymPilates][Auth] Intento de login para usuario '{nombreUsuario}'...");
        await seedDataService.EnsureSeededAsync();

        var user = await usuarioRepo.GetByUsernameAsync(nombreUsuario);
        if (user is null)
        {
            Console.WriteLine($"[GymPilates][Auth][WARN] Usuario '{nombreUsuario}' no encontrado.");
            return ResultadoOperacion<Usuario>.Fail("Usuario o contraseña incorrectos.");
        }

        if (!user.Activo)
            return ResultadoOperacion<Usuario>.Fail("Este usuario se encuentra deshabilitado.");

        var valido = await passwordHasher.VerifyAsync(password, user.Salt, user.PasswordHash);
        if (!valido)
        {
            Console.WriteLine($"[GymPilates][Auth][WARN] Contraseña inválida para '{nombreUsuario}'.");
            return ResultadoOperacion<Usuario>.Fail("Usuario o contraseña incorrectos.");
        }

        UsuarioActual = user;
        SucursalActivaId = user.Rol == RolUsuario.Admin
            ? null
            : user.SucursalIds.FirstOrDefault();

        await jsRuntime.InvokeVoidAsync("gymStorage.setSession", SessionKey, user.Id);
        Console.WriteLine($"[GymPilates][Auth] Login exitoso: {user.NombreUsuario} ({user.Rol})");
        OnAuthChanged?.Invoke();
        return ResultadoOperacion<Usuario>.Ok(user, $"Bienvenido/a, {user.NombreCompleto}.");
    }

    public async Task LogoutAsync()
    {
        UsuarioActual = null;
        SucursalActivaId = null;
        await jsRuntime.InvokeVoidAsync("gymStorage.removeSession", SessionKey);
        OnAuthChanged?.Invoke();
    }

    public void SetSucursalActiva(string? sucursalId)
    {
        if (UsuarioActual is null) return;

        if (UsuarioActual.Rol != RolUsuario.Admin &&
            !string.IsNullOrWhiteSpace(sucursalId) &&
            UsuarioActual.SucursalIds.Count > 0 &&
            !UsuarioActual.SucursalIds.Contains(sucursalId))
        {
            return;
        }

        SucursalActivaId = string.IsNullOrWhiteSpace(sucursalId) ? null : sucursalId;
        OnAuthChanged?.Invoke();
    }
}
