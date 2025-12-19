using System;
using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Input;
using MeatFactoryWpfApp.DataAccess;
using MeatFactoryWpfApp.Infrastructure;
using MeatFactoryWpfApp.Models;
using MeatFactoryWpfApp.Views;
using Microsoft.Data.SqlClient;
using System.Diagnostics; 
using System.Linq; 

namespace MeatFactoryWpfApp.ViewModels
{
    public class EducationViewModel : ObservableObject
    {
        private readonly DatabaseService _databaseService;

        private readonly ObservableCollection<Education> _educations = new ObservableCollection<Education>();
        public ObservableCollection<Education> Educations => _educations; 

        private Education _selectedEducation;
        public Education SelectedEducation
        {
            get => _selectedEducation;
            set => SetProperty(ref _selectedEducation, value);
        }

        public ICommand AddCommand { get; }
        public ICommand EditCommand { get; }
        public ICommand DeleteCommand { get; }

        public EducationViewModel(DatabaseService databaseService)
        {
            _databaseService = databaseService ?? throw new ArgumentNullException(nameof(databaseService));
            LoadEducations(); 

            AddCommand = new RelayCommand(AddEducation);
            EditCommand = new RelayCommand(EditEducation, CanExecuteEditDelete);
            DeleteCommand = new RelayCommand(DeleteEducation, CanExecuteEditDelete);
        }

        private void LoadEducations()
        {
            try
            {
                var loadedEducations = _databaseService.GetEducations();

                Debug.WriteLine($"LoadEducations called. Found {loadedEducations.Count} items.");
                foreach (var edu in loadedEducations.Take(5)) 
                {
                    Debug.WriteLine($"  ID: {edu.ID_Education}, Name: '{edu.EducationName}'");
                }
                if (loadedEducations.Any(e => string.IsNullOrEmpty(e.EducationName)))
                {
                    Debug.WriteLine("!!! Warning: Found items with empty EducationName!");
                }

                Educations.Clear();
                foreach (var edu in loadedEducations)
                {
                    Educations.Add(edu);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки образования: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                Educations.Clear(); 
            }
        }


        private void AddEducation(object parameter)
        {
            var newEducation = new Education();
            var viewModel = new EducationEditViewModel(newEducation, _databaseService, true);
            var window = new EducationEditWindow(viewModel);

            if (window.ShowDialog() == true)
            {
                LoadEducations();
            }
        }

        private void EditEducation(object parameter)
        {
            if (SelectedEducation == null) return;

            var educationToEdit = new Education
            {
                ID_Education = SelectedEducation.ID_Education,
                EducationName = SelectedEducation.EducationName
            };

            var viewModel = new EducationEditViewModel(educationToEdit, _databaseService, false);
            var window = new EducationEditWindow(viewModel);

            if (window.ShowDialog() == true)
            {
                LoadEducations(); 
            }
        }

        private void DeleteEducation(object parameter)
        {
            if (SelectedEducation == null) return;

            bool isInUse = false;
            try
            {
                isInUse = _databaseService.IsEducationInUse(SelectedEducation.ID_Education);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка при проверке использования образования: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                return; 
            }

            if (isInUse)
            {
                MessageBox.Show($"Образование '{SelectedEducation.EducationName}' не может быть удалено, так как оно используется сотрудниками.",
                                "Удаление невозможно", MessageBoxButton.OK, MessageBoxImage.Warning);
                return; 
            }


            string confirmText = $"Вы уверены, что хотите удалить образование: {SelectedEducation.EducationName}?";
            if (MessageBox.Show(confirmText, "Подтверждение удаления", MessageBoxButton.YesNo, MessageBoxImage.Warning) == MessageBoxResult.Yes)
            {
                try
                {
                    _databaseService.DeleteEducation(SelectedEducation.ID_Education);
                    LoadEducations(); 
                }
                catch (Exception ex) 
                {
                    MessageBox.Show($"Ошибка при удалении: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }


        private bool CanExecuteEditDelete(object parameter)
        {
            return SelectedEducation != null;
        }
    }
}

