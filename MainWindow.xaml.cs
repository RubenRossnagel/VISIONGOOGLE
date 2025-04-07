using System.Windows.Controls;  // Para Image de WPF
using Google.Cloud.Vision.V1;   // Para Image de Google Cloud Vision
using System.Windows.Media.Imaging;  // Para trabajar con imágenes en WPF
using System.Windows.Shapes;
using System.IO;
using System.Windows.Media;
using System.Windows.Input;
using Microsoft.Win32;
using System.Windows;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;

namespace VISIONGOOGLE
{
    public partial class MainWindow : Window
    {
        private ImageAnnotatorClient visionClient;
        private List<Tuple<Rectangle, string>> detectedTextAreas;
        private double scale = 1; // Variable para manejar la escala de la imagen
        private string imagePath;

        public MainWindow()
        {
            InitializeComponent();
            visionClient = ImageAnnotatorClient.Create();
            detectedTextAreas = new List<Tuple<Rectangle, string>>();
        }

        private void CargarImagen_Click(object sender, RoutedEventArgs e)
        {
            OpenFileDialog openFileDialog = new OpenFileDialog
            {
                Filter = "Archivos de imagen|*.jpg;*.jpeg;*.png;*.bmp"
            };

            if (openFileDialog.ShowDialog() == true)
            {
                string imagePath = openFileDialog.FileName;
                ProcesarImagen(imagePath);
            }
            else
            {
                MostrarMensaje("No se seleccionó ninguna imagen.");
            }
        }

        private void ProcesarImagen(string imagePath)
        {
            try
            {
                this.imagePath = imagePath; // Asignar la ruta de la imagen a la variable de clase


                // Limpiar el Canvas y la lista de áreas detectadas
                ImagenCanvas.Children.Clear();
                detectedTextAreas.Clear();

                // Cargar y mostrar la imagen en el Canvas
                BitmapImage bitmap = new BitmapImage(new Uri(imagePath));
                System.Windows.Controls.Image imagenControl = new System.Windows.Controls.Image // Especificamos el tipo de Image de WPF
                {
                    Source = bitmap,
                    Width = bitmap.PixelWidth,
                    Height = bitmap.PixelHeight
                };

                // Aseguramos que el Canvas se ajuste al tamaño de la imagen
                ImagenCanvas.Width = bitmap.PixelWidth;
                ImagenCanvas.Height = bitmap.PixelHeight;
                ImagenCanvas.Children.Add(imagenControl);

                // Convertir la imagen a un formato adecuado para Google Vision
                using (var stream = new MemoryStream(File.ReadAllBytes(imagePath)))
                {
                    var image = Google.Cloud.Vision.V1.Image.FromStream(stream); // Aquí usamos la clase Image de Google Vision

                    // Procesar la imagen con Google Cloud Vision
                    var response = visionClient.DetectDocumentText(image);

                    if (response == null)
                    {
                        MostrarMensaje("No se detectó texto en la imagen.");
                        return;
                    }

                    // Mostrar el texto extraído
                    TextoExtraido.Text = response.Text;

                    // Dibujar recuadros alrededor de las áreas de texto detectadas
                    foreach (var page in response.Pages)
                    {
                        foreach (var block in page.Blocks)
                        {
                            DibujarRecuadro(block.BoundingBox, block.Paragraphs);
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                MostrarMensaje("Error al procesar la imagen: " + ex.Message);
            }
        }

        // --- REEMPLAZA TU FUNCIÓN DibujarRecuadro EXISTENTE CON ESTA VERSIÓN COMPLETA ---

        /// <summary>
        /// Dibuja un polígono (que puede estar rotado) en el Canvas
        /// usando los vértices exactos del BoundingPoly proporcionado por la API.
        /// También extrae el texto de los párrafos asociados para mostrarlo.
        /// </summary>
        /// <param name="boundingBox">El BoundingPoly devuelto por la API de Google Vision.</param>
        /// <param name="paragraphs">La colección de párrafos asociados a este BoundingPoly.</param>
        private void DibujarRecuadro(BoundingPoly boundingBox, IEnumerable<Paragraph> paragraphs)
        {
            // Verificar que tenemos vértices válidos (al menos 3 para un polígono)
            // y que tenemos párrafos para extraer texto.
            if (boundingBox?.Vertices == null || boundingBox.Vertices.Count < 3 || paragraphs == null)
                return;

            // --- 1. Extraer el texto (igual que lo hacías antes) ---
            string textoDetectado = "";
            try // Añadir un try-catch por si hay problemas al acceder a párrafos/palabras/símbolos
            {
                StringBuilder sbTexto = new StringBuilder(); // Más eficiente para concatenar strings
                foreach (var paragraph in paragraphs)
                {
                    foreach (var word in paragraph.Words)
                    {
                        foreach (var symbol in word.Symbols)
                        {
                            sbTexto.Append(symbol.Text);
                        }
                        sbTexto.Append(" "); // Espacio después de cada palabra
                    }
                    sbTexto.Append(Environment.NewLine); // Salto de línea después de cada párrafo
                }
                textoDetectado = sbTexto.ToString().Trim(); // Quitar espacios/saltos extra al final
            }
            catch (Exception ex)
            {
                // Podrías loggear el error si quieres, por ahora asignamos un mensaje
                textoDetectado = $"Error al extraer texto: {ex.Message}";
            }


            // --- 2. Crear el Polígono (la nueva lógica) ---
            Polygon polygon = new Polygon
            {
                Stroke = Brushes.Red,
                // Ajustar el grosor del borde según la escala actual
                StrokeThickness = 2 / scale, // Asegúrate que 'scale' sea accesible aquí
                Fill = new SolidColorBrush(Color.FromArgb(50, 255, 0, 0)), // Relleno rojo semi-transparente
                Cursor = Cursors.Help, // Cambiado de Hand a Help para indicar info
                Tag = textoDetectado // Guardar el texto extraído en la propiedad Tag
            };

            // Añadir cada vértice del BoundingPoly como un punto al Polygon de WPF
            foreach (var vertex in boundingBox.Vertices)
            {
                // Asegúrate que las coordenadas X, Y sean las correctas (usualmente sí lo son)
                polygon.Points.Add(new System.Windows.Point(vertex.X, vertex.Y));
            }

            // --- 3. Eventos para mostrar/ocultar texto (adaptados al Polygon) ---
            polygon.MouseEnter += (sender, e) =>
            {
                // Verifica que el sender sea un Polygon y tenga texto en el Tag
                if (sender is Polygon p && p.Tag is string txt && !string.IsNullOrEmpty(txt))
                {
                    // Mostrar en el TextBox principal temporalmente
                    // (Asegúrate de que TextoExtraido sea accesible)
                    TextoExtraido.Text = $"Texto en área:\n----------------\n{txt}";
                }
            };

            polygon.MouseLeave += (sender, e) =>
            {
                // Al salir, limpia el TextBox principal.
                // Podrías restaurar el texto completo del OCR si lo guardaras en una variable
                // o simplemente dejarlo vacío como antes.
                TextoExtraido.Text = ""; // Limpiar al salir
            };
            // --- Fin de Eventos ---

            // --- 4. Añadir al Canvas ---
            // Añadir el polígono (en lugar del rectángulo) al Canvas
            // (Asegúrate de que ImagenCanvas sea accesible)
            ImagenCanvas.Children.Add(polygon);

            // Ya no necesitamos la lista detectedTextAreas si mostramos directamente con eventos
            // y usamos el Tag del Polygon. Comenta o elimina la siguiente línea:
            // detectedTextAreas.Add(new Tuple<Rectangle, string>(rect, texto));
        }

        // --- FIN DE LA FUNCIÓN MODIFICADA ---

        private void MostrarMensaje(string mensaje)
        {
            TextoExtraido.Text = mensaje;
        }

        private void CopiarTexto_Click(object sender, RoutedEventArgs e)
        {
            if (!string.IsNullOrEmpty(TextoExtraido.Text))
            {
                Clipboard.SetText(TextoExtraido.Text);
                MostrarMensaje("Texto copiado al portapapeles.");
            }
            else
            {
                MostrarMensaje("No hay texto para copiar.");
            }
        }

        // Evento para manejar el Ctrl + Scroll
        // --- REEMPLAZA TU FUNCIÓN Window_PreviewMouseWheel EXISTENTE CON ESTA VERSIÓN ---

        private void Window_PreviewMouseWheel(object sender, MouseWheelEventArgs e)
        {
            // 1. Verificar si Ctrl está presionado Y si hay algo en el Canvas para hacer zoom
            if ((Keyboard.IsKeyDown(Key.LeftCtrl) || Keyboard.IsKeyDown(Key.RightCtrl)) && ImagenCanvas.Children.Count > 0)
            {
                // 2. Marcar el evento como manejado para evitar que el ScrollViewer haga scroll normal
                e.Handled = true;

                // 3. Obtener la posición actual del ratón RELATIVA al Canvas
                Point mousePos = e.GetPosition(ImagenCanvas);

                // 4. Calcular el nuevo factor de escala
                double zoomFactor = 0.1; // Cuánto cambiar la escala en cada paso
                if (e.Delta > 0) // Scroll hacia arriba -> Zoom In
                {
                    scale += zoomFactor;
                }
                else if (e.Delta < 0) // Scroll hacia abajo -> Zoom Out
                {
                    scale -= zoomFactor;
                }

                // 5. Limitar la escala a un rango razonable (ej. 20% a 500%)
                scale = Math.Max(0.2, Math.Min(5.0, scale));

                // 6. Crear y aplicar la transformación de escala
                ScaleTransform scaleTransform = new ScaleTransform(scale, scale, mousePos.X, mousePos.Y);

                // Aplicar a RenderTransform (efecto visual) Y LayoutTransform (para que ScrollViewer entienda el tamaño)
                ImagenCanvas.RenderTransform = scaleTransform;
                ImagenCanvas.LayoutTransform = scaleTransform; // IMPORTANTE para el ScrollViewer

                // 7. AJUSTAR EL GROSOR DE LOS BORDES de los polígonos existentes
                // Iterar sobre los elementos hijos del Canvas
                foreach (var child in ImagenCanvas.Children)
                {
                    // Verificar si el hijo es uno de nuestros polígonos de detección
                    if (child is Polygon polygon) // Cambiado de Rectangle a Polygon
                    {
                        // Ajustar el grosor inversamente a la escala para mantener apariencia
                        // (Asumiendo que el grosor base deseado en escala 1.0 es 2)
                        polygon.StrokeThickness = 2 / scale;
                    }
                    // Podrías añadir un 'else if (child is Rectangle rect)' si aún usaras rectángulos para otra cosa
                }
            }
            // Si Ctrl no está presionado, el evento no se marca como manejado (e.Handled = false por defecto)
            // y el ScrollViewer funcionará normalmente (si el ratón está sobre él).
        }
        // --- FIN DE LA FUNCIÓN MODIFICADA ---



        private async void CopiarTextoJSONGoogle(object sender, RoutedEventArgs e)
        {
            try
            {
                if (visionClient == null || ImagenCanvas.Children.Count == 0)
                {
                    MostrarMensaje("No se ha procesado ninguna imagen.");
                    return;
                }

                var response = visionClient.DetectDocumentText(Google.Cloud.Vision.V1.Image.FromFile(imagePath));

                if (response == null)
                {
                    string error = "No se recibió ninguna respuesta de Google Cloud Vision.";
                    Clipboard.SetText(error);
                    GuardarTextoError(error);
                    MostrarMensaje(error);
                    return;
                }

                string jsonGoogleVision = JsonSerializer.Serialize(response);
                string textoOCR = response.Text;

                Clipboard.SetText(textoOCR);
                GuardarJSONEnArchivo(textoOCR);

                MostrarMensaje("✅ Texto del OCR copiado y guardado.");

                //string jsonReducido = ReducirJsonGoogleVision(jsonGoogleVision);
                //await EnviarAOpenAI(textoOCR, jsonReducido);
            }
            catch (Exception ex)
            {
                string error = $"❌ Error al copiar el JSON: {ex.Message}";
                Clipboard.SetText(error);
                GuardarTextoError(error);
                MostrarMensaje(error);
            }
        }

        private void GuardarTextoError(string texto)
        {
            try
            {
                // Copiamos al portapapeles sí o sí
                Clipboard.SetText(texto);
            }
            catch
            {
                // Si falla el portapapeles, seguimos igual
            }

            try
            {
                string carpeta = @"C:\FacturasProcesadas\Errores";

                if (!Directory.Exists(carpeta))
                    Directory.CreateDirectory(carpeta);

                string archivo = $"error_{DateTime.Now:yyyyMMdd_HHmmss}.txt";
                string ruta = System.IO.Path.Combine(carpeta, archivo);

                File.WriteAllText(ruta, texto);
            }
            catch
            {
                // Si hay error al guardar, no tiramos nada más
            }
        }




        private async void ProcesarFactura_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                if (string.IsNullOrEmpty(imagePath))
                {
                    MostrarMensaje("No se ha seleccionado una imagen.");
                    return;
                }

                // 🔥 Mantener la imagen en el Canvas antes de procesar
                BitmapImage bitmap = new BitmapImage(new Uri(imagePath));
                System.Windows.Controls.Image imagenControl = new System.Windows.Controls.Image
                {
                    Source = bitmap,
                    Width = bitmap.PixelWidth,
                    Height = bitmap.PixelHeight
                };

                ImagenCanvas.Width = bitmap.PixelWidth;
                ImagenCanvas.Height = bitmap.PixelHeight;
                ImagenCanvas.Children.Add(imagenControl); // 📌 Agregamos la imagen sin eliminar los recuadros

                // 🔍 Procesar imagen con Google Vision
                var response = visionClient.DetectDocumentText(Google.Cloud.Vision.V1.Image.FromFile(imagePath));

                if (response == null)
                {
                    MostrarMensaje("No se recibió ninguna respuesta de Google Cloud Vision.");
                    return;
                }

                string textoExtraidoDeOCR = response.Text;
                string jsonGoogleVision = JsonSerializer.Serialize(response);


                // Reducimos el JSON para que no sea demasiado grande
                string jsonReducido = "[]"; // No reducimos nada por ahora

                //string jsonReducido = ReducirJsonGoogleVision(jsonGoogleVision);

                // 📌 Dibujar los recuadros rojos nuevamente
                foreach (var page in response.Pages)
                {
                    foreach (var block in page.Blocks)
                    {
                        DibujarRecuadro(block.BoundingBox, block.Paragraphs);
                    }
                }

                // Llamamos a OpenAI con los datos optimizados
                await EnviarAOpenAI(textoExtraidoDeOCR, jsonReducido);
            }
            catch (Exception ex)
            {
                MostrarMensaje("❌ Error al procesar la factura: " + ex.Message);
            }
        }



        private async Task EnviarAOpenAI(string textoFactura, string jsonGoogleVision)
        {
            try
            {
                if (textoFactura.Length > 3000)
                    textoFactura = textoFactura.Substring(0, 3000);

                //string jsonReducido = ReducirJsonGoogleVisionAVersionCompacta(jsonGoogleVision);


                // 🔍 PROMPT MEJORADO PARA EVITAR ERRORES
                string prompt = @"

devolvé únicamente un array JSON con objetos que contengan:

- codigo o cod
- descripcion
- cantidad
- precio_unitario o precio u

Texto extraído:
" + textoFactura;






                string apiKey = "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"; // Reemplazar con tu clave real
                string endpoint = "https://api.openai.com/v1/chat/completions";

                using var httpClient = new HttpClient();
                httpClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", apiKey);

                var requestBody = new
                {
                    model = "gpt-4",
                    messages = new[]
                    {
                        new { role = "system", content = "Eres un extractor de datos de facturas. Devuelve solo un JSON válido." },
                        new { role = "user", content = prompt }
                    },
                    max_tokens = 700
                };

                string jsonRequest = JsonSerializer.Serialize(requestBody);
                var content = new StringContent(jsonRequest, Encoding.UTF8, "application/json");

                var result = await httpClient.PostAsync(endpoint, content);
                var respuestaCompleta = await result.Content.ReadAsStringAsync();

                // 🔍 Intentar extraer solo el JSON de la respuesta
                string contenidoLimpio;
                try
                {
                    var jsonDoc = JsonDocument.Parse(respuestaCompleta);
                    contenidoLimpio = jsonDoc.RootElement
                        .GetProperty("choices")[0]
                        .GetProperty("message")
                        .GetProperty("content")
                        .GetString();
                }
                catch (Exception)
                {
                    MostrarMensaje("❌ Error: OpenAI devolvió un formato no válido.");
                    return;
                }

                // Mostrar en la app
                TextoExtraido.Text = contenidoLimpio;

                // Guardar en archivo
                string carpeta = @"C:\FacturasProcesadas";
                if (!Directory.Exists(carpeta))
                    Directory.CreateDirectory(carpeta);

                string ruta = @$"{carpeta}\factura_extraida_{DateTime.Now:yyyyMMdd_HHmmss}.json";
                File.WriteAllText(ruta, contenidoLimpio);

                // Copiar al portapapeles
                Clipboard.SetText(contenidoLimpio);

                // Abrir con Notepad
                System.Diagnostics.Process.Start("notepad.exe", ruta);

                MostrarMensaje("✅ Respuesta de GPT guardada y mostrada correctamente.");
            }
            catch (Exception ex)
            {
                MostrarMensaje("❌ Error al llamar a OpenAI: " + ex.Message);
            }
        }

        private void GuardarJSONEnArchivo(string jsonContent)
        {
            try
            {
                string carpeta = @"C:\FacturasProcesadas";

                if (!Directory.Exists(carpeta))
                    Directory.CreateDirectory(carpeta);

                string nombreArchivo = $"jsonfacturagoogle_{DateTime.Now:yyyyMMdd_HHmmss}.txt";
                string rutaCompleta = System.IO.Path.Combine(carpeta, nombreArchivo);

                File.WriteAllText(rutaCompleta, jsonContent);
                MostrarMensaje($"JSON guardado en: {rutaCompleta}");
            }
            catch (Exception ex)
            {
                MostrarMensaje("Error al guardar el archivo JSON: " + ex.Message);
            }
        }


        /// <summary>
        /// Función simple para extraer productos usando HttpClient directo a la API de Gemini.
        /// Muestra el resultado en TextoExtraido Y LO COPIA AL PORTAPAPELES.
        /// </summary>
        private async Task ExtraerProductosConHttpClientSimple()
        {
            // --- Configuración ---
            string apiKey = "AIzaSyCozZ0wSjZIJVDiflYid71f2d8aaCd21wU";
            if (string.IsNullOrEmpty(apiKey))
            {
                // Comenta/Descomenta esta línea si necesitas poner la key directamente (NO SEGURO)
                // apiKey = "TU_API_KEY_DE_GOOGLE_AI_STUDIO_AQUI";
                if (string.IsNullOrEmpty(apiKey))
                {
                    MostrarMensaje("Error: API Key de Google AI no encontrada. Configura la variable de entorno GOOGLE_API_KEY.");
                    return;
                }
            }
            string modelName = "gemini-1.5-flash-latest";
            string googleApiEndpoint = $"https://generativelanguage.googleapis.com/v1beta/models/{modelName}:generateContent?key={apiKey}";
            // ---------------------

            // 1. Verificar imagen cargada
            if (string.IsNullOrEmpty(imagePath) || !File.Exists(imagePath))
            {
                MostrarMensaje("Por favor, carga una imagen válida primero.");
                return;
            }

            MostrarMensaje("Procesando con HttpClient directo a Google AI...");
            this.Cursor = Cursors.Wait;

            try
            {
                // 2. Leer imagen, convertir a Base64 y obtener MIME type
                byte[] imageBytes = await File.ReadAllBytesAsync(imagePath);
                string imageBase64 = Convert.ToBase64String(imageBytes);
                string mimeType = System.IO.Path.GetExtension(imagePath).ToLowerInvariant() switch
                {
                    ".png" => "image/png",
                    ".jpg" => "image/jpeg",
                    ".jpeg" => "image/jpeg",
                    ".bmp" => "image/bmp",
                    ".webp" => "image/webp",
                    _ => null
                };

                if (mimeType == null)
                {
                    MostrarMensaje($"Formato de imagen no soportado: {System.IO.Path.GetExtension(imagePath)}");
                    this.Cursor = Cursors.Arrow;
                    return;
                }

                // 3. Crear el Prompt (MODIFICADO PARA MEJORAR ASOCIACIÓN)
                string prompt = @"Analiza la imagen de esta factura. Enfócate en la lista de items/productos.
                        Para cada **línea de producto individual** que encuentres en la tabla o lista de items:
                        Extrae el **Código** (que aparece usualmente a la izquierda), la **Descripción**, la **Cantidad**, y el **Precio Unitario** correspondientes a **ESA MISMA LÍNEA**.
                        Asegúrate de asociar correctamente el código con su descripción respectiva de la misma fila.

                        Formato de salida: Dame cada producto en una línea separada, usando exactamente este formato:
                        Codigo: [codigo_extraído], Descripcion: [descripcion_extraída], Cantidad: [cantidad_extraída], Precio Unitario: [precio_unitario_extraído]

                        Instrucciones adicionales:
                        - No incluyas encabezados de tabla, subtotales, impuestos, totales generales ni texto explicativo.
                        - Usa punto (.) como separador decimal para los números (Cantidad, Precio Unitario).
                        - Ignora cualquier línea que no represente un producto o servicio detallado.";

                // 4. Construir el cuerpo JSON de la solicitud
                var requestBodyObject = new
                { /* ... (como estaba antes) ... */
                    contents = new[] { new { parts = new object[] { new { text = prompt }, new { inlineData = new { mimeType = mimeType, data = imageBase64 } } } } }
                };
                string jsonRequestBody = JsonSerializer.Serialize(requestBodyObject);

                // 5. Realizar la llamada HTTP POST
                using var httpClient = new HttpClient();
                using var requestContent = new StringContent(jsonRequestBody, Encoding.UTF8, "application/json");
                HttpResponseMessage response = await httpClient.PostAsync(googleApiEndpoint, requestContent);

                // 6. Leer la respuesta
                string responseBody = await response.Content.ReadAsStringAsync();

                // 7. Procesar la respuesta
                if (response.IsSuccessStatusCode)
                {
                    string extractedText = string.Empty;
                    try
                    {
                        // Parsear JSON para obtener el texto (como estaba antes)
                        using (JsonDocument document = JsonDocument.Parse(responseBody))
                        {
                            if (document.RootElement.TryGetProperty("candidates", out var candidates) && candidates.ValueKind == JsonValueKind.Array && candidates.GetArrayLength() > 0)
                            { /* ... anidado ... */
                                if (candidates[0].TryGetProperty("content", out var content) && content.TryGetProperty("parts", out var parts) && parts.ValueKind == JsonValueKind.Array && parts.GetArrayLength() > 0)
                                { /* ... anidado ... */
                                    if (parts[0].TryGetProperty("text", out var textElement)) { extractedText = textElement.GetString() ?? string.Empty; }
                                }
                            }
                        }

                        if (!string.IsNullOrEmpty(extractedText))
                        {
                            // *** INICIO DE CAMBIOS ***
                            string textoLimpioParaMostrar = extractedText.Trim(); // Texto sin espacios extra
                            string textoConTitulo = "--- Productos Extraídos (HttpClient) ---\n\n" + textoLimpioParaMostrar;

                            // 1. Mostrar en el TextBox
                            TextoExtraido.Text = textoConTitulo;

                            // 2. Copiar el texto LIMPIO al portapapeles
                            try
                            {
                                Clipboard.SetText(textoLimpioParaMostrar);
                                MostrarMensaje("✅ Extracción completada y copiada al portapapeles."); // Mensaje actualizado
                            }
                            catch (Exception exClipboard)
                            {
                                // Informar si falla el copiado, pero el resultado aún se muestra
                                MostrarMensaje($"✅ Extracción completada. Error al copiar: {exClipboard.Message}");
                            }
                            // *** FIN DE CAMBIOS ***
                        }
                        else
                        {
                            // ... (manejo de respuesta inesperada como estaba antes) ...
                            TextoExtraido.Text = "La respuesta de Gemini fue exitosa pero no contenía el texto esperado.\nRespuesta JSON:\n" + responseBody;
                            MostrarMensaje("Respuesta de Gemini inesperada.");
                        }
                    }
                    catch (JsonException jsonEx)
                    {
                        // ... (manejo de error JSON como estaba antes) ...
                        TextoExtraido.Text = "Error al parsear la respuesta JSON de Gemini.\n" + jsonEx.Message + "\nRespuesta recibida:\n" + responseBody;
                        MostrarMensaje("❌ Error parseando JSON de Gemini.");
                    }
                }
                else
                {
                    // ... (manejo de error API como estaba antes) ...
                    TextoExtraido.Text = $"Error de la API de Google AI ({response.StatusCode}):\n{responseBody}";
                    MostrarMensaje($"❌ Error API: {response.StatusCode}");
                }
            }
            catch (HttpRequestException httpEx)
            {
                // ... (manejo de error de red como estaba antes) ...
                MostrarMensaje($"Error de red: {httpEx.Message}");
                TextoExtraido.Text = $"Error de conexión al intentar contactar Google AI:\n{httpEx.Message}";
            }
            catch (Exception ex)
            {
                // ... (manejo de error general como estaba antes) ...
                MostrarMensaje($"Error inesperado: {ex.Message}");
                TextoExtraido.Text = $"Ocurrió un error inesperado:\n{ex.Message}";
            }
            finally
            {
                this.Cursor = Cursors.Arrow; // Restaurar cursor
            }
        }


        private async void ExtraerProductosHttp_Click(object sender, RoutedEventArgs e)
        {
            // Esta línea llama a la función que ya creaste (ExtraerProductosConHttpClientSimple)
            await ExtraerProductosConHttpClientSimple();
        }


    }
}
