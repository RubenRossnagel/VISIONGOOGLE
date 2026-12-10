# Arquitectura Técnica y Principios SOLID (`ARCHITECTURE.md`)

Este documento describe las decisiones de arquitectura del sistema **Estudio Pilates (Blazor WebAssembly .NET 10)**, el diseño de capas SOLID, el flujo de datos sin backend y cómo extenderlo a futuro (por ejemplo, integrando Mercado Pago o un backend SQL).

---

## 1. Arquitectura en Capas

La solución está dividida en 4 proyectos con dirección de dependencias estricta hacia el dominio:

```text
GymPilates.Web (UI Blazor WASM + JSInterop)
      │
      ├──► GymPilates.Application (Contratos e Interfaces + Casos de Uso)
      │           │
      │           ▼
      └──► GymPilates.Domain (Entidades + Enums + Reglas Puras de Cuota)
                  ▲
GymPilates.Infrastructure (IndexedDB, Google Sheets, SHA-256, PDF, WhatsApp, Chart.js)
```

---

## 2. Aplicación de los Principios SOLID

### S — Single Responsibility Principle (Responsabilidad Única)
Cada clase y proyecto tiene una única razón para cambiar:
- `EstadoCuotaCalculator` (`src/GymPilates.Domain/Services/EstadoCuotaCalculator.cs`): calcula únicamente vencimientos mensuales y estado de habilitación sin conocer UI ni almacenamiento.
- `AtencionRapidaDniService`: coordina el flujo de búsqueda, alta y edición de alumnos por DNI.
- `ControlAccesoService`: valida el ingreso del alumno y registra la asistencia (evitando duplicados en ventanas cortas de 30 minutos).
- `DashboardEstadisticasService`: construye métricas mensuales, listados de pagos/pendientes y estadísticas de asistencia.
- `JsPdfExportService` y `WhatsAppShareService`: se encargan exclusivamente de la salida de reportes.

### O — Open/Closed Principle (Abierto/Cerrado)
El sistema está abierto a nuevos motores de persistencia o canales de exportación sin modificar los casos de uso:
- Para agregar **Supabase**, **Firebase** o una **ASP.NET Core Web API**, basta con implementar `IDataStore` y registrarla en `DataStoreRouter` / `DependencyInjection.cs`.
- Ninguna página Razor ni caso de uso necesita modificarse al cambiar entre `IndexedDB` y `Google Sheets`.

### L — Liskov Substitution Principle (Sustitución de Liskov)
- `IndexedDbDataStore` y `GoogleSheetsDataStore` cumplen exactamente el mismo contrato `IDataStore` (colecciones tipadas, snapshots completos y verificación de salud `PingAsync`), por lo que son 100% intercambiables en tiempo de ejecución mediante `DataStoreRouter`.

### I — Interface Segregation Principle (Segregación de Interfaces)
- En lugar de un único repositorio monolítico gigante, las abstracciones están separadas por agregado y responsabilidad: `IAlumnoRepository`, `IGrupoRepository`, `IPagoRepository`, `IAsistenciaRepository`, `ISucursalRepository`, `IUsuarioRepository`, `IConfiguracionRepository`, `IAuthService`, `IPdfExportService`, `IWhatsAppShareService`, `IChartInteropService`.

### D — Dependency Inversion Principle (Inversión de Dependencias)
- Los casos de uso en `GymPilates.Application` dependen exclusivamente de interfaces declaradas en la propia capa `Application` y del `Domain`.
- La capa `Infrastructure` implementa esas interfaces y las registra en el contenedor DI mediante `AddInfrastructureServices()` en `Program.cs`.

---

## 3. Reglas de Negocio de Cuotas y Vencimientos

Implementadas de forma pura y determinística en `EstadoCuotaCalculator`:

1. **Cálculo de vencimiento al registrar un pago (`CalcularFechaVencimiento`):**
   - Si el alumno no tenía pagos previos para ese grupo o su cuota anterior ya estaba vencida (`fechaPago >= vencimientoActual`):
     - `FechaVencimiento = fechaPago.AddMonths(1)`
     - Ejemplo: paga `01/03/2026` → vence `01/04/2026`. Paga `15/03/2026` → vence `15/04/2026`.
   - Si el alumno renueva antes de vencer (`fechaPago < vencimientoActual`):
     - `FechaVencimiento = vencimientoActual.AddMonths(1)` (respeta el período ya abonado).
2. **Evaluación diaria (`EvaluarGrupo` / `EvaluarAlumno`):**
   - Un grupo está al día si `fechaReferencia < ultimoPago.FechaVencimiento`.
   - En consecuencia, si abonó el `01/03`, está **habilitado** del `01/03` al `31/03`, y a partir del `01/04` inclusive debe renovar la cuota.
   - Si el alumno pertenece a múltiples grupos activos, debe tener todos sus grupos activos al día para figurar como **Alumno habilitado**; caso contrario se informa **Acceso denegado — hablar con administración** detallando qué grupo(s) adeuda.

---

## 4. Seguridad, Roles y Protección del Usuario `Admin`

- Las contraseñas se almacenan con hash **SHA-256 + Salt aleatorio de 128 bits** (`Sha256PasswordHasher`).
- Al iniciar por primera vez (`SeedDataService`), se asegura la existencia de:
  - Una sucursal inicial (`Sucursal Central`).
  - El usuario protegido `Admin` con clave predeterminada `41419180` y bandera `EsSistemaProtegido = true`.
- La propiedad `Usuario.EsAdminProtegido` y las validaciones de `GestionUsuariosService` impiden editar, desactivar, cambiar clave o eliminar al usuario `Admin`, y restringen la creación de usuarios/sucursales exclusivamente a usuarios con `RolUsuario.Admin`.

---

## 5. Persistencia sin Servidor (GitHub Pages + Google Drive)

- **Modo IndexedDB Local:** funciona inmediatamente offline en el navegador. Ideal para pruebas o una sola PC, con exportación/importación de backup `.json`.
- **Modo Google Sheets (`GoogleSheetsDataStore` + `docs/google-sheets/Code.gs`):**
  - El cliente Blazor WASM envía peticiones `POST` HTTPS a Google Apps Script usando `Content-Type: text/plain` (evitando bloqueos CORS preflight del navegador) junto con un `API_TOKEN` compartido.
  - Apps Script usa `LockService.getScriptLock()` para evitar escrituras simultáneas conflictivas entre PCs y mantiene 7 hojas legibles (`Sucursales`, `Usuarios`, `Grupos`, `Alumnos`, `Inscripciones`, `Pagos`, `Asistencias`) con columna de resumen legible + `JsonData` sin pérdida de tipos.
  - Además, `DataStoreRouter` mantiene sincronizado un espejo local en IndexedDB en cada operación.

---

## 6. Extensión Futura (Mercado Pago QR / Backend .NET)

Gracias a la arquitectura SOLID:
- Para agregar cobro con **QR Dinámico de Mercado Pago Argentina**, se puede crear una interfaz `IPasarelaPagoService` en `Application` e implementarla en `Infrastructure` apuntando a un pequeño puente serverless (Azure Functions / Cloudflare Workers / ASP.NET Core Minimal API) que resguarde el `client_secret` de OAuth y reciba los webhooks de pago aprobado, llamando directamente al caso de uso existente `RegistroPagoService`.
