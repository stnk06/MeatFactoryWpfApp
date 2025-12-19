using System.Windows;
using MeatFactoryWpfApp.ViewModels;

namespace MeatFactoryWpfApp.Views
{
    public partial class OrderStatusEditWindow : Window
    {
        public OrderStatusEditWindow(OrderStatusEditViewModel viewModel)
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
