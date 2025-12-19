using MeatFactoryWpfApp.DataAccess;
using MeatFactoryWpfApp.Infrastructure;
using MeatFactoryWpfApp.Models;
using MeatFactoryWpfApp.Views;
using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Input;

namespace MeatFactoryWpfApp.ViewModels
{
    public class ArchiveViewModel : ObservableObject
    {
        private readonly ArchiveService _archiveService;

        private ObservableCollection<ArchiveEmployee> _archivedEmployees;
        public ObservableCollection<ArchiveEmployee> ArchivedEmployees
        {
            get => _archivedEmployees;
            set => SetProperty(ref _archivedEmployees, value);
        }

        private ArchiveEmployee _selectedArchiveEmployee;
        public ArchiveEmployee SelectedArchiveEmployee
        {
            get => _selectedArchiveEmployee;
            set
            {
                if (SetProperty(ref _selectedArchiveEmployee, value))
                {
                    (ViewDetailsCommand as RelayCommand)?.RaiseCanExecuteChanged();
                }
            }
        }

        public ICommand RefreshCommand { get; }
        public ICommand ViewDetailsCommand { get; }

        public ArchiveViewModel(ArchiveService archiveService)
        {
            _archiveService = archiveService;

            RefreshCommand = new RelayCommand(_ => LoadArchive());
            ViewDetailsCommand = new RelayCommand(_ => ShowDetails(), _ => SelectedArchiveEmployee != null);

            LoadArchive();
        }

        public void LoadArchive()
        {
            if (_archiveService != null)
            {
                ArchivedEmployees = new ObservableCollection<ArchiveEmployee>(_archiveService.GetArchivedEmployees());
            }
        }

        private void ShowDetails()
        {
            if (SelectedArchiveEmployee == null) return;

            var detailsVM = new ArchiveDetailsViewModel(SelectedArchiveEmployee, _archiveService);
            var detailsWindow = new ArchiveDetailsWindow(detailsVM);
            detailsWindow.ShowDialog();
        }
    }
}