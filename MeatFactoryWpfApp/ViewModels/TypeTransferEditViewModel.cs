using System;
using System.Windows;
using System.Windows.Input;
using MeatFactoryWpfApp.DataAccess;
using MeatFactoryWpfApp.Infrastructure;
using MeatFactoryWpfApp.Models;

namespace MeatFactoryWpfApp.ViewModels
{
    public class TypeTransferEditViewModel : ObservableObject
    {
        private readonly DatabaseService _databaseService;
        private readonly bool _isNew;

        public event EventHandler<bool?> RequestClose;

        private TypeTransfer _typeTransfer;
        public TypeTransfer TypeTransfer
        {
            get => _typeTransfer;
            set => SetProperty(ref _typeTransfer, value);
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

        public TypeTransferEditViewModel(TypeTransfer typeTransfer, DatabaseService databaseService, bool isNew)
        {
            _typeTransfer = typeTransfer;
            _databaseService = databaseService;
            _isNew = isNew;

            Title = _isNew ? "Добавление типа перевода" : "Редактирование типа перевода";
            SaveCommand = new RelayCommand(Save, CanSave);
        }

        private bool CanSave(object parameter)
        {
            if (string.IsNullOrWhiteSpace(TypeTransfer.TypeTransferName))
            {
                ErrorMessage = "Поле \"Тип перевода\" не может быть пустым.";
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
                    _databaseService.AddTypeTransfer(TypeTransfer);
                }
                else
                {
                    _databaseService.UpdateTypeTransfer(TypeTransfer);
                }
                RequestClose?.Invoke(this, true);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка при сохранении: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                RequestClose?.Invoke(this, false);
            }
        }
    }
}