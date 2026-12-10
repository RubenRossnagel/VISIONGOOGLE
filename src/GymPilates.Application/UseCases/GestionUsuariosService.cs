using GymPilates.Application.Abstractions.Persistence;
using GymPilates.Application.Abstractions.Services;
using GymPilates.Application.DTOs;
using GymPilates.Domain.Entities;
using GymPilates.Domain.Enums;

namespace GymPilates.Application.UseCases;

public sealed class GestionUsuariosService(
    IUsuarioRepository usuarioRepo,
    ISucursalRepository sucursalRepo,
    IPasswordHasher passwordHasher,
    IAuthService authService)
{
    public async Task<ResultadoOperacion<Usuario>> CrearUsuarioAsync(
        string nombreUsuario,
        string nombreCompleto,
        string password,
        RolUsuario rol,
        List<string> sucursalIds)
    {
        if (!authService.EsAdmin)
            return ResultadoOperacion<Usuario>.Fail("Solo el usuario Admin puede gestionar usuarios administrativos.");

        var cleanUser = nombreUsuario.Trim();
        if (cleanUser.Length < 3)
            return ResultadoOperacion<Usuario>.Fail("El nombre de usuario debe tener al menos 3 caracteres.");

        if (string.Equals(cleanUser, Usuario.DefaultAdminUsername, StringComparison.OrdinalIgnoreCase))
            return ResultadoOperacion<Usuario>.Fail("El nombre de usuario 'Admin' está reservado por el sistema.");

        if (string.IsNullOrWhiteSpace(password) || password.Length < 4)
            return ResultadoOperacion<Usuario>.Fail("La contraseña debe tener al menos 4 caracteres.");

        var existente = await usuarioRepo.GetByUsernameAsync(cleanUser);
        if (existente is not null)
            return ResultadoOperacion<Usuario>.Fail($"Ya existe el usuario '{cleanUser}'.");

        var salt = passwordHasher.GenerateSalt();
        var hash = await passwordHasher.HashAsync(password, salt);

        var usuario = new Usuario
        {
            NombreUsuario = cleanUser,
            NombreCompleto = string.IsNullOrWhiteSpace(nombreCompleto) ? cleanUser : nombreCompleto.Trim(),
            Salt = salt,
            PasswordHash = hash,
            Rol = rol,
            SucursalIds = sucursalIds.Distinct().ToList(),
            Activo = true,
            EsSistemaProtegido = false,
            FechaCreacionUtc = DateTime.UtcNow
        };

        await usuarioRepo.UpsertAsync(usuario);
        return ResultadoOperacion<Usuario>.Ok(usuario, $"Usuario '{usuario.NombreUsuario}' creado correctamente.");
    }

    public async Task<ResultadoOperacion> ActualizarUsuarioAsync(
        string usuarioId,
        string nombreCompleto,
        RolUsuario rol,
        List<string> sucursalIds,
        bool activo,
        string? nuevaPassword = null)
    {
        if (!authService.EsAdmin)
            return ResultadoOperacion.Fail("Solo el usuario Admin puede modificar usuarios.");

        var usuario = await usuarioRepo.GetByIdAsync(usuarioId);
        if (usuario is null)
            return ResultadoOperacion.Fail("Usuario no encontrado.");

        if (usuario.EsAdminProtegido)
            return ResultadoOperacion.Fail("El usuario Admin del sistema está protegido y no se puede modificar.");

        usuario.NombreCompleto = string.IsNullOrWhiteSpace(nombreCompleto) ? usuario.NombreUsuario : nombreCompleto.Trim();
        usuario.Rol = rol;
        usuario.SucursalIds = sucursalIds.Distinct().ToList();
        usuario.Activo = activo;

        if (!string.IsNullOrWhiteSpace(nuevaPassword))
        {
            if (nuevaPassword.Length < 4)
                return ResultadoOperacion.Fail("La nueva contraseña debe tener al menos 4 caracteres.");

            var salt = passwordHasher.GenerateSalt();
            usuario.Salt = salt;
            usuario.PasswordHash = await passwordHasher.HashAsync(nuevaPassword, salt);
        }

        await usuarioRepo.UpsertAsync(usuario);
        return ResultadoOperacion.Ok($"Usuario '{usuario.NombreUsuario}' actualizado.");
    }

    public async Task<ResultadoOperacion> EliminarUsuarioAsync(string usuarioId)
    {
        if (!authService.EsAdmin)
            return ResultadoOperacion.Fail("Solo el usuario Admin puede eliminar usuarios.");

        var usuario = await usuarioRepo.GetByIdAsync(usuarioId);
        if (usuario is null)
            return ResultadoOperacion.Fail("Usuario no encontrado.");

        if (usuario.EsAdminProtegido)
            return ResultadoOperacion.Fail("El usuario Admin del sistema no se puede eliminar.");

        await usuarioRepo.DeleteAsync(usuarioId);
        return ResultadoOperacion.Ok($"Usuario '{usuario.NombreUsuario}' eliminado.");
    }

    public async Task<ResultadoOperacion<Sucursal>> GuardarSucursalAsync(Sucursal sucursal)
    {
        if (!authService.EsAdmin)
            return ResultadoOperacion<Sucursal>.Fail("Solo el usuario Admin puede gestionar sucursales.");

        if (string.IsNullOrWhiteSpace(sucursal.Nombre))
            return ResultadoOperacion<Sucursal>.Fail("El nombre de la sucursal es obligatorio.");

        sucursal.Nombre = sucursal.Nombre.Trim();
        sucursal.Direccion = sucursal.Direccion.Trim();
        sucursal.Telefono = sucursal.Telefono.Trim();

        await sucursalRepo.UpsertAsync(sucursal);
        return ResultadoOperacion<Sucursal>.Ok(sucursal, $"Sucursal '{sucursal.Nombre}' guardada.");
    }

    public async Task<ResultadoOperacion> EliminarSucursalAsync(string sucursalId)
    {
        if (!authService.EsAdmin)
            return ResultadoOperacion.Fail("Solo el usuario Admin puede eliminar sucursales.");

        var todas = await sucursalRepo.GetAllAsync();
        if (todas.Count <= 1)
            return ResultadoOperacion.Fail("Debe existir al menos una sucursal activa en el sistema.");

        await sucursalRepo.DeleteAsync(sucursalId);
        return ResultadoOperacion.Ok("Sucursal eliminada.");
    }
}
