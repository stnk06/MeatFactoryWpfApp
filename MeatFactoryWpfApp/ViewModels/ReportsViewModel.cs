using MeatFactoryWpfApp.DataAccess;
using MeatFactoryWpfApp.Infrastructure;
using System.Collections.ObjectModel;
using System.Data;
using System.Windows.Input;
using System;
using System.Windows;
using Microsoft.Win32;

namespace MeatFactoryWpfApp.ViewModels
{
    public class ReportsViewModel : ObservableObject
    {
        private readonly ReportService _reportService;
        private readonly PdfExportService _pdfExportService;

        private ObservableCollection<string> _reportNames;
        public ObservableCollection<string> ReportNames
        {
            get => _reportNames;
            set => SetProperty(ref _reportNames, value);
        }

        private string _selectedReportName;
        public string SelectedReportName
        {
            get => _selectedReportName;
            set
            {
                SetProperty(ref _selectedReportName, value);
                ReportData = null;
            }
        }

        private DataTable _reportData;
        public DataTable ReportData
        {
            get => _reportData;
            set => SetProperty(ref _reportData, value);
        }

        public ICommand GenerateReportCommand { get; }
        public ICommand ExportPdfCommand { get; }

        public ReportsViewModel(ReportService reportService, PdfExportService pdfExportService)
        {
            _reportService = reportService;
            _pdfExportService = pdfExportService;
            ReportNames = new ObservableCollection<string>
            {
                "Сводка по активности сотрудников",
                "Финансовый отчет по отделам (с итогами)", // Добавлен
                "Статистика типов отпусков (детальная)", // Добавлен
                "Анализ поощрений по типам",
                "Анализ отсутствия по отделам"
            };
            GenerateReportCommand = new RelayCommand(GenerateReport, CanGenerateReport);
            ExportPdfCommand = new RelayCommand(ExportToPdf, CanExportPdf);
        }

        private bool CanGenerateReport(object parameter)
        {
            return !string.IsNullOrEmpty(SelectedReportName);
        }

        private void GenerateReport(object parameter)
        {
            if (!CanGenerateReport(null)) return;

            try
            {
                switch (SelectedReportName)
                {
                    case "Сводка по активности сотрудников":
                        ReportData = _reportService.GetEmployeeActivityReport();
                        break;
                    case "Финансовый отчет по отделам (с итогами)":
                        ReportData = _reportService.GetDepartmentFinancialReport();
                        break;
                    case "Статистика типов отпусков (детальная)":
                        ReportData = _reportService.GetVacationTypeStatistics();
                        break;
                    case "Анализ поощрений по типам":
                        ReportData = _reportService.GetEncouragementAnalysisReport();
                        break;
                    case "Анализ отсутствия по отделам":
                        ReportData = _reportService.GetAbsenceAnalysisReport();
                        break;
                    default:
                        ReportData = null;
                        break;
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка при формировании отчета: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                ReportData = null;
            }
        }

        private bool CanExportPdf(object parameter)
        {
            return ReportData != null && ReportData.Rows.Count > 0 && !string.IsNullOrEmpty(SelectedReportName);
        }

        private void ExportToPdf(object parameter)
        {
            if (!CanExportPdf(null))
            {
                MessageBox.Show("Сначала сформируйте отчет для экспорта.", "Нет данных", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            SaveFileDialog saveFileDialog = new SaveFileDialog
            {
                Filter = "PDF файл (*.pdf)|*.pdf",
                Title = "Сохранить отчет как PDF",
                FileName = $"{SelectedReportName.Replace(' ', '_').Replace('.', ' ')}_{DateTime.Now:yyyyMMdd_HHmmss}.pdf"
            };

            if (saveFileDialog.ShowDialog() == true)
            {
                _pdfExportService.ExportReportToPdf(ReportData, SelectedReportName, saveFileDialog.FileName);
            }
        }
    }
}