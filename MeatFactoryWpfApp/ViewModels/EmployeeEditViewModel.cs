using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Input;
using MeatFactoryWpfApp.DataAccess;
using MeatFactoryWpfApp.Infrastructure;
using MeatFactoryWpfApp.Models;

namespace MeatFactoryWpfApp.ViewModels
{
    public class EmployeeEditViewModel : ObservableObject
    {
        private readonly EmployeeService _employeeService;
        private readonly DatabaseService _lookupService;
        private readonly bool _isNew;

        public event EventHandler<bool?> RequestClose;

        private Employee _employee;
        public Employee Employee
        {
            get => _employee;
            set => SetProperty(ref _employee, value);
        }

        private string _title;
        public string Title
        {
            get => _title;
            set => SetProperty(ref _title, value);
        }

        private string _errorMessage;
        public string ErrorMessage
        {
            get => _errorMessage;
            set => SetProperty(ref _errorMessage, value);
        }

        public ObservableCollection<Education> Educations { get; set; }
        public List<string> Genders { get; } = new List<string> { "Мужской", "Женский" };

        public ICommand SaveCommand { get; }

        public EmployeeEditViewModel(Employee employee, EmployeeService employeeService, DatabaseService lookupService, bool isNew)
        {
            _employee = employee;
            _employeeService = employeeService;
            _lookupService = lookupService;
            _isNew = isNew;

            Title = _isNew ? "Добавление сотрудника" : "Редактирование сотрудника";
            LoadEducations();
            SaveCommand = new RelayCommand(Save, CanSave);

            ValidateEmployee();
        }

        private void LoadEducations()
        {
            try
            {
                Educations = new ObservableCollection<Education>(_lookupService.GetEducations());
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки образования: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                Educations = new ObservableCollection<Education>();
            }
        }

        private bool CanSave(object parameter)
        {
            return ValidateEmployee();
        }

        private void Save(object parameter)
        {
            if (!ValidateEmployee())
            {
                ((RelayCommand)SaveCommand).RaiseCanExecuteChanged();
                return;
            }

            try
            {
                if (_isNew)
                {
                    _employeeService.AddEmployee(Employee);
                }
                else
                {
                    _employeeService.UpdateEmployee(Employee);
                }
                RequestClose?.Invoke(this, true);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка при сохранении: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private bool ValidateEmployee()
        {
            var errors = new List<string>();

            if (string.IsNullOrWhiteSpace(Employee.Surname))
                errors.Add("Фамилия обязательна.");
            else if (!IsValidNameField(Employee.Surname))
                errors.Add("Фамилия должна начинаться с заглавной буквы и содержать только буквы.");

            if (string.IsNullOrWhiteSpace(Employee.Name))
                errors.Add("Имя обязательно.");
            else if (!IsValidNameField(Employee.Name))
                errors.Add("Имя должно начинаться с заглавной буквы и содержать только буквы.");

            if (!string.IsNullOrEmpty(Employee.Patronymic) && !IsValidNameField(Employee.Patronymic))
                errors.Add("Отчество должно начинаться с заглавной буквы и содержать только буквы.");

            if (Employee.DateOfBirth == default(DateTime) || Employee.DateOfBirth > DateTime.Today.AddYears(-16))
                errors.Add("Некорректная дата рождения (сотруднику должно быть не менее 16 лет).");

            if (string.IsNullOrWhiteSpace(Employee.Gender))
                errors.Add("Пол обязателен.");

            // ИЗМЕНЕНА ВАЛИДАЦИЯ ТЕЛЕФОНА
            string digitsOnly = new string((Employee.PhoneNumber ?? "").Where(char.IsDigit).ToArray());
            if (!string.IsNullOrEmpty(Employee.PhoneNumber) && (digitsOnly.Length < 11 || !digitsOnly.StartsWith("7")))
            {
                errors.Add("Номер телефона должен быть в формате +7(XXX)XXX-XX-XX.");
            }

            if (!string.IsNullOrEmpty(Employee.Email) && !new EmailAddressAttribute().IsValid(Employee.Email))
                errors.Add("Некорректный формат Email.");

            if (Employee.WorkExperience < 0)
                errors.Add("Стаж работы не может быть отрицательным.");

            if (Employee.MilitaryRegistration.HasValue && Employee.MilitaryRegistration <= 0)
                errors.Add("Номер военного билета должен быть положительным числом (или пустым).");

            if (Employee.ID_Education <= 0)
                errors.Add("Образование обязательно.");

            ErrorMessage = string.Join("\n", errors);
            OnPropertyChanged(nameof(ErrorMessage));
            return !errors.Any();
        }

        private bool IsValidNameField(string name)
        {
            return !string.IsNullOrWhiteSpace(name) && char.IsUpper(name[0]) && name.All(c => char.IsLetter(c) || c == '-');
        }

        protected override bool SetProperty<T>(ref T storage, T value, string propertyName = null)
        {
            bool result = base.SetProperty(ref storage, value, propertyName);
            if (result && propertyName != nameof(ErrorMessage))
            {
                ValidateEmployee();
                ((RelayCommand)SaveCommand)?.RaiseCanExecuteChanged();
            }
            return result;
        }
    }
}

