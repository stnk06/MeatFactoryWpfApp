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
    public class TypeEncouragementViewModel : ObservableObject
    {
        private readonly DatabaseService _databaseService;

        private ObservableCollection<TypeEncouragement> _typeEncouragements;
        public ObservableCollection<TypeEncouragement> TypeEncouragements
        {
            get => _typeEncouragements;
            set => SetProperty(ref _typeEncouragements, value);
        }

        private TypeEncouragement _selectedTypeEncouragement;
        public TypeEncouragement SelectedTypeEncouragement
        {
            get => _selectedTypeEncouragement;
            set => SetProperty(ref _selectedTypeEncouragement, value);
        }

        public ICommand AddCommand { get; }
        public ICommand EditCommand { get; }
        public ICommand DeleteCommand { get; }

        public TypeEncouragementViewModel(DatabaseService databaseService)
        {
            _databaseService = databaseService ?? throw new ArgumentNullException(nameof(databaseService));
            LoadTypeEncouragements();

            AddCommand = new RelayCommand(AddTypeEncouragement);
            EditCommand = new RelayCommand(EditTypeEncouragement, CanExecuteEditDelete);
            DeleteCommand = new RelayCommand(DeleteTypeEncouragement, CanExecuteEditDelete);
        }

        private void LoadTypeEncouragements()
        {
            try
            {
                TypeEncouragements = new ObservableCollection<TypeEncouragement>(_databaseService.GetTypeEncouragements());
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки типов поощрений: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                TypeEncouragements = new ObservableCollection<TypeEncouragement>(); 
            }
        }

        private void AddTypeEncouragement(object parameter)
        {
            var newType = new TypeEncouragement();
            var viewModel = new TypeEncouragementEditViewModel(newType, _databaseService, true);
            var window = new TypeEncouragementEditWindow(viewModel);

            if (window.ShowDialog() == true)
            {
                LoadTypeEncouragements(); 
            }
        }

        private void EditTypeEncouragement(object parameter)
        {
            if (SelectedTypeEncouragement == null) return;

            var typeToEdit = new TypeEncouragement
            {
                ID_TypeEncouragement = SelectedTypeEncouragement.ID_TypeEncouragement,
                TypeEncouragementName = SelectedTypeEncouragement.TypeEncouragementName
            };

            var viewModel = new TypeEncouragementEditViewModel(typeToEdit, _databaseService, false);
            var window = new TypeEncouragementEditWindow(viewModel);

            if (window.ShowDialog() == true)
            {
                LoadTypeEncouragements(); 
            }
        }

        private void DeleteTypeEncouragement(object parameter)
        {
            if (SelectedTypeEncouragement == null) return;

            bool isInUse = false;
            try
            {
                isInUse = _databaseService.IsTypeEncouragementInUse(SelectedTypeEncouragement.ID_TypeEncouragement);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка при проверке использования типа поощрения: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            if (isInUse)
            {
                MessageBox.Show($"Тип поощрения '{SelectedTypeEncouragement.TypeEncouragementName}' не может быть удален, так как он используется.",
                               "Удаление невозможно", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            string confirmText = $"Вы уверены, что хотите удалить тип поощрения: {SelectedTypeEncouragement.TypeEncouragementName}?";
            if (MessageBox.Show(confirmText, "Подтверждение удаления", MessageBoxButton.YesNo, MessageBoxImage.Warning) == MessageBoxResult.Yes)
            {
                try
                {
                    _databaseService.DeleteTypeEncouragement(SelectedTypeEncouragement.ID_TypeEncouragement);
                    LoadTypeEncouragements();
                }
                catch (Exception ex) 
                {
                    MessageBox.Show($"Ошибка при удалении: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }


        private bool CanExecuteEditDelete(object parameter)
        {
            return SelectedTypeEncouragement != null;
        }
    }
}