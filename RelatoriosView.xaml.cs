using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using Microsoft.EntityFrameworkCore;
using SistemaVendas.Data;

namespace SistemaVendas.Views
{
    public partial class RelatoriosView : UserControl
    {
        public RelatoriosView()
        {
            InitializeComponent();
            CarregarDados();
        }

        private void CarregarDados()
        {
            using var db = new AppDbContext();

            var hoje = DateTime.Today;
            var vendasHoje = db.Vendas.Where(v => v.Data.Date == hoje).ToList();

            TxtTotalHoje.Text = $"{vendasHoje.Sum(v => v.Total):N2} Kz";
            TxtQtdHoje.Text = vendasHoje.Count.ToString();
            TxtStockBaixo.Text = db.Produtos.Count(p => p.Ativo && p.QuantidadeStock <= p.StockMinimo).ToString();

            GridVendas.ItemsSource = db.Vendas
                .Include(v => v.Cliente)
                .OrderByDescending(v => v.Data)
                .Take(100)
                .ToList();
        }

        private void BtnVerFatura_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button botao && botao.Tag is int vendaId)
            {
                VendaView.AbrirFatura(vendaId);
            }
        }
    }
}
