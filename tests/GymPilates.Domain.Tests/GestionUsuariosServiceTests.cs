using GymPilates.Application.Abstractions.Persistence;
using GymPilates.Application.Abstractions.Services;
using GymPilates.Application.DTOs;
using GymPilates.Application.UseCases;
using GymPilates.Domain.Entities;
using GymPilates.Domain.Enums;

namespace GymPilates.Domain.Tests;

public class GestionUsuariosServiceTests
{
    [Fact]
    public async Task AdminProtegido_NoSePuedeModificarNiEliminar()
    {
        var admin = new Usuario
        {
            Id = "usr-admin-sistema",
            NombreUsuario = "Admin",
            NombreCompleto = "Administrador Principal",
            Rol = RolUsuario.Admin,
            EsSistemaProtegido = true
        };

        var userRepo = new FakeUsuarioRepository([admin]);
        var sucursalRepo = new FakeSucursalRepository([new Sucursal { Id = "s1", Nombre = "Central" }]);
        var hasher = new FakeHasher();
        var auth = new FakeAuthService(admin);

        var service = new GestionUsuariosService(userRepo, sucursalRepo, hasher, auth);

        var resUpdate = await service.ActualizarUsuarioAsync(admin.Id, "Hackeado", RolUsuario.Operador, [], false, "9999");
        var resDelete = await service.EliminarUsuarioAsync(admin.Id);
        var resCreateDuplicado = await service.CrearUsuarioAsync("Admin", "Otro", "1234", RolUsuario.Admin, []);

        Assert.False(resUpdate.Exito);
        Assert.False(resDelete.Exito);
        Assert.False(resCreateDuplicado.Exito);
    }

    [Fact]
    public async Task OperadorNoAdmin_NoPuedeCrearUsuariosNiSucursales()
    {
        var operador = new Usuario
        {
            Id = "usr-op",
            NombreUsuario = "recepcion",
            Rol = RolUsuario.Operador
        };

        var userRepo = new FakeUsuarioRepository([operador]);
        var sucursalRepo = new FakeSucursalRepository([new Sucursal { Id = "s1", Nombre = "Central" }]);
        var service = new GestionUsuariosService(userRepo, sucursalRepo, new FakeHasher(), new FakeAuthService(operador));

        var resUser = await service.CrearUsuarioAsync("nuevo", "Nuevo", "1234", RolUsuario.Operador, []);
        var resSuc = await service.GuardarSucursalAsync(new Sucursal { Nombre = "Sucursal 2" });
        var resEditSuc = await service.GuardarSucursalAsync(new Sucursal { Id = "s1", Nombre = "Alem" });

        Assert.False(resUser.Exito);
        Assert.False(resSuc.Exito);
        Assert.True(resEditSuc.Exito);
    }

    [Fact]
    public async Task VisibilidadMaster_AdminVeARicardo_PeroRicardoNoVeAAdmin()
    {
        var admin = new Usuario
        {
            Id = "usr-admin-sistema",
            NombreUsuario = "Admin",
            Rol = RolUsuario.Admin,
            EsSistemaProtegido = true
        };
        var ricardo = new Usuario
        {
            Id = "usr-ricardo",
            NombreUsuario = "Ricardo",
            Rol = RolUsuario.Admin,
            EsSistemaProtegido = false
        };

        var userRepo = new FakeUsuarioRepository([admin, ricardo]);
        var sucursalRepo = new FakeSucursalRepository([new Sucursal { Id = "suc-alem", Nombre = "Alem" }]);

        var svcComoAdmin = new GestionUsuariosService(userRepo, sucursalRepo, new FakeHasher(), new FakeAuthService(admin));
        var svcComoRicardo = new GestionUsuariosService(userRepo, sucursalRepo, new FakeHasher(), new FakeAuthService(ricardo));

        var visiblesAdmin = await svcComoAdmin.ObtenerUsuariosVisiblesAsync();
        var visiblesRicardo = await svcComoRicardo.ObtenerUsuariosVisiblesAsync();

        Assert.Contains(visiblesAdmin, u => u.NombreUsuario == "Admin");
        Assert.Contains(visiblesAdmin, u => u.NombreUsuario == "Ricardo");
        Assert.DoesNotContain(visiblesRicardo, u => u.NombreUsuario == "Admin");
        Assert.Contains(visiblesRicardo, u => u.NombreUsuario == "Ricardo");
    }

    private sealed class FakeUsuarioRepository(List<Usuario> items) : IUsuarioRepository
    {
        public Task<List<Usuario>> GetAllAsync() => Task.FromResult(items.ToList());
        public Task<Usuario?> GetByUsernameAsync(string username) =>
            Task.FromResult(items.FirstOrDefault(u => u.NombreUsuario.Equals(username, StringComparison.OrdinalIgnoreCase)));
        public Task<Usuario?> GetByIdAsync(string id) => Task.FromResult(items.FirstOrDefault(u => u.Id == id));
        public Task UpsertAsync(Usuario usuario)
        {
            items.RemoveAll(x => x.Id == usuario.Id);
            items.Add(usuario);
            return Task.CompletedTask;
        }
        public Task DeleteAsync(string id)
        {
            items.RemoveAll(x => x.Id == id);
            return Task.CompletedTask;
        }
    }

    private sealed class FakeSucursalRepository(List<Sucursal> items) : ISucursalRepository
    {
        public Task<List<Sucursal>> GetAllAsync() => Task.FromResult(items.ToList());
        public Task<Sucursal?> GetByIdAsync(string id) => Task.FromResult(items.FirstOrDefault(s => s.Id == id));
        public Task UpsertAsync(Sucursal sucursal)
        {
            items.RemoveAll(x => x.Id == sucursal.Id);
            items.Add(sucursal);
            return Task.CompletedTask;
        }
        public Task DeleteAsync(string id)
        {
            items.RemoveAll(x => x.Id == id);
            return Task.CompletedTask;
        }
    }

    private sealed class FakeHasher : IPasswordHasher
    {
        public string GenerateSalt() => "salt";
        public Task<string> HashAsync(string password, string salt) => Task.FromResult($"{salt}:{password}");
        public Task<bool> VerifyAsync(string password, string salt, string expectedHash) =>
            Task.FromResult(expectedHash == $"{salt}:{password}");
    }

    private sealed class FakeAuthService(Usuario? current) : IAuthService
    {
        public Usuario? UsuarioActual => current;
        public bool EstaAutenticado => current is not null;
        public bool EsAdmin => current?.Rol == RolUsuario.Admin;
        public string? SucursalActivaId { get; private set; }
        public event Action? OnAuthChanged;
        public Task InitializeAsync() => Task.CompletedTask;
        public Task<ResultadoOperacion<Usuario>> LoginAsync(string nombreUsuario, string password) =>
            Task.FromResult(ResultadoOperacion<Usuario>.Fail("N/A"));
        public Task LogoutAsync() => Task.CompletedTask;
        public void SetSucursalActiva(string? sucursalId)
        {
            SucursalActivaId = sucursalId;
            OnAuthChanged?.Invoke();
        }
    }
}
