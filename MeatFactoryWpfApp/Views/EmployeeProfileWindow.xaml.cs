using System.Windows;
using MeatFactoryWpfApp.ViewModels;

namespace MeatFactoryWpfApp.Views
{
    public partial class EmployeeProfileWindow : Window
    {
        public EmployeeProfileWindow(EmployeeProfileViewModel viewModel)
        {
            InitializeComponent();
            DataContext = viewModel;
        }
    }
}