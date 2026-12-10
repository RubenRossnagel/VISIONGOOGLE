# Estudio Pilates · Sistema de Gestión y Control de Acceso (Blazor WebAssembly .NET 10)

Aplicación web **100% cliente (Blazor WebAssembly en .NET 10 LTS)** diseñada bajo principios **SOLID** para administrar gimnasios y estudios de pilates **multi-sucursal**, con control de acceso por DNI, cálculo exacto de vencimientos mensuales, informes con gráficos interactivos, exportación a **PDF**, envío por **WhatsApp** y sincronización opcional sin servidor mediante **Google Sheets (Google Drive)**.

---

## Características Principales

- **Atención Rápida por DNI (Recepción / Administración):**
  - Buscá un alumno por DNI: si ya existe, ves su estado de cuota, grupos, pagos e historial completo; si no existe, se abre automáticamente el alta rápida con asignación de grupos y cobro inicial.
- **Ventana de Acceso Alumnos (`/acceso`):**
  - Pantalla dedicada para recepción/tablet con teclado numérico táctil.
  - Al ingresar el DNI muestra sus datos, su programa de días/horarios y un cartel claro:
    - **ALUMNO HABILITADO** (cuota al día).
    - **ACCESO DENEGADO — HABLAR CON ADMINISTRACIÓN** (cuota vencida o impaga).
  - Registra automáticamente cada asistencia.
- **Grupos, Días, Horarios y Precios Configurables:**
  - Un alumno puede pertenecer a uno o varios grupos (por ejemplo: *Grupo A · Lunes, Martes y Jueves de 19:00 a 21:00 hs*).
  - Cada grupo tiene su propio precio mensual configurable y sucursal asignada.
- **Regla de Vencimiento Mensual Exacta:**
  - Si un alumno abona el día `01` del mes, su cuota cubre hasta el día `01` del mes siguiente (el día `01` inclusive debe abonar la nueva cuota).
  - Si abona el día `15`, vence el `15` del mes siguiente; si paga adelantado, extiende un mes a partir de su vencimiento vigente.
- **Multi-Sucursal y Roles con Usuario Admin Protegido:**
  - Login obligatorio para el panel administrativo.
  - Credenciales iniciales de administrador:
    - **Usuario:** `Admin`
    - **Contraseña:** `41419180`
  - El usuario `Admin` está protegido por el sistema (no puede editarse ni eliminarse).
  - Solo `Admin` puede crear sucursales, dar de alta/editar operadores y cambiar sus claves, o configurar la sincronización con Google Drive.
- **Informes, Gráficos, PDF y WhatsApp:**
  - Estadísticas filtrables por sucursal, mes/año y grupo: cuántos pagaron, quiénes faltan pagar, recaudación mensual y asistencias.
  - Gráficos interactivos con **Chart.js**.
  - Exportación a **PDF** en el navegador (con gráficos incrustados) para informes de pagos, asistencias y ficha individual del alumno.
  - Compartir informes, recordatorios de pago y comprobantes directamente por **WhatsApp**.
- **Diseño 100% Responsivo:** adaptado a PC, tablet y celular (navegación lateral en escritorio y barra inferior táctil en móvil).

---

## Estructura del Proyecto (SOLID)

```text
GymPilates.sln
├── src/
│   ├── GymPilates.Domain/          # Entidades puras, enums y EstadoCuotaCalculator
│   ├── GymPilates.Application/     # Interfaces (repositorios/servicios) y casos de uso
│   ├── GymPilates.Infrastructure/  # IndexedDB, Google Sheets, SHA-256, Chart.js, jsPDF, WhatsApp
│   └── GymPilates.Web/             # Frontend Blazor WebAssembly (.NET 10)
├── tests/
│   └── GymPilates.Domain.Tests/    # Pruebas unitarias xUnit (vencimientos y seguridad Admin)
├── docs/
│   └── google-sheets/Code.gs       # Script Google Apps Script para sincronizar con Google Drive
├── .github/workflows/
│   └── deploy-gh-pages.yml         # CI/CD automático para GitHub Pages (HTTPS)
├── ARCHITECTURE.md                 # Documentación técnica de arquitectura SOLID
└── README.md
```

---

## Ejecución Local

Requisitos: **.NET 10 SDK**.

```bash
# Restaurar y ejecutar pruebas unitarias
dotnet test

# Ejecutar en modo desarrollo local
dotnet run --project src/GymPilates.Web/GymPilates.Web.csproj
```

---

## Despliegue en GitHub Pages con HTTPS (Paso a Paso)

El proyecto ya incluye `.nojekyll`, `404.html` (para enrutamiento SPA sin errores 404 al recargar) y el workflow `.github/workflows/deploy-gh-pages.yml`.

1. Creá un repositorio en GitHub (por ejemplo `gimnasio-pilates`) y subí el código a la rama `main`:
   ```bash
   git init
   git add .
   git commit -m "feat: sistema blazor wasm estudio pilates"
   git branch -M main
   git remote add origin https://github.com/TU_USUARIO/gimnasio-pilates.git
   git push -u origin main
   ```
2. En GitHub, abrí **Settings → Pages**.
3. En **Build and deployment → Source**, seleccioná **GitHub Actions**.
4. Cada `git push` a `main` compilará la app en `.NET 10`, ejecutará los tests, ajustará automáticamente `<base href="/gimnasio-pilates/" />` y la publicará con **HTTPS activo** en:
   `https://TU_USUARIO.github.io/gimnasio-pilates/`

---

## Sincronización entre 2 o más PCs con Google Drive (Google Sheets)

Como GitHub Pages aloja archivos estáticos (sin backend), la aplicación incluye un conector listo para usar una planilla de **Google Sheets** en tu propio **Google Drive** como base de datos compartida por HTTPS:

1. Creá una planilla nueva en [Google Sheets](https://sheets.google.com) dentro de tu Google Drive.
2. En la planilla, abrí **Extensiones → Apps Script**.
3. Borrá el contenido inicial y pegá todo el código de [`docs/google-sheets/Code.gs`](docs/google-sheets/Code.gs).
4. Cambiá la constante `API_TOKEN` por una clave secreta tuya y guardá.
5. Hacé clic en **Implementar → Nueva implementación → Tipo: Aplicación web**:
   - **Ejecutar como:** Yo
   - **Quién tiene acceso:** Cualquier persona
6. Autorizá los permisos y copiá la **URL de la aplicación web** (`https://script.google.com/macros/s/.../exec`).
7. Entrá al sistema web como `Admin`, andá a **Admin, Sucursales y Drive → Google Drive (Sheets) y Backups**:
   - Elegí el modo **Google Sheets en Google Drive**.
   - Pegá la URL y el token que definiste.
   - Presioná **Probar Conexión**, luego **Guardar Configuración** y **Subir Local a Drive**.
8. En la segunda PC, ingresá como `Admin` y configurá la misma URL y token en **Admin, Sucursales y Drive** (evitá guardar el token en `appsettings.json` si el repositorio es público) para que ambas PCs compartan exactamente la misma planilla en tiempo real.

---

## Documentación Técnica

Consultá [`ARCHITECTURE.md`](ARCHITECTURE.md) para ver en detalle la aplicación de los principios SOLID, el modelo de datos, las reglas de vencimiento y la hoja de ruta para futuras integraciones (como Mercado Pago QR).
