using MeatFactoryWpfApp.ViewModels;
using System.Windows;

namespace MeatFactoryWpfApp.Views
{
    public partial class TransferEditWindow : Window
    {
        public TransferEditWindow(TransferEditViewModel viewModel)
        {
            InitializeComponent();
            DataContext = viewModel;
            viewModel.RequestClose += (s, e) =>
            {
                this.DialogResult = e;
                this.Close();
            };
        }
    }
}
