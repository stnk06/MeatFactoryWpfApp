using MeatFactoryWpfApp.ViewModels;
using System.Windows;

namespace MeatFactoryWpfApp.Views
{
    public partial class DismissalEditWindow : Window
    {
        public DismissalEditWindow(DismissalEditViewModel viewModel)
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
