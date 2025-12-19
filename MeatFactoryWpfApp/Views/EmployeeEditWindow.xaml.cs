using MeatFactoryWpfApp.ViewModels;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace MeatFactoryWpfApp.Views
{
    public partial class EmployeeEditWindow : Window
    {
        public EmployeeEditWindow(EmployeeEditViewModel viewModel)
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