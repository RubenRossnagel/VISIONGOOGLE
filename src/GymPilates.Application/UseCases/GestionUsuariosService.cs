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
    public async Task<List<Usuario>> ObtenerUsuariosVisiblesAsync()
    {
        var todos = await usuarioRepo.GetAllAsync();
        var esAdminSistema = authService.UsuarioActual?.EsAdminProtegido == true;

        // Admin ve a todos (incluido Ricardo); Ricardo y otros MASTER no ven a Admin
        return todos
            .Where(u => esAdminSistema || !u.EsAdminProtegido)
            .OrderByDescending(u => u.EsAdminProtegido)
            .ThenByDescending(u => u.Rol == RolUsuario.Admin)
            .ThenBy(u => u.NombreUsuario)
            .ToList();
    }

    public async Task<ResultadoOperacion<Usuario>> CrearUsuarioAsync(
        string nombreUsuario,
        string nombreCompleto,
        string password,
        RolUsuario rol,
        List<string> sucursalIds)
    {
        if (!authService.EsAdmin)
            return ResultadoOperacion<Usuario>.Fail("Solo los usuarios MASTER pueden gestionar usuarios administrativos.");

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
            return ResultadoOperacion.Fail("Solo los usuarios MASTER pueden modificar usuarios.");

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
            return ResultadoOperacion.Fail("Solo los usuarios MASTER pueden eliminar usuarios.");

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
        if (!authService.EstaAutenticado)
            return ResultadoOperacion<Sucursal>.Fail("Debés iniciar sesión para gestionar sucursales.");

        var existente = string.IsNullOrWhiteSpace(sucursal.Id)
            ? null
            : await sucursalRepo.GetByIdAsync(sucursal.Id);

        // Crear una nueva sucursal sigue siendo exclusivo de usuarios MASTER; editar una existente lo puede hacer cualquier usuario administrativo
        if (existente is null && !authService.EsAdmin)
            return ResultadoOperacion<Sucursal>.Fail("Solo los usuarios MASTER pueden crear nuevas sucursales.");

        if (string.IsNullOrWhiteSpace(sucursal.Nombre))
            return ResultadoOperacion<Sucursal>.Fail("El nombre de la sucursal es obligatorio.");

        sucursal.Nombre = sucursal.Nombre.Trim();
        sucursal.Direccion = sucursal.Direccion.Trim();
        sucursal.Telefono = sucursal.Telefono.Trim();
        sucursal.AliasPago = (sucursal.AliasPago ?? string.Empty).Trim();
        sucursal.CbuPago = (sucursal.CbuPago ?? string.Empty).Trim();
        sucursal.TitularPago = (sucursal.TitularPago ?? string.Empty).Trim();
        sucursal.WhatsappContacto = string.IsNullOrWhiteSpace(sucursal.WhatsappContacto)
            ? Sucursal.DefaultWhatsappContacto
            : sucursal.WhatsappContacto.Trim();
        sucursal.InstruccionesPago = string.IsNullOrWhiteSpace(sucursal.InstruccionesPago)
            ? "Escaneá el QR o transferí al Alias y luego informá tu pago por WhatsApp."
            : sucursal.InstruccionesPago.Trim();
        sucursal.DiasAnticipacionPago = Math.Clamp(sucursal.DiasAnticipacionPago, 0, 30);

        // Si un Operador (no Master) edita, conservar los días de anticipación definidos por Master
        if (existente is not null && !authService.EsAdmin)
        {
            sucursal.DiasAnticipacionPago = existente.DiasAnticipacionPago;
        }

        await sucursalRepo.UpsertAsync(sucursal);
        return ResultadoOperacion<Sucursal>.Ok(sucursal, $"Sucursal '{sucursal.Nombre}' guardada.");
    }

    public async Task<ResultadoOperacion> EliminarSucursalAsync(string sucursalId)
    {
        if (!authService.EsAdmin)
            return ResultadoOperacion.Fail("Solo los usuarios MASTER pueden eliminar sucursales.");

        var todas = await sucursalRepo.GetAllAsync();
        if (todas.Count <= 1)
            return ResultadoOperacion.Fail("Debe existir al menos una sucursal activa en el sistema.");

        await sucursalRepo.DeleteAsync(sucursalId);
        return ResultadoOperacion.Ok("Sucursal eliminada.");
    }
}
