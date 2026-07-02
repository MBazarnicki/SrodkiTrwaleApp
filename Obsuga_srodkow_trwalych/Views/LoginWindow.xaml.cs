using System.Data.SqlClient;
using System.Windows;

namespace SrodkiTrwaleApp
{
    public partial class LoginWindow : Window
    {
        private string connectionString = @"Server=.\SQLEXPRESS;Database=ObslugaSrodkowTrwalych;Trusted_Connection=True;TrustServerCertificate=True;";

        public LoginWindow() => InitializeComponent();

        private void BtnLogin_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                using (SqlConnection conn = new SqlConnection(connectionString))
                {
                    conn.Open();
                    string query = "SELECT COUNT(*) FROM Pracownicy WHERE Imie = @Imie AND Nazwisko = @Nazw";
                    using (SqlCommand cmd = new SqlCommand(query, conn))
                    {
                        // txtUser to teraz Imie, txtPass to teraz Nazwisko
                        cmd.Parameters.AddWithValue("@Imie", txtUser.Text);
                        cmd.Parameters.AddWithValue("@Nazw", txtPass.Password);

                        int count = (int)cmd.ExecuteScalar();
                        if (count > 0)
                        {
                            MainWindow main = new MainWindow();
                            main.Show();
                            this.Close();
                        }
                        else
                        {
                            MessageBox.Show("Niepoprawne Imię lub Nazwisko!", "Błąd logowania", MessageBoxButton.OK, MessageBoxImage.Error);
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Błąd: " + ex.Message);
            }
        }
    }
}