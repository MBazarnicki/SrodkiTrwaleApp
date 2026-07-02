using System.Windows;
using SrodkiTrwaleApp.ViewModels;

namespace SrodkiTrwaleApp
{
    public partial class MainWindow : Window
    {
        public MainWindow()
        {
            InitializeComponent();
            this.DataContext = new MainViewModel();
        }
    }
}