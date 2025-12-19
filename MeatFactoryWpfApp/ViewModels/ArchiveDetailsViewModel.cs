using MeatFactoryWpfApp.DataAccess;
using MeatFactoryWpfApp.Infrastructure;
using MeatFactoryWpfApp.Models;
using Microsoft.Win32;
using System;
using System.Collections.ObjectModel;
using System.Windows.Input;

namespace MeatFactoryWpfApp.ViewModels
{
    public class ArchiveDetailsViewModel : ObservableObject
    {
        private readonly ArchiveService _archiveService;
        private readonly PdfExportService _pdfExportService;

        public ArchiveEmployee SelectedEmployee { get; }
        public string Title => $"Архив: {SelectedEmployee.FullName}";
        public ObservableCollection<ArchiveOrder> ArchiveOrders { get; set; }

        public ICommand ExportPdfCommand { get; }

        public ArchiveDetailsViewModel(ArchiveEmployee employee, ArchiveService archiveService)
        {
            SelectedEmployee = employee;
            _archiveService = archiveService;
            _pdfExportService = new PdfExportService();
            ArchiveOrders = new ObservableCollection<ArchiveOrder>(_archiveService.GetArchiveOrdersByEmployee(employee.Original_ID_Employee));

            ExportPdfCommand = new RelayCommand(_ => ExportToPdf());
        }

        private void ExportToPdf()
        {
            SaveFileDialog saveFileDialog = new SaveFileDialog
            {
                Filter = "PDF файл (*.pdf)|*.pdf",
                Title = $"Сохранить архив {SelectedEmployee.Surname}",
                FileName = $"Архив_{SelectedEmployee.Surname}_{DateTime.Now:yyyyMMdd}.pdf"
            };

            if (saveFileDialog.ShowDialog() == true)
            {
                _pdfExportService.ExportArchiveToPdf(SelectedEmployee, ArchiveOrders, saveFileDialog.FileName);
            }
        }
    }
}