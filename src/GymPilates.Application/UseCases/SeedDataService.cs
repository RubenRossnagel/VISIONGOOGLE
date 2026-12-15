using GymPilates.Application.Abstractions.Persistence;
using GymPilates.Application.Abstractions.Services;
using GymPilates.Domain.Entities;
using GymPilates.Domain.Enums;

namespace GymPilates.Application.UseCases;

public sealed class SeedDataService(
    ISucursalRepository sucursalRepo,
    IUsuarioRepository usuarioRepo,
    IGrupoRepository grupoRepo,
    IPasswordHasher passwordHasher)
{
    public const string DefaultAdminPassword = "41419180";

    private bool _initialized;

    public async Task EnsureSeededAsync()
    {
        if (_initialized) return;

        var sucursales = await sucursalRepo.GetAllAsync();
        Sucursal sucursalAlem;
        Sucursal? sucursalObera = null;

        if (sucursales.Count == 0)
        {
            sucursalAlem = new Sucursal
            {
                Id = "suc-alem",
                Nombre = "Alem",
                Direccion = "Leandro N. Alem, Misiones",
                Telefono = Sucursal.DefaultWhatsappContacto,
                Activa = true,
                AliasPago = "KontrollePilatesalem",
                TitularPago = "Ricardo Ascona",
                WhatsappContacto = Sucursal.DefaultWhatsappContacto,
                InstruccionesPago = "Transferí al Alias de la sucursal Alem e informá tu pago por WhatsApp con tu Nombre y DNI.",
                DiasAnticipacionPago = Sucursal.DefaultDiasAnticipacionPago
            };
            sucursalObera = new Sucursal
            {
                Id = "suc-obera",
                Nombre = "Obera",
                Direccion = "Oberá, Misiones",
                Telefono = Sucursal.DefaultWhatsappContacto,
                Activa = true,
                AliasPago = "Pilatesobera",
                TitularPago = "Rosa Valeria Macarena",
                WhatsappContacto = Sucursal.DefaultWhatsappContacto,
                InstruccionesPago = "Transferí al Alias de la sucursal Obera e informá tu pago por WhatsApp con tu Nombre y DNI.",
                DiasAnticipacionPago = Sucursal.DefaultDiasAnticipacionPago
            };
            await sucursalRepo.UpsertAsync(sucursalAlem);
            await sucursalRepo.UpsertAsync(sucursalObera);
        }
        else
        {
            sucursalAlem = sucursales[0];
            sucursalObera = sucursales.Count > 1 ? sucursales[1] : null;
        }

        var usuarios = await usuarioRepo.GetAllAsync();
        var adminExistente = usuarios.FirstOrDefault(u => u.EsAdminProtegido);
        if (adminExistente is null)
        {
            var salt = passwordHasher.GenerateSalt();
            var hash = await passwordHasher.HashAsync(DefaultAdminPassword, salt);

            var admin = new Usuario
            {
                Id = "usr-admin-sistema",
                NombreUsuario = Usuario.DefaultAdminUsername,
                NombreCompleto = "Administrador Principal",
                Salt = salt,
                PasswordHash = hash,
                Rol = RolUsuario.Admin,
                SucursalIds = [],
                Activo = true,
                EsSistemaProtegido = true
            };
            await usuarioRepo.UpsertAsync(admin);
        }

        var grupos = await grupoRepo.GetAllAsync();
        if (grupos.Count == 0)
        {
            await grupoRepo.UpsertAsync(new Grupo
            {
                Id = "grp-pilates-a",
                SucursalId = sucursalAlem.Id,
                Nombre = "Pilates Reformer - Grupo A",
                Descripcion = "Nivel inicial e intermedio",
                PrecioMensual = 38000m,
                Dias = [DiaSemana.Lunes, DiaSemana.Martes, DiaSemana.Jueves],
                HoraInicio = "19:00",
                HoraFin = "21:00",
                CupoMaximo = 12,
                ColorHex = "#2D6A4F",
                Activo = true
            });

            await grupoRepo.UpsertAsync(new Grupo
            {
                Id = "grp-pilates-b",
                SucursalId = (sucursalObera ?? sucursalAlem).Id,
                Nombre = "Pilates Mat & Stretching - Grupo B",
                Descripcion = "Turno mañana · flexibilidad y postura",
                PrecioMensual = 30000m,
                Dias = [DiaSemana.Lunes, DiaSemana.Miercoles, DiaSemana.Viernes],
                HoraInicio = "09:00",
                HoraFin = "10:30",
                CupoMaximo = 15,
                ColorHex = "#52796F",
                Activo = true
            });
        }

        _initialized = true;
    }

    public void ResetInitializationFlag() => _initialized = false;
}
