using System.Linq;
using System.Windows;
using System.Windows.Controls;
using SistemaVendas.Data;
using SistemaVendas.Models;

namespace SistemaVendas.Views
{
    public partial class ClientesView : UserControl
    {
        private int? _clienteSelecionadoId = null;

        public ClientesView()
        {
            InitializeComponent();
            CarregarClientes();
        }

        private void CarregarClientes()
        {
            using var db = new AppDbContext();
            GridClientes.ItemsSource = db.Clientes.OrderBy(c => c.Nome).ToList();
        }

        private void GridClientes_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (GridClientes.SelectedItem is not Cliente cliente) return;

            _clienteSelecionadoId = cliente.Id;
            TxtNome.Text = cliente.Nome;
            TxtNIF.Text = cliente.NIF;
            TxtTelefone.Text = cliente.Telefone;
            TxtEmail.Text = cliente.Email;
            TxtEndereco.Text = cliente.Endereco;
        }

        private void BtnNovo_Click(object sender, RoutedEventArgs e)
        {
            _clienteSelecionadoId = null;
            TxtNome.Text = "";
            TxtNIF.Text = "";
            TxtTelefone.Text = "";
            TxtEmail.Text = "";
            TxtEndereco.Text = "";
            GridClientes.SelectedItem = null;
        }

        private void BtnGuardar_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(TxtNome.Text))
            {
                MessageBox.Show("O nome do cliente é obrigatório.", "Aviso",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            using var db = new AppDbContext();

            if (_clienteSelecionadoId.HasValue)
            {
                var cliente = db.Clientes.Find(_clienteSelecionadoId.Value);
                cliente.Nome = TxtNome.Text.Trim();
                cliente.NIF = TxtNIF.Text.Trim();
                cliente.Telefone = TxtTelefone.Text.Trim();
                cliente.Email = TxtEmail.Text.Trim();
                cliente.Endereco = TxtEndereco.Text.Trim();
            }
            else
            {
                db.Clientes.Add(new Cliente
                {
                    Nome = TxtNome.Text.Trim(),
                    NIF = TxtNIF.Text.Trim(),
                    Telefone = TxtTelefone.Text.Trim(),
                    Email = TxtEmail.Text.Trim(),
                    Endereco = TxtEndereco.Text.Trim()
                });
            }

            db.SaveChanges();
            CarregarClientes();
            BtnNovo_Click(sender, e);
        }

        private void BtnEliminar_Click(object sender, RoutedEventArgs e)
        {
            if (!_clienteSelecionadoId.HasValue)
            {
                MessageBox.Show("Selecione um cliente para eliminar.", "Aviso",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            var resultado = MessageBox.Show("Tem a certeza que deseja eliminar este cliente?",
                "Confirmar", MessageBoxButton.YesNo, MessageBoxImage.Question);
            if (resultado != MessageBoxResult.Yes) return;

            using var db = new AppDbContext();
            var cliente = db.Clientes.Find(_clienteSelecionadoId.Value);
            db.Clientes.Remove(cliente);
            db.SaveChanges();

            CarregarClientes();
            BtnNovo_Click(sender, e);
        }
    }
}
