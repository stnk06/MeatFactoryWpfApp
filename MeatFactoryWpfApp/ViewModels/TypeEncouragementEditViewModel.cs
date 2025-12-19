using System;
using System.Windows;
using System.Windows.Input;
using MeatFactoryWpfApp.DataAccess;
using MeatFactoryWpfApp.Infrastructure;
using MeatFactoryWpfApp.Models;

namespace MeatFactoryWpfApp.ViewModels
{
    public class TypeEncouragementEditViewModel : ObservableObject
    {
        private readonly DatabaseService _databaseService;
        private readonly bool _isNew;

        public event EventHandler<bool?> RequestClose;

        private TypeEncouragement _typeEncouragement;
        public TypeEncouragement TypeEncouragement
        {
            get => _typeEncouragement;
            set => SetProperty(ref _typeEncouragement, value);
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

        public TypeEncouragementEditViewModel(TypeEncouragement typeEncouragement, DatabaseService databaseService, bool isNew)
        {
            _typeEncouragement = typeEncouragement;
            _databaseService = databaseService;
            _isNew = isNew;

            Title = _isNew ? "Добавление типа поощрения" : "Редактирование типа поощрения";
            SaveCommand = new RelayCommand(Save, CanSave);
        }

        private bool CanSave(object parameter)
        {
            if (string.IsNullOrWhiteSpace(TypeEncouragement.TypeEncouragementName))
            {
                ErrorMessage = "Поле \"Тип поощрения\" не может быть пустым.";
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
                    _databaseService.AddTypeEncouragement(TypeEncouragement);
                }
                else
                {
                    _databaseService.UpdateTypeEncouragement(TypeEncouragement);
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