using System.Windows;
using MeatFactoryWpfApp.ViewModels;

namespace MeatFactoryWpfApp.Views
{
    public partial class ArchiveDetailsWindow : Window
    {
        public ArchiveDetailsWindow(ArchiveDetailsViewModel viewModel)
        {
            InitializeComponent();
            DataContext = viewModel;
        }
    }
}