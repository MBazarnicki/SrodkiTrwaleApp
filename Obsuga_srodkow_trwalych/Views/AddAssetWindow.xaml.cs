using System;
using System.Data.SqlClient;
using System.Windows;
using System.Windows.Controls;
using SrodkiTrwaleApp.Models;

namespace SrodkiTrwaleApp
{
    public partial class AddAssetWindow : Window
    {
        private string connectionString = @"Server=.\SQLEXPRESS;Database=ObslugaSrodkowTrwalych;Trusted_Connection=True;TrustServerCertificate=True;";

        // Zmienna przechowująca ID sprzętu, jeśli jesteśmy w trybie EDYCJI
        private int? _idEdytowanegoSprzetu = null;

        // 1. Konstruktor używany przy DODAWANIU NOWEGO sprzętu
        public AddAssetWindow()
        {
            InitializeComponent();
            dpDataZakupu.SelectedDate = DateTime.Now;
        }

        // 2. Konstruktor używany przy EDYCJI sprzętu (przyjmuje obiekt z tabeli)
        public AddAssetWindow(SrodekTrwaly srodekDoEdycji)
        {
            InitializeComponent();

            // Zmiana tekstów w oknie, żeby użytkownik wiedział, że edytuje
            this.Title = "Edytuj sprzęt";
            btnZapisz.Content = "Aktualizuj";

            // Zapisujemy ID edytowanego sprzętu
            _idEdytowanegoSprzetu = srodekDoEdycji.SrodekTrwalyID;

            // Wypełnienie formularza danymi z bazy
            txtNrInwentarzowy.Text = srodekDoEdycji.NrInwentarzowy;
            txtNazwa.Text = srodekDoEdycji.Nazwa;
            txtWartosc.Text = srodekDoEdycji.Wartosc.ToString();
            dpDataZakupu.SelectedDate = srodekDoEdycji.DataZakupu;

            UstawWartoscWComboBox(cmbKategoria, srodekDoEdycji.Kategoria);
            UstawWartoscWComboBox(cmbStatus, srodekDoEdycji.Status);
        }

        // Pomocnicza metoda do wybierania odpowiedniej opcji z listy rozwijanej
        private void UstawWartoscWComboBox(ComboBox cmb, string szukanaWartosc)
        {
            foreach (ComboBoxItem item in cmb.Items)
            {
                if (item.Content.ToString() == szukanaWartosc)
                {
                    cmb.SelectedItem = item;
                    break;
                }
            }
        }

        private void BtnZapisz_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(txtNrInwentarzowy.Text) || string.IsNullOrWhiteSpace(txtNazwa.Text))
            {
                MessageBox.Show("Numer inwentarzowy i nazwa są obowiązkowe!", "Błąd walidacji", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (!decimal.TryParse(txtWartosc.Text, out decimal parsedWartosc))
            {
                MessageBox.Show("Wprowadź poprawną wartość liczbową (np. 1200,50).", "Błąd", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            string kategoria = (cmbKategoria.SelectedItem as ComboBoxItem)?.Content?.ToString();
            string status = (cmbStatus.SelectedItem as ComboBoxItem)?.Content?.ToString();
            DateTime dataZakupu = dpDataZakupu.SelectedDate ?? DateTime.Now;

            try
            {
                using (SqlConnection conn = new SqlConnection(connectionString))
                {
                    conn.Open();
                    string query;

                    // Decyzja: INSERT (Dodawanie) czy UPDATE (Edycja)?
                    if (_idEdytowanegoSprzetu == null)
                    {
                        // TRYB DODAWANIA
                        query = @"
                            INSERT INTO SrodkiTrwale (NrInwentarzowy, Nazwa, KategoriaID, StatusID, DataZakupu, Wartosc) 
                            VALUES (@Nr, @Nazwa, 
                                   (SELECT KategoriaID FROM SLKategorie WHERE NazwaKategorii = @Kat), 
                                   (SELECT StatusID FROM SLStatusy WHERE NazwaStatusu = @Stat), 
                                   @Data, @Wartosc)";
                    }
                    else
                    {
                        // TRYB EDYCJI
                        query = @"
                            UPDATE SrodkiTrwale 
                            SET NrInwentarzowy = @Nr, 
                                Nazwa = @Nazwa, 
                                KategoriaID = (SELECT KategoriaID FROM SLKategorie WHERE NazwaKategorii = @Kat), 
                                StatusID = (SELECT StatusID FROM SLStatusy WHERE NazwaStatusu = @Stat), 
                                DataZakupu = @Data, 
                                Wartosc = @Wartosc 
                            WHERE SrodekTrwalyID = @ID";
                    }

                    using (SqlCommand cmd = new SqlCommand(query, conn))
                    {
                        cmd.Parameters.AddWithValue("@Nr", txtNrInwentarzowy.Text);
                        cmd.Parameters.AddWithValue("@Nazwa", txtNazwa.Text);
                        cmd.Parameters.AddWithValue("@Kat", kategoria);
                        cmd.Parameters.AddWithValue("@Stat", status);
                        cmd.Parameters.AddWithValue("@Data", dataZakupu);
                        cmd.Parameters.AddWithValue("@Wartosc", parsedWartosc);

                        // Dodajemy parametr ID tylko jeśli jesteśmy w trybie edycji
                        if (_idEdytowanegoSprzetu != null)
                        {
                            cmd.Parameters.AddWithValue("@ID", _idEdytowanegoSprzetu);
                        }

                        cmd.ExecuteNonQuery();
                    }
                }

                this.DialogResult = true;
                this.Close();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Błąd zapisu do bazy:\n" + ex.Message, "Błąd SQL", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void BtnAnuluj_Click(object sender, RoutedEventArgs e)
        {
            this.DialogResult = false;
            this.Close();
        }
    }
}