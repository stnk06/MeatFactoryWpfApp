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
    public class TypeTransferViewModel : ObservableObject
    {
        private readonly DatabaseService _databaseService;

        private ObservableCollection<TypeTransfer> _typeTransfers;
        public ObservableCollection<TypeTransfer> TypeTransfers
        {
            get => _typeTransfers;
            set => SetProperty(ref _typeTransfers, value);
        }

        private TypeTransfer _selectedTypeTransfer;
        public TypeTransfer SelectedTypeTransfer
        {
            get => _selectedTypeTransfer;
            set => SetProperty(ref _selectedTypeTransfer, value);
        }

        public ICommand AddCommand { get; }
        public ICommand EditCommand { get; }
        public ICommand DeleteCommand { get; }

        public TypeTransferViewModel(DatabaseService databaseService)
        {
            _databaseService = databaseService ?? throw new ArgumentNullException(nameof(databaseService));
            LoadTypeTransfers();

            AddCommand = new RelayCommand(AddTypeTransfer);
            EditCommand = new RelayCommand(EditTypeTransfer, CanExecuteEditDelete);
            DeleteCommand = new RelayCommand(DeleteTypeTransfer, CanExecuteEditDelete);
        }

        private void LoadTypeTransfers()
        {
            try
            {
                TypeTransfers = new ObservableCollection<TypeTransfer>(_databaseService.GetTypeTransfers());
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки типов переводов: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                TypeTransfers = new ObservableCollection<TypeTransfer>(); 
            }
        }

        private void AddTypeTransfer(object parameter)
        {
            var newType = new TypeTransfer();
            var viewModel = new TypeTransferEditViewModel(newType, _databaseService, true);
            var window = new TypeTransferEditWindow(viewModel);

            if (window.ShowDialog() == true)
            {
                LoadTypeTransfers();
            }
        }

        private void EditTypeTransfer(object parameter)
        {
            if (SelectedTypeTransfer == null) return;

            var typeToEdit = new TypeTransfer
            {
                ID_TypeTransfer = SelectedTypeTransfer.ID_TypeTransfer,
                TypeTransferName = SelectedTypeTransfer.TypeTransferName
            };

            var viewModel = new TypeTransferEditViewModel(typeToEdit, _databaseService, false);
            var window = new TypeTransferEditWindow(viewModel);

            if (window.ShowDialog() == true)
            {
                LoadTypeTransfers();
            }
        }

        private void DeleteTypeTransfer(object parameter)
        {
            if (SelectedTypeTransfer == null) return;

            bool isInUse = false;
            try
            {
                isInUse = _databaseService.IsTypeTransferInUse(SelectedTypeTransfer.ID_TypeTransfer);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка при проверке использования типа перевода: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            if (isInUse)
            {
                MessageBox.Show($"Тип перевода '{SelectedTypeTransfer.TypeTransferName}' не может быть удален, так как он используется.",
                               "Удаление невозможно", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            string confirmText = $"Вы уверены, что хотите удалить тип перевода: {SelectedTypeTransfer.TypeTransferName}?";
            if (MessageBox.Show(confirmText, "Подтверждение удаления", MessageBoxButton.YesNo, MessageBoxImage.Warning) == MessageBoxResult.Yes)
            {
                try
                {
                    _databaseService.DeleteTypeTransfer(SelectedTypeTransfer.ID_TypeTransfer);
                    LoadTypeTransfers();
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Ошибка при удалении: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }


        private bool CanExecuteEditDelete(object parameter)
        {
            return SelectedTypeTransfer != null;
        }
    }
}