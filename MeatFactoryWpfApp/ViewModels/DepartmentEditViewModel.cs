using MeatFactoryWpfApp.DataAccess;
using MeatFactoryWpfApp.Infrastructure;
using MeatFactoryWpfApp.Models;
using System;
using System.Windows;
using System.Windows.Input;

namespace MeatFactoryWpfApp.ViewModels
{
    public class DepartmentEditViewModel : ObservableObject
    {
        private readonly DatabaseService _databaseService;
        private readonly bool _isNew;

        public event EventHandler<bool?> RequestClose;

        private Department _department;
        public Department Department
        {
            get => _department;
            set => SetProperty(ref _department, value);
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

        public ICommand SaveCommand { get; }

        public DepartmentEditViewModel(Department department, DatabaseService databaseService, bool isNew)
        {
            _department = department;
            _databaseService = databaseService;
            _isNew = isNew;

            Title = _isNew ? "Добавление подразделения" : "Редактирование подразделения";
            SaveCommand = new RelayCommand(Save, CanSave);
        }

        private bool CanSave(object parameter)
        {
            if (string.IsNullOrWhiteSpace(Department.Name_Department))
            {
                ErrorMessage = "Поле \"Название\" не может быть пустым.";
                return false;
            }
            ErrorMessage = null;
            return true;
        }

        private void Save(object parameter)
        {
            if (!CanSave(null))
            {
                return;
            }

            try
            {
                if (_isNew)
                {
                    _databaseService.AddDepartment(Department);
                }
                else
                {
                    _databaseService.UpdateDepartment(Department);
                }
                RequestClose?.Invoke(this, true);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка при выполнении операции: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                RequestClose?.Invoke(this, false);
            }
        }
    }
}

