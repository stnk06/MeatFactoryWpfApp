using System;
using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Input;
using MeatFactoryWpfApp.DataAccess;
using MeatFactoryWpfApp.Infrastructure;
using MeatFactoryWpfApp.Models;
using MeatFactoryWpfApp.Views;
using Microsoft.Data.SqlClient; // Добавлено

namespace MeatFactoryWpfApp.ViewModels
{
    public class DepartmentsViewModel : ObservableObject
    {
        private readonly DatabaseService _databaseService;

        private ObservableCollection<Department> _departments;
        public ObservableCollection<Department> Departments
        {
            get => _departments;
            set => SetProperty(ref _departments, value);
        }

        private Department _selectedDepartment;
        public Department SelectedDepartment
        {
            get => _selectedDepartment;
            set => SetProperty(ref _selectedDepartment, value);
        }

        public ICommand AddCommand { get; }
        public ICommand EditCommand { get; }
        public ICommand DeleteCommand { get; }

        public DepartmentsViewModel(DatabaseService databaseService)
        {
            _databaseService = databaseService ?? throw new ArgumentNullException(nameof(databaseService));
            LoadDepartments();

            AddCommand = new RelayCommand(AddDepartment);
            EditCommand = new RelayCommand(EditDepartment, CanExecuteEditDelete);
            DeleteCommand = new RelayCommand(DeleteDepartment, CanExecuteEditDelete);
        }

        private void LoadDepartments()
        {
            try
            {
                Departments = new ObservableCollection<Department>(_databaseService.GetDepartments());
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки подразделений: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                Departments = new ObservableCollection<Department>(); // Initialize empty list on error
            }
        }

        private void AddDepartment(object parameter)
        {
            var newDepartment = new Department();
            // Передаем тот же _databaseService
            var viewModel = new DepartmentEditViewModel(newDepartment, _databaseService, true);
            var window = new DepartmentEditWindow(viewModel);

            if (window.ShowDialog() == true)
            {
                LoadDepartments(); // Обновляем список
            }
        }

        private void EditDepartment(object parameter)
        {
            if (SelectedDepartment == null) return;

            // Создаем копию
            var departmentToEdit = new Department
            {
                ID = SelectedDepartment.ID,
                Name_Department = SelectedDepartment.Name_Department
            };

            // Передаем тот же _databaseService
            var viewModel = new DepartmentEditViewModel(departmentToEdit, _databaseService, false);
            var window = new DepartmentEditWindow(viewModel);

            if (window.ShowDialog() == true)
            {
                LoadDepartments(); // Обновляем список
            }
        }

        private void DeleteDepartment(object parameter)
        {
            if (SelectedDepartment == null) return;

            // Проверка использования
            bool isInUse = false;
            try
            {
                isInUse = _databaseService.IsDepartmentInUse(SelectedDepartment.ID);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка при проверке использования подразделения: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            if (isInUse)
            {
                MessageBox.Show($"Подразделение '{SelectedDepartment.Name_Department}' не может быть удалено, так как оно используется в записях о трудоустройстве или переводах.",
                               "Удаление невозможно", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            // Стандартное подтверждение
            string confirmText = $"Вы уверены, что хотите удалить подразделение: {SelectedDepartment.Name_Department}?";
            if (MessageBox.Show(confirmText, "Подтверждение удаления", MessageBoxButton.YesNo, MessageBoxImage.Warning) == MessageBoxResult.Yes)
            {
                try
                {
                    _databaseService.DeleteDepartment(SelectedDepartment.ID);
                    LoadDepartments(); // Обновляем список
                }
                catch (Exception ex) // Обработка других возможных ошибок
                {
                    MessageBox.Show($"Ошибка при удалении: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }


        private bool CanExecuteEditDelete(object parameter)
        {
            return SelectedDepartment != null;
        }
    }
}

