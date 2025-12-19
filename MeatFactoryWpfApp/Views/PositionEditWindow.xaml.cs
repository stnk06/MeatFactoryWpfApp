using System.Windows;
using MeatFactoryWpfApp.ViewModels;

namespace MeatFactoryWpfApp.Views
{
    public partial class PositionEditWindow : Window
    {
        public PositionEditWindow(PositionEditViewModel viewModel)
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
