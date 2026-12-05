using System;
using System.Windows;
using System.Windows.Media;
using System.Linq;
using SistemaVendas.Models;
using SistemaVendas.Helpers;

namespace SistemaVendas.Views
{
    public partial class MainWindow : Window
    {
        private readonly Utilizador _utilizadorAtual;

        public MainWindow(Utilizador utilizador)
        {
            InitializeComponent();
            _utilizadorAtual = utilizador;
            TxtUtilizadorLogado.Text = $"Sessão: {utilizador.Nome} ({utilizador.Perfil})";

            // Registrar utilizador actual no helper de autorização
            Helpers.AuthHelper.CurrentUser = utilizador;

            // Ecrã inicial: módulo de vendas
            ConteudoPrincipal.Content = new VendaView(_utilizadorAtual);

            // Aplicar restrições por perfil (se não for Admin, limitar UI apenas às ações de venda)
            ApplyRoleRestrictions();
        }

        private void ApplyRoleRestrictions()
        {
            if (_utilizadorAtual == null) return;
            if (Helpers.AuthHelper.IsInPerfil(_utilizadorAtual, "Admin")) return; // Admin tem acesso total

            // Para perfis não-admin (ex.: Operador) desabilitamos controles que não estejam relacionados com Vendas.
            // Estamos a procurar Buttons e MenuItems e desabilitar aqueles cujo texto/nome não contenha "Venda".
            try
            {
                this.Dispatcher.BeginInvoke(new Action(() =>
                {
                    DisableNonSalesControls(this);
                }));
            }
            catch
            {
                // silenciar falhas para não bloquear UI
            }
        }

        private void DisableNonSalesControls(DependencyObject parent)
        {
            if (parent == null) return;

            var allowedKeywords = new[] { "Venda", "Vendas", "Cliente", "Clientes", "Terminar", "Sessão", "Sair", "Logout" };
            var count = VisualTreeHelper.GetChildrenCount(parent);
            for (int i = 0; i < count; i++)
            {
                var child = VisualTreeHelper.GetChild(parent, i);
                if (child is System.Windows.Controls.Button btn)
                {
                    var text = (btn.Content ?? string.Empty).ToString();
                    var name = btn.Name ?? string.Empty;
                    bool allow = allowedKeywords.Any(k => text.Contains(k, StringComparison.OrdinalIgnoreCase) || name.Contains(k, StringComparison.OrdinalIgnoreCase));
                    if (!allow)
                    {
                        btn.IsEnabled = false;
                    }
                }
                else if (child is System.Windows.Controls.MenuItem mi)
                {
                    var text = (mi.Header ?? string.Empty).ToString();
                    var name = mi.Name ?? string.Empty;
                    bool allow = allowedKeywords.Any(k => text.Contains(k, StringComparison.OrdinalIgnoreCase) || name.Contains(k, StringComparison.OrdinalIgnoreCase));
                    if (!allow)
                    {
                        mi.IsEnabled = false;
                    }
                }

                // Recorrer recursivamente
                DisableNonSalesControls(child);
            }
        }

        private void BtnMenuVenda_Click(object sender, RoutedEventArgs e)
        {
            ConteudoPrincipal.Content = new VendaView(_utilizadorAtual);
        }

        private void BtnMenuProdutos_Click(object sender, RoutedEventArgs e)
        {
            ConteudoPrincipal.Content = new ProdutosView();
        }

        private void BtnMenuClientes_Click(object sender, RoutedEventArgs e)
        {
            ConteudoPrincipal.Content = new ClientesView();
        }

        private void BtnMenuRelatorios_Click(object sender, RoutedEventArgs e)
        {
            ConteudoPrincipal.Content = new RelatoriosView();
        }

        private void BtnLogout_Click(object sender, RoutedEventArgs e)
        {
            if (MessageBox.Show("Prentendes sair do Sistema?", "Arcadyapp-2026", MessageBoxButton.YesNo, MessageBoxImage.Question) == MessageBoxResult.Yes)
            {

                var login = new LoginWindow();
                login.Show();
                Close();



            }
        }
    }
}
