using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using OpenCvSharp.WpfExtensions;
using SistemaVendas.Services;
using ZXing;
using ZXing.Common;
// Aliases para evitar conflito entre OpenCvSharp.Window e System.Windows.Window
using Mat = OpenCvSharp.Mat;
using VideoCapture = OpenCvSharp.VideoCapture;
using VideoCaptureAPIs = OpenCvSharp.VideoCaptureAPIs;

namespace SistemaVendas.Views
{
    /// <summary>
    /// Janela que mostra a câmara e fecha automaticamente quando lê um código.
    /// Uso:
    ///   var jan = new BarcodeCameraWindow { Owner = this };
    ///   if (jan.ShowDialog() == true) { string codigo = jan.CodigoLido; }
    /// </summary>
    public partial class BarcodeCameraWindow : Window
    {
        private CancellationTokenSource _cts;

        public string CodigoLido { get; private set; }

        /// <summary>0 = primeira câmara do computador.</summary>
        public int IndiceCamara { get; set; } = 0;

        public BarcodeCameraWindow()
        {
            InitializeComponent();
            Loaded += (_, __) => Iniciar();
        }

        private void Iniciar()
        {
            _cts = new CancellationTokenSource();
            CancellationToken token = _cts.Token;
            Task.Run(() => Capturar(token));
        }

        private void Capturar(CancellationToken token)
        {
            var leitor = new BarcodeReaderGeneric
            {
                AutoRotate = true,
                Options = new DecodingOptions
                {
                    TryHarder = true,
                    PossibleFormats = new List<BarcodeFormat>
                    {
                        BarcodeFormat.EAN_13, BarcodeFormat.EAN_8,
                        BarcodeFormat.UPC_A,  BarcodeFormat.UPC_E,
                        BarcodeFormat.CODE_128, BarcodeFormat.CODE_39
                    }
                }
            };

            try
            {
                using (var captura = new VideoCapture(IndiceCamara, VideoCaptureAPIs.DSHOW))
                using (var frame = new Mat())
                {
                    if (!captura.IsOpened())
                    {
                        MostrarEstado("Não foi possível abrir a câmara. Verifique se está ligada e não está a ser usada por outro programa." );
                        return;
                    }

                    MostrarEstado("Aponte o código de barras para a câmara..." );
                    int contador = 0;

                    while (!token.IsCancellationRequested)
                    {
                        if (!captura.Read(frame) || frame.Empty())
                        {
                            Thread.Sleep(30);
                            continue;
                        }

                        var imagem = BitmapSourceConverter.ToBitmapSource(frame);
                        imagem.Freeze();
                        Dispatcher.BeginInvoke(new Action(() => imgCamara.Source = imagem));

                        // Descodifica 1 em cada 3 fotogramas (mais leve para o processador)
                        if (++contador % 3 != 0) continue;

                        string codigo = Descodificar(leitor, frame);
                        if (codigo != null && BarcodeValidator.EhValido(codigo))
                        {
                            Dispatcher.Invoke(() =>
                            {
                                if (token.IsCancellationRequested) return;
                                CodigoLido = BarcodeValidator.Normalizar(codigo);
                                DialogResult = true;
                            });
                            return;
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                MostrarEstado("Erro na câmara: " + ex.Message);
            }
        }

        private static string Descodificar(BarcodeReaderGeneric leitor, Mat frame)
        {
            int largura = frame.Width;
            int altura = frame.Height;
            var bytes = new byte[largura * altura * 3]; // BGR, 3 canais
            Marshal.Copy(frame.Data, bytes, 0, bytes.Length);

            var fonte = new RGBLuminanceSource(bytes, largura, altura,
                RGBLuminanceSource.BitmapFormat.BGR24);
            return leitor.Decode(fonte)?.Text;
        }

        private void MostrarEstado(string texto)
        {
            Dispatcher.BeginInvoke(new Action(() => txtEstado.Text = texto));
        }

        private void Cancelar_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
        }

        private void Window_Closing(object sender, System.ComponentModel.CancelEventArgs e)
        {
            _cts?.Cancel(); // o ciclo termina e liberta a câmara sozinho
        }
    }
}
