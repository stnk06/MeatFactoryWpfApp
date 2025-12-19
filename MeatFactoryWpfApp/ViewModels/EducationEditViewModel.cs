using System;
using System.Windows;
using System.Windows.Input;
using MeatFactoryWpfApp.DataAccess;
using MeatFactoryWpfApp.Infrastructure;
using MeatFactoryWpfApp.Models;

namespace MeatFactoryWpfApp.ViewModels
{
    public class EducationEditViewModel : ObservableObject
    {
        private readonly DatabaseService _databaseService;
        private readonly bool _isNew;

        public event EventHandler<bool?> RequestClose;

        private Education _education;
        public Education Education
        {
            get => _education;
            set => SetProperty(ref _education, value);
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

        public EducationEditViewModel(Education education, DatabaseService databaseService, bool isNew)
        {
            _education = education;
            _databaseService = databaseService;
            _isNew = isNew;

            Title = _isNew ? "Добавление образования" : "Редактирование образования";
            SaveCommand = new RelayCommand(Save, CanSave);
        }

        private bool CanSave(object parameter)
        {
            if (string.IsNullOrWhiteSpace(Education.EducationName))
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
                    _databaseService.AddEducation(Education);
                }
                else
                {
                    _databaseService.UpdateEducation(Education);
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