using MeatFactoryWpfApp.DataAccess;
using MeatFactoryWpfApp.Infrastructure;
using MeatFactoryWpfApp.Models;
using Microsoft.Data.SqlClient;
using Microsoft.Win32;
using System;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using System.Windows;
using System.Windows.Data;
using System.Windows.Input;

namespace MeatFactoryWpfApp.ViewModels
{
    public class EmployeesViewModel : ObservableObject
    {
        private readonly EmployeeService _employeeService;
        private readonly DatabaseService _lookupService;
        private readonly ExcelExportService _excelExportService;
        private readonly ArchiveService _archiveService;
        private readonly OrderService _orderService;

        private ObservableCollection<Employee> _allEmployees;
        private ICollectionView _filteredEmployees;
        private Employee _selectedEmployee;
        private string _searchText;

        private ObservableCollection<string> _genderFilters;
        private string _selectedGenderFilter;
        private ObservableCollection<Education> _educationFilters;
        private int? _selectedEducationFilter;
        private int? _minAge;
        private int? _maxAge;
        private int? _minExperience;
        private int? _maxExperience;

        public ICollectionView FilteredEmployees { get => _filteredEmployees; set => SetProperty(ref _filteredEmployees, value); }
        public Employee SelectedEmployee { get => _selectedEmployee; set { if (SetProperty(ref _selectedEmployee, value)) RaiseCanExecuteChangedForAllCommands(); } }
        public string SearchText { get => _searchText; set { if (SetProperty(ref _searchText, value)) { OnPropertyChanged(nameof(SearchText)); } } }

        public ObservableCollection<string> GenderFilters { get => _genderFilters; set => SetProperty(ref _genderFilters, value); }
        public string SelectedGenderFilter { get => _selectedGenderFilter; set { if (SetProperty(ref _selectedGenderFilter, value)) FilteredEmployees?.Refresh(); } }
        public ObservableCollection<Education> EducationFilters { get => _educationFilters; set => SetProperty(ref _educationFilters, value); }
        public int? SelectedEducationFilter { get => _selectedEducationFilter; set { if (SetProperty(ref _selectedEducationFilter, value)) FilteredEmployees?.Refresh(); } }
        public int? MinAge { get => _minAge; set { if (SetProperty(ref _minAge, value)) FilteredEmployees?.Refresh(); } }
        public int? MaxAge { get => _maxAge; set { if (SetProperty(ref _maxAge, value)) FilteredEmployees?.Refresh(); } }
        public int? MinExperience { get => _minExperience; set { if (SetProperty(ref _minExperience, value)) FilteredEmployees?.Refresh(); } }
        public int? MaxExperience { get => _maxExperience; set { if (SetProperty(ref _maxExperience, value)) FilteredEmployees?.Refresh(); } }

        public ICommand AddCommand { get; }
        public ICommand EditCommand { get; }
        public ICommand DeleteCommand { get; }
        public ICommand ClearFiltersCommand { get; }
        public ICommand ExportExcelCommand { get; }
        public ICommand ShowProfileCommand { get; }

        public EmployeesViewModel(EmployeeService employeeService, DatabaseService lookupService, ExcelExportService excelExportService, ArchiveService archiveService, OrderService orderService)
        {
            _employeeService = employeeService;
            _lookupService = lookupService;
            _excelExportService = excelExportService;
            _archiveService = archiveService;
            _orderService = orderService;

            AddCommand = new RelayCommand(_ => AddEmployee());
            EditCommand = new RelayCommand(_ => EditEmployee(), _ => CanEditOrDeleteEmployee());
            DeleteCommand = new RelayCommand(_ => ArchiveAndDeleteEmployee(), _ => CanEditOrDeleteEmployee());
            ClearFiltersCommand = new RelayCommand(_ => ClearFilters());
            ExportExcelCommand = new RelayCommand(_ => ExportToExcel());
            ShowProfileCommand = new RelayCommand(_ => ShowProfile(), _ => CanEditOrDeleteEmployee());

            InitializeFilters();
            LoadEmployees();
        }

        private void InitializeFilters()
        {
            GenderFilters = new ObservableCollection<string> { "Все", "Мужской", "Женский" };
            EducationFilters = new ObservableCollection<Education>();
            EducationFilters.Add(new Education { ID_Education = 0, EducationName = "Все" });
            LoadEducationFilter();
            SelectedGenderFilter = "Все";
            SelectedEducationFilter = 0;
        }

        private void LoadEducationFilter()
        {
            try
            {
                var educations = _lookupService.GetEducations();
                foreach (var edu in educations) { EducationFilters.Add(edu); }
            }
            catch (Exception ex) { MessageBox.Show($"Ошибка: {ex.Message}"); }
        }

        private void LoadEmployees()
        {
            try
            {
                _allEmployees = new ObservableCollection<Employee>(_employeeService.GetEmployeesWithDetails());
                FilteredEmployees = CollectionViewSource.GetDefaultView(_allEmployees);
                if (FilteredEmployees != null) FilteredEmployees.Filter = FilterEmployee;
                SelectedEmployee = null;
            }
            catch (Exception ex) { MessageBox.Show($"Ошибка: {ex.Message}"); }
        }

        private bool FilterEmployee(object item)
        {
            if (!(item is Employee employee)) return false;

            bool searchTextMatch = true;
            if (!string.IsNullOrWhiteSpace(SearchText))
            {
                string lowerSearch = SearchText.ToLower();
                searchTextMatch = employee.FullName.ToLower().Contains(lowerSearch) ||
                                  (employee.PhoneNumber?.Contains(lowerSearch) ?? false) ||
                                  (employee.Email?.ToLower().Contains(lowerSearch) ?? false);
            }

            bool genderMatch = (SelectedGenderFilter == "Все") || (employee.Gender == SelectedGenderFilter);
            bool educationMatch = (SelectedEducationFilter == 0) || (employee.ID_Education == SelectedEducationFilter);

            int age = DateTime.Today.Year - employee.DateOfBirth.Year;
            if (employee.DateOfBirth.Date > DateTime.Today.AddYears(-age)) age--;

            bool ageMatch = (!MinAge.HasValue || age >= MinAge) && (!MaxAge.HasValue || age <= MaxAge);
            bool expMatch = (!MinExperience.HasValue || employee.WorkExperience >= MinExperience) && (!MaxExperience.HasValue || employee.WorkExperience <= MaxExperience);

            return searchTextMatch && genderMatch && educationMatch && ageMatch && expMatch;
        }

        private void AddEmployee()
        {
            var newEmployee = new Employee { DateOfBirth = DateTime.Today.AddYears(-20), WorkExperience = 0 };
            var editViewModel = new EmployeeEditViewModel(newEmployee, _employeeService, _lookupService, true);
            var editWindow = new Views.EmployeeEditWindow(editViewModel);
            if (editWindow.ShowDialog() == true) { LoadEmployees(); }
        }

        private void EditEmployee()
        {
            if (SelectedEmployee == null) return;
            var employeeToEdit = _employeeService.GetEmployeeById(SelectedEmployee.ID_Employee);
            if (employeeToEdit == null) return;
            var editViewModel = new EmployeeEditViewModel(employeeToEdit, _employeeService, _lookupService, false);
            var editWindow = new Views.EmployeeEditWindow(editViewModel);
            if (editWindow.ShowDialog() == true) { LoadEmployees(); }
        }

        private void ShowProfile()
        {
            if (SelectedEmployee == null) return;
            var statusService = new EmployeeStatusService(@"Server=(localdb)\MSSQLLocalDB;Database=MeatFactoryDB;Integrated Security=True;TrustServerCertificate=True;");
            var profileVM = new EmployeeProfileViewModel(SelectedEmployee, statusService);
            var profileWindow = new Views.EmployeeProfileWindow(profileVM);
            profileWindow.ShowDialog();
        }

        private void ArchiveAndDeleteEmployee()
        {
            if (SelectedEmployee == null) return;
            if (MessageBox.Show($"Сотрудник {SelectedEmployee.FullName} будет перенесен в архив вместе со всеми приказами и удален из текущего списка. Продолжить?",
                                "Архивация и удаление", MessageBoxButton.YesNo, MessageBoxImage.Warning) == MessageBoxResult.Yes)
            {
                try
                {
                    bool archiveSuccess = _archiveService.ArchiveEmployeeData(SelectedEmployee.ID_Employee);
                    if (archiveSuccess)
                    {
                        DeleteEmployeeWithCascadingLogic(SelectedEmployee.ID_Employee);
                        LoadEmployees();
                    }
                }
                catch (Exception ex) { MessageBox.Show($"Ошибка: {ex.Message}"); }
            }
        }

        private void DeleteEmployeeWithCascadingLogic(int employeeId)
        {
            try
            {
                bool deleted = _employeeService.DeleteEmployee(employeeId);
                if (!deleted)
                {
                    CleanUpEmployeeData(employeeId);
                    _employeeService.DeleteEmployee(employeeId);
                }
            }
            catch
            {
                CleanUpEmployeeData(employeeId);
                _employeeService.DeleteEmployee(employeeId);
            }
        }

        private void CleanUpEmployeeData(int empId)
        {
            var allOrders = _orderService.GetOrdersWithDetails();
            var employeeOrders = allOrders.Where(o => o.ID_Employee == empId).ToList();
            foreach (var order in employeeOrders)
            {
                _orderService.DeleteOrderAndRelatedData(order.ID_Order);
            }
        }

        private void ClearFilters()
        {
            SearchText = string.Empty;
            SelectedGenderFilter = "Все";
            SelectedEducationFilter = 0;
            MinAge = null; MaxAge = null;
            MinExperience = null; MaxExperience = null;
        }

        private void ExportToExcel()
        {
            SaveFileDialog saveFileDialog = new SaveFileDialog { Filter = "Excel (*.xlsx)|*.xlsx", FileName = $"Сотрудники_{DateTime.Now:yyyyMMdd}.xlsx" };
            if (saveFileDialog.ShowDialog() == true) _excelExportService.ExportToExcel<Employee>(FilteredEmployees, "Сотрудники", saveFileDialog.FileName);
        }

        private bool CanEditOrDeleteEmployee() => SelectedEmployee != null;

        private void RaiseCanExecuteChangedForAllCommands()
        {
            (EditCommand as RelayCommand)?.RaiseCanExecuteChanged();
            (DeleteCommand as RelayCommand)?.RaiseCanExecuteChanged();
            (ShowProfileCommand as RelayCommand)?.RaiseCanExecuteChanged();
        }
    }
}