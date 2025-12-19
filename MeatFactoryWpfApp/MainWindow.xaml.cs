using MeatFactoryWpfApp.ViewModels;
using System.Windows;
using System.Windows.Controls;

namespace MeatFactoryWpfApp
{
    public partial class MainWindow : Window
    {
        public MainWindow()
        {
            InitializeComponent();
        }

        private void MenuItem_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button btn && btn.Tag != null)
            {
                NavigateTo(btn.Tag.ToString());
            }
        }

        public void NavigateTo(string tag)
        {
            WelcomeScreen.Visibility = tag == "Home" ? Visibility.Visible : Visibility.Collapsed;
            var vm = DataContext as MainViewModel;
            if (vm == null) return;

            vm.CurrentViewName = tag;

            switch (tag)
            {
                case "Home": MainContentControl.Content = null; break;
                case "Employees": MainContentControl.Content = new Views.EmployeesView { DataContext = vm.EmployeesViewModel }; break;
                case "Orders": MainContentControl.Content = new Views.OrdersView { DataContext = vm.OrdersViewModel }; break;
                case "Employments": MainContentControl.Content = new Views.EmploymentsView { DataContext = vm.EmploymentsViewModel }; break;
                case "Vacations": MainContentControl.Content = new Views.VacationsView { DataContext = vm.VacationsViewModel }; break;
                case "Transfers": MainContentControl.Content = new Views.TransfersView { DataContext = vm.TransfersViewModel }; break;
                case "Encouragements": MainContentControl.Content = new Views.EncouragementsView { DataContext = vm.EncouragementsViewModel }; break;
                case "Medicals": MainContentControl.Content = new Views.MedicalsView { DataContext = vm.MedicalsViewModel }; break;
                case "Dismissals": MainContentControl.Content = new Views.DismissalsView { DataContext = vm.DismissalsViewModel }; break;
                case "Reports": MainContentControl.Content = new Views.ReportsView { DataContext = vm.ReportsViewModel }; break;

                // НОВЫЙ CASE
                case "Archive":
                    vm.ArchiveViewModel.LoadArchive();
                    MainContentControl.Content = new Views.ArchiveView { DataContext = vm.ArchiveViewModel };
                    break;

                case "References": MainContentControl.Content = new Views.ReferencesView { DataContext = vm }; break;
                case "Help": MainContentControl.Content = new Views.HelpView { DataContext = vm.HelpViewModel }; break;
            }
        }
    }
}