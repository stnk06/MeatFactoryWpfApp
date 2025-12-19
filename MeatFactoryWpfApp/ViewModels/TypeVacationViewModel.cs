using System;
using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Input;
using MeatFactoryWpfApp.DataAccess;
using MeatFactoryWpfApp.Infrastructure;
using MeatFactoryWpfApp.Models;
using MeatFactoryWpfApp.Views;
using Microsoft.Data.SqlClient;

namespace MeatFactoryWpfApp.ViewModels
{
    public class TypeVacationViewModel : ObservableObject
    {
        private readonly DatabaseService _databaseService;

        private ObservableCollection<TypeVacation> _typeVacations;
        public ObservableCollection<TypeVacation> TypeVacations
        {
            get => _typeVacations;
            set => SetProperty(ref _typeVacations, value);
        }

        private TypeVacation _selectedTypeVacation;
        public TypeVacation SelectedTypeVacation
        {
            get => _selectedTypeVacation;
            set => SetProperty(ref _selectedTypeVacation, value);
        }

        public ICommand AddCommand { get; }
        public ICommand EditCommand { get; }
        public ICommand DeleteCommand { get; }

        public TypeVacationViewModel(DatabaseService databaseService)
        {
            _databaseService = databaseService ?? throw new ArgumentNullException(nameof(databaseService));
            LoadTypeVacations();

            AddCommand = new RelayCommand(AddTypeVacation);
            EditCommand = new RelayCommand(EditTypeVacation, CanExecuteEditDelete);
            DeleteCommand = new RelayCommand(DeleteTypeVacation, CanExecuteEditDelete);
        }

        private void LoadTypeVacations()
        {
            try
            {
                TypeVacations = new ObservableCollection<TypeVacation>(_databaseService.GetTypeVacations());
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки типов отпусков: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                TypeVacations = new ObservableCollection<TypeVacation>();
            }
        }

        private void AddTypeVacation(object parameter)
        {
            var newType = new TypeVacation();
            var viewModel = new TypeVacationEditViewModel(newType, _databaseService, true);
            var window = new TypeVacationEditWindow(viewModel);

            if (window.ShowDialog() == true)
            {
                LoadTypeVacations();
            }
        }

        private void EditTypeVacation(object parameter)
        {
            if (SelectedTypeVacation == null) return;

            var typeToEdit = new TypeVacation
            {
                ID_TypeVacation = SelectedTypeVacation.ID_TypeVacation,
                TypeVacationName = SelectedTypeVacation.TypeVacationName
            };

            var viewModel = new TypeVacationEditViewModel(typeToEdit, _databaseService, false);
            var window = new TypeVacationEditWindow(viewModel);

            if (window.ShowDialog() == true)
            {
                LoadTypeVacations(); 
            }
        }

        private void DeleteTypeVacation(object parameter)
        {
            if (SelectedTypeVacation == null) return;

            bool isInUse = false;
            try
            {
                isInUse = _databaseService.IsTypeVacationInUse(SelectedTypeVacation.ID_TypeVacation);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка при проверке использования типа отпуска: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            if (isInUse)
            {
                MessageBox.Show($"Тип отпуска '{SelectedTypeVacation.TypeVacationName}' не может быть удален, так как он используется.",
                               "Удаление невозможно", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            string confirmText = $"Вы уверены, что хотите удалить тип отпуска: {SelectedTypeVacation.TypeVacationName}?";
            if (MessageBox.Show(confirmText, "Подтверждение удаления", MessageBoxButton.YesNo, MessageBoxImage.Warning) == MessageBoxResult.Yes)
            {
                try
                {
                    _databaseService.DeleteTypeVacation(SelectedTypeVacation.ID_TypeVacation);
                    LoadTypeVacations();
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Ошибка при удалении: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }


        private bool CanExecuteEditDelete(object parameter)
        {
            return SelectedTypeVacation != null;
        }
    }
}