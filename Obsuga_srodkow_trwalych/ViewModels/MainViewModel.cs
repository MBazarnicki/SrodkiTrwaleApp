using System;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Data.SqlClient;
using System.Linq;
using System.Windows;
using System.Windows.Data;
using SrodkiTrwaleApp.Commands;
using SrodkiTrwaleApp.Models;

namespace SrodkiTrwaleApp.ViewModels
{
    public class MainViewModel : ViewModelBase
    {
        // PAMIĘTAJ: Zmień na swój serwer, jeśli używasz innego niż .\SQLEXPRESS
        private string connectionString = @"Server=.\SQLEXPRESS;Database=ObslugaSrodkowTrwalych;Trusted_Connection=True;TrustServerCertificate=True;";

        private ObservableCollection<SrodekTrwaly> _listaSrodkow;
        private string _szukanyTekst;
        private SrodekTrwaly _zaznaczonySrodek;

        // Zmienne dla statystyk
        private decimal _calkowitaWartosc;
        private int _liczbaSrodkow;

        public ICollectionView WidokSrodkow { get; private set; }

        public string SzukanyTekst
        {
            get => _szukanyTekst;
            set
            {
                _szukanyTekst = value;
                OnPropertyChanged();
                WidokSrodkow?.Refresh();
            }
        }

        public SrodekTrwaly ZaznaczonySrodek
        {
            get => _zaznaczonySrodek;
            set { _zaznaczonySrodek = value; OnPropertyChanged(); }
        }

        public decimal CalkowitaWartosc
        {
            get => _calkowitaWartosc;
            set { _calkowitaWartosc = value; OnPropertyChanged(); }
        }

        public int LiczbaSrodkow
        {
            get => _liczbaSrodkow;
            set { _liczbaSrodkow = value; OnPropertyChanged(); }
        }

        public RelayCommand DodajCommand { get; }
        public RelayCommand UsunCommand { get; }
        public RelayCommand EdytujCommand { get; }

        public MainViewModel()
        {
            DodajCommand = new RelayCommand(DodajNowy);
            UsunCommand = new RelayCommand(UsunZaznaczony, CanUsun);
            EdytujCommand = new RelayCommand(EdytujZaznaczony);

            WczytajDaneZBazy();
        }

        private void WczytajDaneZBazy()
        {
            var tempLista = new ObservableCollection<SrodekTrwaly>();
            try
            {
                using (SqlConnection conn = new SqlConnection(connectionString))
                {
                    conn.Open();
                    string query = @"
                        SELECT st.SrodekTrwalyID, st.NrInwentarzowy, st.Nazwa, 
                               k.NazwaKategorii, s.NazwaStatusu, st.DataZakupu, st.Wartosc
                        FROM SrodkiTrwale st
                        JOIN SLKategorie k ON st.KategoriaID = k.KategoriaID
                        JOIN SLStatusy s ON st.StatusID = s.StatusID";

                    using (SqlCommand cmd = new SqlCommand(query, conn))
                    using (SqlDataReader reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            tempLista.Add(new SrodekTrwaly
                            {
                                SrodekTrwalyID = reader.GetInt32(0),
                                NrInwentarzowy = reader.GetString(1),
                                Nazwa = reader.GetString(2),
                                Kategoria = reader.GetString(3),
                                Status = reader.GetString(4),
                                DataZakupu = reader.GetDateTime(5),
                                Wartosc = reader.IsDBNull(6) ? 0 : reader.GetDecimal(6)
                            });
                        }
                    }
                }
            }
            catch (Exception ex) { MessageBox.Show("Błąd bazy: " + ex.Message); }

            _listaSrodkow = tempLista;
            WidokSrodkow = CollectionViewSource.GetDefaultView(_listaSrodkow);
            WidokSrodkow.Filter = FiltrujZasoby;
            OnPropertyChanged(nameof(WidokSrodkow));

            if (_listaSrodkow != null)
            {
                // Oblicza tylko dla tych, które NIE są zlikwidowane
                CalkowitaWartosc = _listaSrodkow
                    .Where(x => !x.Status.ToLower().Contains("likwidowan"))
                    .Sum(x => x.Wartosc);

                LiczbaSrodkow = _listaSrodkow
                    .Count(x => !x.Status.ToLower().Contains("likwidowan"));
            }
        }

        private bool FiltrujZasoby(object obj)
        {
            if (string.IsNullOrWhiteSpace(SzukanyTekst)) return true;
            if (obj is SrodekTrwaly s)
            {
                return s.Nazwa.ToLower().Contains(SzukanyTekst.ToLower()) ||
                       s.NrInwentarzowy.ToLower().Contains(SzukanyTekst.ToLower());
            }
            return false;
        }

        private void DodajNowy(object obj)
        {
            AddAssetWindow okno = new AddAssetWindow();
            if (okno.ShowDialog() == true) WczytajDaneZBazy();
        }

        private bool CanUsun(object obj) => ZaznaczonySrodek != null;

        private void UsunZaznaczony(object obj)
        {
            if (ZaznaczonySrodek == null) return;

            // Proste zapytanie
            var result = MessageBox.Show(
                $"Czy na pewno chcesz usunąć środek: {ZaznaczonySrodek.Nazwa}?\n\n(Uwaga: Zgodnie z polityką bezpieczeństwa, środek zostanie oznaczony jako zlikwidowany).",
                "Potwierdź likwidację",
                MessageBoxButton.YesNo,
                MessageBoxImage.Warning);

            if (result == MessageBoxResult.No) return;

            try
            {
                using (SqlConnection conn = new SqlConnection(connectionString))
                {
                    conn.Open();
                    // Wysyłamy komendę usunięcia. Trigger w bazie sam zamieni to na zmianę statusu!
                    string query = "DELETE FROM SrodkiTrwale WHERE SrodekTrwalyID = @ID";

                    using (SqlCommand cmd = new SqlCommand(query, conn))
                    {
                        cmd.Parameters.AddWithValue("@ID", ZaznaczonySrodek.SrodekTrwalyID);
                        cmd.ExecuteNonQuery();
                    }
                }

                // Odświeżamy tabelę i nasze nowe statystyki z Dashboardu!
                WczytajDaneZBazy();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Błąd podczas usuwania: " + ex.Message, "Błąd", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void EdytujZaznaczony(object obj)
        {
            if (ZaznaczonySrodek == null) return;
            AddAssetWindow okno = new AddAssetWindow(ZaznaczonySrodek);
            if (okno.ShowDialog() == true) WczytajDaneZBazy();
        }
    }
}