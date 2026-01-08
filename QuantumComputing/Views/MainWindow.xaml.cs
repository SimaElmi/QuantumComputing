using System.Windows;
using System.Windows.Media.Media3D;
using QuantumComputing.ViewModels;

namespace QuantumComputing.Views
{
    public partial class MainWindow : Window
    {
        public MainWindow()
        {
            InitializeComponent();
            DataContext = new MainViewModel();
        }

       

    }
}