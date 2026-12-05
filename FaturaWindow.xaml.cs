using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using SistemaVendas.Models;
using SistemaVendas.Helpers;

namespace SistemaVendas.Views
{
    public partial class FaturaWindow : Window
    {
        private readonly FlowDocument _documentoFatura;

        public FaturaWindow(Venda venda)
        {
            InitializeComponent();

            _documentoFatura = FaturaHelper.GerarFatura(venda);
            VisualizadorFatura.Document = _documentoFatura;
        }

        private void BtnImprimir_Click(object sender, RoutedEventArgs e)
        {
            var dialogoImpressao = new PrintDialog();
            if (dialogoImpressao.ShowDialog() != true) return;

            // Ajusta o documento ao tamanho da área imprimível selecionada
            _documentoFatura.PageWidth = dialogoImpressao.PrintableAreaWidth;
            _documentoFatura.PageHeight = dialogoImpressao.PrintableAreaHeight;

            IDocumentPaginatorSource fonteDocumento = _documentoFatura;
            dialogoImpressao.PrintDocument(fonteDocumento.DocumentPaginator, "Fatura de Venda");

            MessageBox.Show(
                "Se selecionaste a impressora 'Microsoft Print to PDF', o ficheiro PDF já foi guardado na pasta escolhida.",
                "Impressão concluída", MessageBoxButton.OK, MessageBoxImage.Information);
        }

        private void BtnFechar_Click(object sender, RoutedEventArgs e)
        {
            Close();
        }
    }
}
