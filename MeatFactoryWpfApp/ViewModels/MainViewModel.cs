using MeatFactoryWpfApp.DataAccess;
using MeatFactoryWpfApp.Infrastructure;
using System;
using System.Windows;
using System.Windows.Input;
using System.Collections.Generic;

namespace MeatFactoryWpfApp.ViewModels
{
    public class MainViewModel : ObservableObject
    {
        private readonly DatabaseService _lookupService;
        private readonly EmployeeService _employeeService;
        private readonly OrderService _orderService;
        private readonly EmploymentService _employmentService;
        private readonly TransferService _transferService;
        private readonly VacationService _vacationService;
        private readonly MedicalService _medicalService;
        private readonly EncouragementService _encouragementService;
        private readonly DismissalService _dismissalService;
        private readonly ReportService _reportService;
        private readonly ArchiveService _archiveService;
        private readonly ExcelExportService _excelExportService;
        private readonly PdfExportService _pdfExportService;
        private readonly WordExportService _wordExportService;
        private readonly string _connectionString = @"Server=(localdb)\MSSQLLocalDB;Database=MeatFactoryDB;Integrated Security=True;TrustServerCertificate=True;";

        private object _currentView;
        public object CurrentView
        {
            get => _currentView;
            set => SetProperty(ref _currentView, value);
        }

        private string _currentViewName;
        public string CurrentViewName
        {
            get => _currentViewName;
            set => SetProperty(ref _currentViewName, value);
        }

        // Добавлено "Archive" в список для навигации
        private readonly List<string> _viewOrder = new List<string> { "Home", "Employees", "Orders", "Employments", "Vacations", "Transfers", "Encouragements", "Medicals", "Dismissals", "Reports", "Archive", "References", "Help" };

        public ICommand NextViewCommand { get; }
        public ICommand PrevViewCommand { get; }
        public ICommand ShowHelpCommand { get; }

        public DepartmentsViewModel DepartmentsViewModel { get; }
        public PositionsViewModel PositionsViewModel { get; }
        public EducationViewModel EducationViewModel { get; }
        public TypeEncouragementViewModel TypeEncouragementViewModel { get; }
        public TypeVacationViewModel TypeVacationViewModel { get; }
        public TypeTransferViewModel TypeTransferViewModel { get; }
        public OrderStatusViewModel OrderStatusViewModel { get; }
        public EmployeesViewModel EmployeesViewModel { get; }
        public OrdersViewModel OrdersViewModel { get; }
        public EmploymentsViewModel EmploymentsViewModel { get; }
        public TransfersViewModel TransfersViewModel { get; }
        public VacationsViewModel VacationsViewModel { get; }
        public MedicalsViewModel MedicalsViewModel { get; }
        public EncouragementsViewModel EncouragementsViewModel { get; }
        public DismissalsViewModel DismissalsViewModel { get; }
        public ReportsViewModel ReportsViewModel { get; }
        public ArchiveViewModel ArchiveViewModel { get; } // Свойство добавлено для исправления ошибки CS1061
        public HelpViewModel HelpViewModel { get; }

        public MainViewModel()
        {
            try
            {
                QuestPDF.Settings.License = QuestPDF.Infrastructure.LicenseType.Community;

                _lookupService = new DatabaseService(_connectionString);
                _employeeService = new EmployeeService(_connectionString);
                _orderService = new OrderService(_connectionString);
                _employmentService = new EmploymentService(_connectionString);
                _transferService = new TransferService(_connectionString);
                _vacationService = new VacationService(_connectionString);
                _medicalService = new MedicalService(_connectionString);
                _encouragementService = new EncouragementService(_connectionString);
                _dismissalService = new DismissalService(_connectionString);
                _reportService = new ReportService(_connectionString);
                _archiveService = new ArchiveService(_connectionString);
                _excelExportService = new ExcelExportService();
                _pdfExportService = new PdfExportService();
                _wordExportService = new WordExportService();

                DepartmentsViewModel = new DepartmentsViewModel(_lookupService);
                PositionsViewModel = new PositionsViewModel(_lookupService);
                EducationViewModel = new EducationViewModel(_lookupService);
                TypeEncouragementViewModel = new TypeEncouragementViewModel(_lookupService);
                TypeVacationViewModel = new TypeVacationViewModel(_lookupService);
                TypeTransferViewModel = new TypeTransferViewModel(_lookupService);
                OrderStatusViewModel = new OrderStatusViewModel(_lookupService);

                EmployeesViewModel = new EmployeesViewModel(_employeeService, _lookupService, _excelExportService, _archiveService, _orderService);
                OrdersViewModel = new OrdersViewModel(_orderService, _employeeService, _lookupService, _excelExportService, _wordExportService);
                EmploymentsViewModel = new EmploymentsViewModel(_employmentService, _employeeService, _lookupService, _orderService, _excelExportService, OrdersViewModel);
                TransfersViewModel = new TransfersViewModel(_transferService, _orderService, _employeeService, _lookupService, _excelExportService, OrdersViewModel);
                VacationsViewModel = new VacationsViewModel(_vacationService, _orderService, _employeeService, _lookupService, _excelExportService, _pdfExportService, OrdersViewModel);
                MedicalsViewModel = new MedicalsViewModel(_medicalService, _orderService, _employeeService, _lookupService, _excelExportService, _pdfExportService, OrdersViewModel);
                EncouragementsViewModel = new EncouragementsViewModel(_encouragementService, _orderService, _employeeService, _lookupService, _excelExportService, OrdersViewModel);
                DismissalsViewModel = new DismissalsViewModel(_dismissalService, _orderService, _employeeService, _lookupService, _excelExportService, _pdfExportService, OrdersViewModel);

                ReportsViewModel = new ReportsViewModel(_reportService, _pdfExportService);

                // Инициализация ArchiveViewModel
                ArchiveViewModel = new ArchiveViewModel(_archiveService);

                HelpViewModel = new HelpViewModel();

                NextViewCommand = new RelayCommand(NavigateNext);
                PrevViewCommand = new RelayCommand(NavigatePrev);
                ShowHelpCommand = new RelayCommand(ShowHelp);

                CurrentViewName = "Home";
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Критическая ошибка: {ex.Message}");
            }
        }

        private void NavigateNext(object p)
        {
            int idx = _viewOrder.IndexOf(CurrentViewName);
            if (idx < _viewOrder.Count - 1)
                Application.Current.MainWindow.Dispatcher.Invoke(() => ((MainWindow)Application.Current.MainWindow).NavigateTo(_viewOrder[idx + 1]));
        }

        private void NavigatePrev(object p)
        {
            int idx = _viewOrder.IndexOf(CurrentViewName);
            if (idx > 0)
                Application.Current.MainWindow.Dispatcher.Invoke(() => ((MainWindow)Application.Current.MainWindow).NavigateTo(_viewOrder[idx - 1]));
        }

        private void ShowHelp(object p)
        {
            Application.Current.MainWindow.Dispatcher.Invoke(() => ((MainWindow)Application.Current.MainWindow).NavigateTo("Help"));
        }
    }
}