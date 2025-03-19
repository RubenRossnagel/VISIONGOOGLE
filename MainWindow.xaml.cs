using System.Windows.Controls;  // Para Image de WPF
using Google.Cloud.Vision.V1;   // Para Image de Google Cloud Vision
using System.Windows.Media.Imaging;  // Para trabajar con imágenes en WPF
using System.Windows.Shapes;
using System.IO;
using System.Windows.Media;
using System.Windows.Input;
using System;
using System.Collections.Generic;
using Microsoft.Win32;
using System.Windows;
using Drawing = System.Drawing; // Alias para System.Drawing

namespace VISIONGOOGLE
{
    public partial class MainWindow : Window
    {
        private ImageAnnotatorClient visionClient;
        private List<Tuple<Rectangle, string>> detectedTextAreas;
        private double scale = 1; // Variable para manejar la escala de la imagen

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

        private void DibujarRecuadro(BoundingPoly boundingBox, IEnumerable<Paragraph> paragraphs)
        {
            if (boundingBox?.Vertices == null || boundingBox.Vertices.Count < 4)
                return;

            // Obtener las coordenadas del BoundingBox
            var vertices = boundingBox.Vertices;
            double x = vertices[0].X;
            double y = vertices[0].Y;
            double width = vertices[1].X - vertices[0].X;
            double height = vertices[2].Y - vertices[1].Y;

            // Crear el rectángulo
            Rectangle rect = new Rectangle
            {
                Width = width,
                Height = height,
                Stroke = Brushes.Red,
                StrokeThickness = 2,
                Fill = new SolidColorBrush(Color.FromArgb(50, 255, 0, 0)),
                Cursor = Cursors.Hand
            };

            // Establecer la posición del rectángulo en el Canvas
            Canvas.SetLeft(rect, x);
            Canvas.SetTop(rect, y);

            // Obtener el texto contenido en este bloque
            string texto = "";
            foreach (var paragraph in paragraphs)
            {
                foreach (var word in paragraph.Words)
                {
                    foreach (var symbol in word.Symbols)
                    {
                        texto += symbol.Text;
                    }
                    texto += " ";
                }
                texto += "\n";
            }

            // Asociar el evento MouseEnter para mostrar información
            rect.MouseEnter += (sender, e) =>
            {
                MostrarMensaje($"Texto detectado:\n{texto}");
            };

            // Asociar el evento MouseLeave para limpiar la información
            rect.MouseLeave += (sender, e) =>
            {
                TextoExtraido.Text = "";
            };

            // Añadir el rectángulo al Canvas
            ImagenCanvas.Children.Add(rect);
            detectedTextAreas.Add(new Tuple<Rectangle, string>(rect, texto));
        }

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
        private void Window_PreviewMouseWheel(object sender, MouseWheelEventArgs e)
        {
            // Verificar si la tecla Ctrl está presionada
            if (Keyboard.IsKeyDown(Key.LeftCtrl) || Keyboard.IsKeyDown(Key.RightCtrl))
            {
                // Ajustar la escala de la imagen según el movimiento del scroll
                if (e.Delta > 0) // Scroll hacia arriba (acercar)
                {
                    scale += 0.1;
                }
                else if (e.Delta < 0) // Scroll hacia abajo (alejar)
                {
                    scale -= 0.1;
                }

                // Limitar el rango de escalado
                scale = Math.Max(0.1, Math.Min(3, scale));

                // Aplicar la escala a la imagen utilizando RenderTransform
                var scaleTransform = new ScaleTransform(scale, scale);
                ImagenCargada.RenderTransform = scaleTransform;
            }
        }
    }
}
