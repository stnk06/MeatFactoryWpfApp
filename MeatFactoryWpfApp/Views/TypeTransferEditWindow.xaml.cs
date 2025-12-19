using System.Windows;
using MeatFactoryWpfApp.ViewModels;

namespace MeatFactoryWpfApp.Views
{
    public partial class TypeTransferEditWindow : Window
    {
        public TypeTransferEditWindow(TypeTransferEditViewModel viewModel)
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
