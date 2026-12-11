namespace GymPilates.Domain.Entities;

public class Sucursal
{
    public const string DefaultWhatsappContacto = "+54 9 3754 54-7122";
    public const int DefaultDiasAnticipacionPago = 7;

    public string Id { get; set; } = Guid.NewGuid().ToString("N");
    public string Nombre { get; set; } = string.Empty;
    public string Direccion { get; set; } = string.Empty;
    public string Telefono { get; set; } = string.Empty;
    public bool Activa { get; set; } = true;
    public DateTime FechaCreacionUtc { get; set; } = DateTime.UtcNow;

    // Información de pago sincronizada en la nube (QR, Alias, WhatsApp y anticipación)
    public string AliasPago { get; set; } = string.Empty;
    public string CbuPago { get; set; } = string.Empty;
    public string TitularPago { get; set; } = string.Empty;
    public string QrImagenDataUrl { get; set; } = string.Empty;
    public string WhatsappContacto { get; set; } = DefaultWhatsappContacto;
    public string InstruccionesPago { get; set; } = "Escaneá el QR o transferí al Alias y luego informá tu pago por WhatsApp.";
    public int DiasAnticipacionPago { get; set; } = DefaultDiasAnticipacionPago;
}
