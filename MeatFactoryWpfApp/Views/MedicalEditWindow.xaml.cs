using MeatFactoryWpfApp.ViewModels;
using System.Windows;

namespace MeatFactoryWpfApp.Views
{
    public partial class MedicalEditWindow : Window
    {
        public MedicalEditWindow(MedicalEditViewModel viewModel)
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
