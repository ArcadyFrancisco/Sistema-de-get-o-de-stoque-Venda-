using System.Linq;
using System.Windows;
using SistemaVendas.Data;
using SistemaVendas.Helpers;

namespace SistemaVendas.Views
{
    public partial class LoginWindow : Window
    {
        public LoginWindow()
        {
            InitializeComponent();
        }

        private void BtnEntrar_Click(object sender, RoutedEventArgs e)
        {
           

            var username = TxtUsername.Text.Trim();
            var password = TxtPassword.Password;

            if (TxtUsername.Text=="" & TxtPassword.Password=="" ) 
            {
                MessageBox.Show("Preencha os Campo","Arcady-2026");

            
            }
            
            using var db = new AppDbContext();
            var hash = SegurancaHelper.CalcularHash(password);

            var utilizador = db.Utilizadores
                .FirstOrDefault(u => u.Username == username && u.PasswordHash == hash && u.Ativo);

            if (utilizador == null)
            {
                TxtErro.Text = "Utilizador ou palavra-passe inválidos.";
                TxtErro.Visibility = Visibility.Visible;
                TxtUsername.Text = "";
                TxtPassword.Password = "";

                return;
                
            }

            var main = new MainWindow(utilizador);
            main.Show();
            Close();
        }
    }
}
