using System;
using System.Windows;
using System.Windows.Input;
using MeatFactoryWpfApp.DataAccess;
using MeatFactoryWpfApp.Infrastructure;
using MeatFactoryWpfApp.Models;

namespace MeatFactoryWpfApp.ViewModels
{
    public class TypeVacationEditViewModel : ObservableObject
    {
        private readonly DatabaseService _databaseService;
        private readonly bool _isNew;

        public event EventHandler<bool?> RequestClose;

        private TypeVacation _typeVacation;
        public TypeVacation TypeVacation
        {
            get => _typeVacation;
            set => SetProperty(ref _typeVacation, value);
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

        public TypeVacationEditViewModel(TypeVacation typeVacation, DatabaseService databaseService, bool isNew)
        {
            _typeVacation = typeVacation;
            _databaseService = databaseService;
            _isNew = isNew;

            Title = _isNew ? "Добавление типа отпуска" : "Редактирование типа отпуска";
            SaveCommand = new RelayCommand(Save, CanSave);
        }

        private bool CanSave(object parameter)
        {
            if (string.IsNullOrWhiteSpace(TypeVacation.TypeVacationName))
            {
                ErrorMessage = "Поле \"Тип отпуска\" не может быть пустым.";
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
                    _databaseService.AddTypeVacation(TypeVacation);
                }
                else
                {
                    _databaseService.UpdateTypeVacation(TypeVacation);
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
