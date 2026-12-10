namespace GymPilates.Domain.Entities;

public class ConfiguracionSistema
{
    public const string ModoIndexedDb = "IndexedDB";
    public const string ModoGoogleSheets = "GoogleSheets";

    public string ModoAlmacenamiento { get; set; } = ModoIndexedDb;
    public string GoogleSheetsWebAppUrl { get; set; } = string.Empty;
    public string GoogleSheetsApiToken { get; set; } = string.Empty;
    public string NombreGimnasio { get; set; } = "Estudio Pilates & Bienestar";
    public string MensajePieComprobante { get; set; } = "Gracias por entrenar con nosotros.";
}

public class GymDatabaseSnapshot
{
    public List<Sucursal> Sucursales { get; set; } = [];
    public List<Usuario> Usuarios { get; set; } = [];
    public List<Grupo> Grupos { get; set; } = [];
    public List<Alumno> Alumnos { get; set; } = [];
    public List<InscripcionGrupo> Inscripciones { get; set; } = [];
    public List<Pago> Pagos { get; set; } = [];
    public List<Asistencia> Asistencias { get; set; } = [];
    public DateTime ExportadoUtc { get; set; } = DateTime.UtcNow;
}
