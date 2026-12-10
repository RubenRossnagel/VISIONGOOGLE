/**
 * ============================================================================
 * GymPilates - Conector Google Sheets (Google Drive) para Blazor WebAssembly
 * ============================================================================
 * INSTRUCCIONES RAPIDAS:
 * 1. Crea una planilla nueva en Google Sheets dentro de tu Google Drive.
 * 2. Menu superior: Extensiones -> Apps Script.
 * 3. Borra el contenido por defecto y pega este archivo completo.
 * 4. Cambia el valor de API_TOKEN por una clave secreta tuya.
 * 5. Boton "Implementar" -> "Nueva implementacion" -> Tipo: "Aplicacion web".
 *    - Ejecutar como: Yo
 *    - Quien tiene acceso: Cualquier persona
 * 6. Copia la URL generada (https://script.google.com/macros/s/.../exec)
 *    y pegala en el panel Administracion -> Sincronizacion Google Drive de la web.
 */

const API_TOKEN = "CAMBIAR_POR_TU_CLAVE_SECRETA_2026";

const COLLECTIONS = [
  "Sucursales",
  "Usuarios",
  "Grupos",
  "Alumnos",
  "Inscripciones",
  "Pagos",
  "Asistencias"
];

function doGet() {
  return jsonResponse({
    ok: true,
    message: "GymPilates Google Sheets API activa. Use POST con token para operar."
  });
}

function doPost(e) {
  const lock = LockService.getScriptLock();
  try {
    lock.waitLock(15000);

    const rawBody = e && e.postData && e.postData.contents ? e.postData.contents : "{}";
    const req = JSON.parse(rawBody);

    if (API_TOKEN && req.token !== API_TOKEN) {
      return jsonResponse({ ok: false, error: "Token de seguridad inválido." });
    }

    const ss = SpreadsheetApp.getActiveSpreadsheet();
    ensureSheets(ss);

    switch (req.action) {
      case "ping":
        return jsonResponse({
          ok: true,
          message: "Conectado correctamente a la planilla: " + ss.getName()
        });

      case "getCollection": {
        validateCollection(req.collection);
        const items = readCollection(ss, req.collection);
        return jsonResponse({ ok: true, data: items });
      }

      case "saveCollection": {
        validateCollection(req.collection);
        writeCollection(ss, req.collection, req.items || []);
        return jsonResponse({ ok: true, message: "Colección guardada." });
      }

      case "exportAll": {
        const snapshot = {
          sucursales: readCollection(ss, "Sucursales"),
          usuarios: readCollection(ss, "Usuarios"),
          grupos: readCollection(ss, "Grupos"),
          alumnos: readCollection(ss, "Alumnos"),
          inscripciones: readCollection(ss, "Inscripciones"),
          pagos: readCollection(ss, "Pagos"),
          asistencias: readCollection(ss, "Asistencias"),
          exportadoUtc: new Date().toISOString()
        };
        return jsonResponse({ ok: true, data: snapshot });
      }

      case "importAll": {
        const snap = req.snapshot || {};
        writeCollection(ss, "Sucursales", snap.sucursales || []);
        writeCollection(ss, "Usuarios", snap.usuarios || []);
        writeCollection(ss, "Grupos", snap.grupos || []);
        writeCollection(ss, "Alumnos", snap.alumnos || []);
        writeCollection(ss, "Inscripciones", snap.inscripciones || []);
        writeCollection(ss, "Pagos", snap.pagos || []);
        writeCollection(ss, "Asistencias", snap.asistencias || []);
        return jsonResponse({ ok: true, message: "Planilla sincronizada correctamente." });
      }

      default:
        return jsonResponse({ ok: false, error: "Acción no reconocida: " + req.action });
    }
  } catch (err) {
    return jsonResponse({ ok: false, error: String(err && err.message ? err.message : err) });
  } finally {
    try { lock.releaseLock(); } catch (_) {}
  }
}

function validateCollection(name) {
  if (COLLECTIONS.indexOf(name) === -1) {
    throw new Error("Colección no permitida: " + name);
  }
}

function ensureSheets(ss) {
  COLLECTIONS.forEach(function (name) {
    let sheet = ss.getSheetByName(name);
    if (!sheet) {
      sheet = ss.insertSheet(name);
      sheet.getRange(1, 1, 1, 4).setValues([["Id", "Resumen", "ActualizadoUtc", "JsonData"]]);
      sheet.getRange(1, 1, 1, 4).setFontWeight("bold").setBackground("#2D6A4F").setFontColor("#FFFFFF");
      sheet.setFrozenRows(1);
    }
  });
}

function readCollection(ss, collectionName) {
  const sheet = ss.getSheetByName(collectionName);
  if (!sheet) return [];
  const lastRow = sheet.getLastRow();
  if (lastRow < 2) return [];

  const values = sheet.getRange(2, 4, lastRow - 1, 1).getValues();
  const result = [];
  for (let i = 0; i < values.length; i++) {
    const raw = values[i][0];
    if (raw && String(raw).trim() !== "") {
      try {
        result.push(JSON.parse(raw));
      } catch (_) {}
    }
  }
  return result;
}

function writeCollection(ss, collectionName, items) {
  const sheet = ss.getSheetByName(collectionName);
  sheet.clearContents();
  sheet.getRange(1, 1, 1, 4).setValues([["Id", "Resumen", "ActualizadoUtc", "JsonData"]]);
  sheet.getRange(1, 1, 1, 4).setFontWeight("bold").setBackground("#2D6A4F").setFontColor("#FFFFFF");

  if (!items || items.length === 0) return;

  const nowIso = new Date().toISOString();
  const rows = items.map(function (item) {
    return [
      item.id || "",
      buildSummary(collectionName, item),
      nowIso,
      JSON.stringify(item)
    ];
  });

  sheet.getRange(2, 1, rows.length, 4).setValues(rows);
}

function buildSummary(collection, item) {
  switch (collection) {
    case "Alumnos":
      return (item.apellido || "") + ", " + (item.nombre || "") + " (DNI " + (item.dni || "") + ")";
    case "Grupos":
      return (item.nombre || "") + " - $" + (item.precioMensual || 0) + " (" + (item.horaInicio || "") + "-" + (item.horaFin || "") + ")";
    case "Pagos":
      return "Alumno:" + (item.alumnoId || "") + " | $" + (item.monto || 0) + " | Pago:" + (item.fechaPago || "") + " | Vence:" + (item.fechaVencimiento || "");
    case "Sucursales":
      return (item.nombre || "") + " - " + (item.direccion || "");
    case "Usuarios":
      return (item.nombreUsuario || "") + " (" + (item.nombreCompleto || "") + ")";
    case "Asistencias":
      return "Alumno:" + (item.alumnoId || "") + " | " + (item.fechaHoraLocal || "") + " | " + (item.accesoPermitido ? "HABILITADO" : "DENEGADO");
    default:
      return "Alumno:" + (item.alumnoId || "") + " -> Grupo:" + (item.grupoId || "");
  }
}

function jsonResponse(obj) {
  return ContentService
    .createTextOutput(JSON.stringify(obj))
    .setMimeType(ContentService.MimeType.JSON);
}
