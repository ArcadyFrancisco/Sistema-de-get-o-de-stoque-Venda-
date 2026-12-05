using System.Linq;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using Microsoft.EntityFrameworkCore;
using Microsoft.Win32;
using SistemaVendas.Data;
using SistemaVendas.Models;
using SistemaVendas.Services;

namespace SistemaVendas.Views
{
    public partial class ProdutosView : UserControl
    {
        private int? _produtoSelecionadoId = null;
        private BarcodeScannerListener _scanner;

        public ProdutosView()
        {
            InitializeComponent();
            CarregarCategorias();
            CarregarProdutos();

            // Leitura de código de barras: ativa/desativa o leitor USB com o ecrã
            Loaded += ProdutosView_Loaded;
            Unloaded += ProdutosView_Unloaded;
        }

        // ===== LEITURA DE CÓDIGO DE BARRAS =====

        private void ProdutosView_Loaded(object sender, RoutedEventArgs e)
        {
            if (_scanner != null) return;

            var janela = Window.GetWindow(this);
            if (janela == null) return;

            _scanner = new BarcodeScannerListener(janela);
            _scanner.CodigoLido += ProcessarCodigo;
        }

        private void ProdutosView_Unloaded(object sender, RoutedEventArgs e)
        {
            _scanner?.Dispose();
            _scanner = null;
        }

        /// <summary>
        /// Código lido pelo leitor USB ou pela câmara:
        ///  - se já existir um produto com esse código, seleciona-o para edição;
        ///  - caso contrário, preenche o campo "Código de barras".
        /// </summary>
        private void ProcessarCodigo(string codigo)
        {
            codigo = BarcodeValidator.Normalizar(codigo);

            Produto existente;
            using (var db = new AppDbContext())
            {
                existente = db.Produtos.FirstOrDefault(p => p.Ativo && p.CodigoBarras == codigo);
            }

            if (existente != null && existente.Id != _produtoSelecionadoId)
            {
                var naLista = GridProdutos.Items.Cast<Produto>().FirstOrDefault(p => p.Id == existente.Id);
                if (naLista != null)
                {
                    GridProdutos.SelectedItem = naLista;
                    GridProdutos.ScrollIntoView(naLista);
                }

                System.Media.SystemSounds.Asterisk.Play();
                MostrarLeitura($"Este código já existe: {existente.Nome} — selecionado para edição.", false);
                return;
            }

            TxtCodigoBarras.Text = codigo;
            System.Media.SystemSounds.Asterisk.Play();

            if (BarcodeValidator.EhValido(codigo))
                MostrarLeitura($"✓ Código lido: {codigo}", false);
            else
                MostrarLeitura($"⚠ Código lido ({codigo}) com dígito de controlo inválido — confirme.", true);

            if (string.IsNullOrWhiteSpace(TxtNome.Text))
                TxtNome.Focus();
        }

        private void MostrarLeitura(string texto, bool aviso)
        {
            TxtLeitura.Text = texto;
            TxtLeitura.Foreground = aviso
                ? System.Windows.Media.Brushes.Firebrick
                : System.Windows.Media.Brushes.SeaGreen;
        }

        private void BtnCamara_Click(object sender, RoutedEventArgs e)
        {
            var janela = new BarcodeCameraWindow { Owner = Window.GetWindow(this) };
            if (janela.ShowDialog() == true)
                ProcessarCodigo(janela.CodigoLido);
        }

        private void CarregarCategorias()
        {
            using var db = new AppDbContext();
            CmbCategoria.ItemsSource = db.Categorias.OrderBy(c => c.Nome).ToList();
        }

        private void CarregarProdutos()
        {
            using var db = new AppDbContext();
            GridProdutos.ItemsSource = db.Produtos
                .Include(p => p.Categoria)
                .Where(p => p.Ativo)
                .OrderBy(p => p.Nome)
                .ToList();
        }

        private void GridProdutos_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (GridProdutos.SelectedItem is not Produto produto) return;

            _produtoSelecionadoId = produto.Id;
            TxtNome.Text = produto.Nome;
            TxtCodigoBarras.Text = produto.CodigoBarras;
            TxtPrecoCompra.Text = produto.PrecoCompra.ToString();
            TxtPrecoVenda.Text = produto.PrecoVenda.ToString();
            TxtStock.Text = produto.QuantidadeStock.ToString();
            TxtStockMinimo.Text = produto.StockMinimo.ToString();

            var categoria = (CmbCategoria.ItemsSource as System.Collections.Generic.List<Categoria>)
                ?.FirstOrDefault(c => c.Id == produto.CategoriaId);
            CmbCategoria.SelectedItem = categoria;
        }

        private void BtnNovo_Click(object sender, RoutedEventArgs e)
        {
            _produtoSelecionadoId = null;
            TxtNome.Text = "";
            TxtCodigoBarras.Text = "";
            TxtPrecoCompra.Text = "";
            TxtPrecoVenda.Text = "";
            TxtStock.Text = "";
            TxtStockMinimo.Text = "5";
            CmbCategoria.SelectedItem = null;
            GridProdutos.SelectedItem = null;
        }

        private void BtnGuardar_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(TxtNome.Text))
            {
                MessageBox.Show("O nome do produto é obrigatório.", "Aviso",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            decimal.TryParse(TxtPrecoCompra.Text, out var precoCompra);
            decimal.TryParse(TxtPrecoVenda.Text, out var precoVenda);
            int.TryParse(TxtStock.Text, out var stock);
            int.TryParse(TxtStockMinimo.Text, out var stockMinimo);
            var categoria = CmbCategoria.SelectedItem as Categoria;

            using var db = new AppDbContext();

            var codigoDigitado = TxtCodigoBarras.Text.Trim();
            if (codigoDigitado.Length > 0)
            {
                int idAtual = _produtoSelecionadoId ?? 0;
                bool duplicado = db.Produtos.Any(p =>
                    p.Ativo && p.CodigoBarras == codigoDigitado && p.Id != idAtual);

                if (duplicado)
                {
                    MessageBox.Show("Já existe outro produto com este código de barras.", "Aviso",
                        MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                if (!BarcodeValidator.EhValido(codigoDigitado))
                {
                    var continuar = MessageBox.Show(
                        "O código de barras parece inválido (dígito de controlo incorreto).\nGuardar mesmo assim?",
                        "Confirmar", MessageBoxButton.YesNo, MessageBoxImage.Question);
                    if (continuar != MessageBoxResult.Yes) return;
                }
            }

            if (_produtoSelecionadoId.HasValue)
            {
                var produto = db.Produtos.Find(_produtoSelecionadoId.Value);
                produto.Nome = TxtNome.Text.Trim();
                produto.CodigoBarras = TxtCodigoBarras.Text.Trim();
                produto.PrecoCompra = precoCompra;
                produto.PrecoVenda = precoVenda;
                produto.QuantidadeStock = stock;
                produto.StockMinimo = stockMinimo;
                produto.CategoriaId = categoria?.Id ?? produto.CategoriaId;
            }
            else
            {
                db.Produtos.Add(new Produto
                {
                    Nome = TxtNome.Text.Trim(),
                    CodigoBarras = TxtCodigoBarras.Text.Trim(),
                    PrecoCompra = precoCompra,
                    PrecoVenda = precoVenda,
                    QuantidadeStock = stock,
                    StockMinimo = stockMinimo,
                    CategoriaId = categoria?.Id ?? db.Categorias.First().Id
                });
            }

            db.SaveChanges();
            CarregarProdutos();
            BtnNovo_Click(sender, e);
        }

        private void BtnEliminar_Click(object sender, RoutedEventArgs e)
        {
            if (!_produtoSelecionadoId.HasValue)
            {
                MessageBox.Show("Selecione um produto para eliminar.", "Aviso",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            var resultado = MessageBox.Show("Tem a certeza que deseja eliminar este produto?",
                "Confirmar", MessageBoxButton.YesNo, MessageBoxImage.Question);
            if (resultado != MessageBoxResult.Yes) return;

            using var db = new AppDbContext();
            var produto = db.Produtos.Find(_produtoSelecionadoId.Value);
            produto.Ativo = false; // eliminação lógica (soft delete)
            db.SaveChanges();

            CarregarProdutos();
            BtnNovo_Click(sender, e);
        }

        private void BtnImportar_Click(object sender, RoutedEventArgs e)
        {
            var dialog = new OpenFileDialog
            {
                Title = "Selecionar ficheiro de produtos",
                Filter = "Ficheiros suportados (*.xlsx;*.csv)|*.xlsx;*.csv|Excel (*.xlsx)|*.xlsx|CSV (*.csv)|*.csv"
            };

            if (dialog.ShowDialog() != true) return;

            ResultadoImportacao resultado;
            try
            {
                resultado = ImportacaoProdutosService.ImportarProdutos(dialog.FileName);
            }
            catch (System.Exception ex)
            {
                MessageBox.Show($"Não foi possível ler o ficheiro:\n{ex.Message}", "Erro na importação",
                    MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            var mensagem = new StringBuilder();
            mensagem.AppendLine($"Produtos inseridos: {resultado.Inseridos}");
            mensagem.AppendLine($"Produtos atualizados: {resultado.Atualizados}");

            if (resultado.Erros.Any())
            {
                mensagem.AppendLine();
                mensagem.AppendLine($"Avisos/erros ({resultado.Erros.Count}):");
                foreach (var erro in resultado.Erros.Take(15))
                    mensagem.AppendLine($"• {erro}");

                if (resultado.Erros.Count > 15)
                    mensagem.AppendLine($"... e mais {resultado.Erros.Count - 15} aviso(s).");
            }

            MessageBox.Show(mensagem.ToString(), "Importação concluída",
                MessageBoxButton.OK,
                resultado.Erros.Any() ? MessageBoxImage.Warning : MessageBoxImage.Information);

            CarregarCategorias();
            CarregarProdutos();
        }
    }
}
