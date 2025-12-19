using MeatFactoryWpfApp.ViewModels;
using System.Windows;

namespace MeatFactoryWpfApp.Views
{
    public partial class EmploymentEditWindow : Window
    {
        public EmploymentEditWindow(EmploymentEditViewModel viewModel)
        {
            InitializeComponent();
            DataContext = viewModel;
            viewModel.RequestClose += (s, e) =>
            {
                this.DialogResult = e; // Set DialogResult based on success/failure
                this.Close();
            };
        }
    }
}
