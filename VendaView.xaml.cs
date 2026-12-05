using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using Microsoft.EntityFrameworkCore;
using SistemaVendas.Data;
using SistemaVendas.Models;
using SistemaVendas.Services;

namespace SistemaVendas.Views
{
    public partial class VendaView : UserControl
    {
        private class ClienteItem
        {
            public int Id { get; set; }
            public string Nome { get; set; }
            public override string ToString() => Nome;
        }
        private readonly Utilizador _utilizadorAtual;
        private readonly ObservableCollection<ItemVenda> _carrinho = new();
        private BarcodeScannerListener _scanner;

        public VendaView(Utilizador utilizadorAtual)
        {
            InitializeComponent();
            _utilizadorAtual = utilizadorAtual;

            GridCarrinho.ItemsSource = _carrinho;
            GridCarrinho.CellEditEnding += GridCarrinho_CellEditEnding;

            CarregarProdutos();
            CarregarClientes();

            // Leitura de código de barras: ativa/desativa o leitor USB com o ecrã
            Loaded += VendaView_Loaded;
            Unloaded += VendaView_Unloaded;
        }

        // ===== LEITURA DE CÓDIGO DE BARRAS =====

        private void VendaView_Loaded(object sender, RoutedEventArgs e)
        {
            if (_scanner != null) return;

            // Escuta a janela inteira, para o leitor funcionar mesmo com o foco noutro controlo
            var janela = Window.GetWindow(this);
            if (janela == null) return;

            _scanner = new BarcodeScannerListener(janela);
            _scanner.CodigoLido += ProcessarCodigo;
            TxtPesquisa.Focus();
        }

        private void VendaView_Unloaded(object sender, RoutedEventArgs e)
        {
            _scanner?.Dispose();
            _scanner = null;
        }

        /// <summary>
        /// Chamado quando o leitor USB ou a câmara devolvem um código.
        /// Procura o produto pelo código de barras e adiciona-o ao carrinho.
        /// </summary>
        private void ProcessarCodigo(string codigo)
        {
            codigo = BarcodeValidator.Normalizar(codigo);

            Produto produto;
            using (var db = new AppDbContext())
            {
                produto = db.Produtos.FirstOrDefault(p => p.Ativo && p.CodigoBarras == codigo);
            }

            if (produto == null)
            {
                System.Media.SystemSounds.Hand.Play();
                MostrarLeitura(BarcodeValidator.EhValido(codigo)
                    ? $"✗ Produto não encontrado: {codigo}"
                    : $"✗ Leitura inválida: {codigo} — tente ler novamente", true);
                return;
            }

            AdicionarAoCarrinho(produto);
            System.Media.SystemSounds.Asterisk.Play();
            MostrarLeitura($"✓ {produto.Nome} adicionado ao carrinho", false);
        }

        private void MostrarLeitura(string texto, bool erro)
        {
            TxtLeitura.Text = texto;
            TxtLeitura.Foreground = erro
                ? System.Windows.Media.Brushes.Firebrick
                : System.Windows.Media.Brushes.SeaGreen;
        }

        private void BtnCamara_Click(object sender, RoutedEventArgs e)
        {
            var janela = new BarcodeCameraWindow { Owner = Window.GetWindow(this) };
            if (janela.ShowDialog() == true)
                ProcessarCodigo(janela.CodigoLido);
        }

        private void CarregarProdutos(string filtro = null)
        {
            using var db = new AppDbContext();
            var query = db.Produtos.Where(p => p.Ativo);

            if (!string.IsNullOrWhiteSpace(filtro))
            {
                query = query.Where(p =>
                    p.Nome.Contains(filtro) || p.CodigoBarras.Contains(filtro));
            }

            GridProdutos.ItemsSource = query.OrderBy(p => p.Nome).ToList();
        }

        private void CarregarClientes()
        {
            using var db = new AppDbContext();
            var clientes = db.Clientes
                             .Select(c => new ClienteItem { Id = c.Id, Nome = c.Nome })
                             .OrderBy(c => c.Nome)
                             .ToList();

            clientes.Insert(0, new ClienteItem { Id = 0, Nome = "Consumidor final" });
            CmbCliente.ItemsSource = clientes;
            CmbCliente.SelectedIndex = 0;
        }

        private void TxtPesquisa_TextChanged(object sender, TextChangedEventArgs e)
        {
            CarregarProdutos(TxtPesquisa.Text.Trim());
        }

        private void GridProdutos_MouseDoubleClick(object sender, MouseButtonEventArgs e)
        {
            if (GridProdutos.SelectedItem is Produto produto)
                AdicionarAoCarrinho(produto);
        }

        private void AdicionarAoCarrinho(Produto produto)
        {
            if (produto.QuantidadeStock <= 0)
            {
                MessageBox.Show("Este produto não tem stock disponível.", "ArcadyApp-2026",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            var itemExistente = _carrinho.FirstOrDefault(i => i.ProdutoId == produto.Id);
            if (itemExistente != null)
            {
                if (itemExistente.Quantidade + 1 > produto.QuantidadeStock)
                {
                    MessageBox.Show("Quantidade solicitada excede o stock disponível.", "ArcadyApp-2026",
                        MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }
                itemExistente.Quantidade++;
            }
            else
            {
                _carrinho.Add(new ItemVenda
                {
                    ProdutoId = produto.Id,
                    Produto = produto,
                    Quantidade = 1,
                    PrecoUnitario = produto.PrecoVenda
                });
            }

            GridCarrinho.Items.Refresh();
            AtualizarTotal();
        }

        private void GridCarrinho_CellEditEnding(object sender, DataGridCellEditEndingEventArgs e)
        {
            Dispatcher.BeginInvoke(new Action(() =>
            {
                GridCarrinho.Items.Refresh();
                AtualizarTotal();
            }));
        }

        private void TxtDesconto_TextChanged(object sender, TextChangedEventArgs e)
        {
            AtualizarTotal();
        }

        private void AtualizarTotal()
        {
            // Guarda de segurança: o TextChanged do TxtDesconto pode disparar
            // durante o InitializeComponent(), antes de TxtTotal estar atribuído.
            if (TxtTotal == null) return;

            var subtotal = _carrinho.Sum(i => i.Subtotal);
            decimal.TryParse(TxtDesconto?.Text, out var desconto);
            var total = Math.Max(0, subtotal - desconto);
            TxtTotal.Text = $"Total: {total:N2} Kz";
        }

        private void BtnLimparCarrinho_Click(object sender, RoutedEventArgs e)
        {
            _carrinho.Clear();
            TxtDesconto.Text = "0";
            AtualizarTotal();
        }

        private void BtnFinalizarVenda_Click(object sender, RoutedEventArgs e)
        {
            if (!_carrinho.Any())
            {
                MessageBox.Show("Adicione pelo menos um produto ao carrinho.", "ArcadyApp-2026",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            decimal.TryParse(TxtDesconto.Text, out var desconto);
            var subtotal = _carrinho.Sum(i => i.Subtotal);
            var total = Math.Max(0, subtotal - desconto);

            var cliente = CmbCliente.SelectedItem as Cliente;
            var formaPagamento = (CmbPagamento.SelectedItem as ComboBoxItem)?.Content?.ToString() ?? "Dinheiro";

            using var db = new AppDbContext();

            var venda = new Venda
            {
                Data = DateTime.Now,
                ClienteId = (cliente != null && cliente.Id != 0) ? cliente.Id : null,
                UtilizadorId = _utilizadorAtual.Id,
                Desconto = desconto,
                Total = total,
                FormaPagamento = formaPagamento
            };

            foreach (var item in _carrinho)
            {
                var produtoDb = db.Produtos.Find(item.ProdutoId);
                if (produtoDb == null || produtoDb.QuantidadeStock < item.Quantidade)
                {
                    MessageBox.Show($"Stock insuficiente para '{item.Produto.Nome}'.", "ArcadyApp-2026",
                        MessageBoxButton.OK, MessageBoxImage.Error);
                    return;
                }

                produtoDb.QuantidadeStock -= item.Quantidade;

                venda.Itens.Add(new ItemVenda
                {
                    ProdutoId = item.ProdutoId,
                    Quantidade = item.Quantidade,
                    PrecoUnitario = item.PrecoUnitario
                });
            }

            db.Vendas.Add(venda);
            db.SaveChanges();

            var resposta = MessageBox.Show(
                $"Venda #{venda.Id} registada com sucesso!\nTotal: {total:N2} Kz\n\nDeseja emitir a fatura/recibo agora?",
                "Venda concluída", MessageBoxButton.YesNo, MessageBoxImage.Information);

            if (resposta == MessageBoxResult.Yes)
            {
                AbrirFatura(venda.Id);
            }

            _carrinho.Clear();
            TxtDesconto.Text = "0";
            AtualizarTotal();
            CarregarProdutos();
        }

        /// <summary>
        /// Recarrega a venda com todos os dados relacionados (itens, produtos,
        /// cliente e utilizador) e abre a janela de fatura/recibo.
        /// </summary>
        public static void AbrirFatura(int vendaId)
        {
            using var db = new AppDbContext();

            var vendaCompleta = db.Vendas
                .Include(v => v.Cliente)
                .Include(v => v.Utilizador)
                .Include(v => v.Itens)
                    .ThenInclude(i => i.Produto)
                .FirstOrDefault(v => v.Id == vendaId);

            if (vendaCompleta == null)
            {
                MessageBox.Show("Não foi possível encontrar os dados desta venda.", "ArcadyApp-2026",
                    MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            var janelaFatura = new FaturaWindow(vendaCompleta);
            janelaFatura.Show();
        }
    }
}
