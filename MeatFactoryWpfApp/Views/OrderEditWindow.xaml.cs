using MeatFactoryWpfApp.ViewModels;
using System.Windows;

namespace MeatFactoryWpfApp.Views
{
    public partial class OrderEditWindow : Window
    {
        public OrderEditWindow(OrderEditViewModel viewModel)
        {
            InitializeComponent();
            DataContext = viewModel;

            viewModel.RequestClose += (s, dialogResult) =>
            {
                this.DialogResult = dialogResult;
                this.Close();
            };
        }
    }
}
