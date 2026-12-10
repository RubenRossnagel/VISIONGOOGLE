using GymPilates.Domain.Enums;

namespace GymPilates.Domain.Entities;

public class Usuario
{
    public const string DefaultAdminUsername = "Admin";

    public string Id { get; set; } = Guid.NewGuid().ToString("N");
    public string NombreUsuario { get; set; } = string.Empty;
    public string NombreCompleto { get; set; } = string.Empty;
    public string PasswordHash { get; set; } = string.Empty;
    public string Salt { get; set; } = string.Empty;
    public RolUsuario Rol { get; set; } = RolUsuario.Operador;
    public List<string> SucursalIds { get; set; } = [];
    public bool Activo { get; set; } = true;
    public bool EsSistemaProtegido { get; set; }
    public DateTime FechaCreacionUtc { get; set; } = DateTime.UtcNow;

    public bool EsAdminProtegido =>
        EsSistemaProtegido ||
        string.Equals(NombreUsuario.Trim(), DefaultAdminUsername, StringComparison.OrdinalIgnoreCase);
}
