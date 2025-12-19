using MeatFactoryWpfApp.Models;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Diagnostics;
using System.Linq;
using System.Windows;

namespace MeatFactoryWpfApp.Infrastructure
{
    public class PdfExportService
    {
        // Цветовая палитра
        private const string PrimaryColor = "#D32F2F";      // Основной красный
        private const string SecondaryColor = "#455A64";    // Дополнительный цвет (серый, используется в архиве)
        private const string HeaderTextColor = "#FFFFFF";   // Белый текст заголовков
        private const string BorderColor = "#E0E0E0";       // Цвет границ (светло-серый)
        private const string GroupHeaderBg = "#EEEEEE";     // Фон заголовка группы
        private const string ZebraBg = "#FAFAFA";           // Фон четных строк (очень светлый)

        public void ExportReportToPdf(DataTable dataTable, string title, string filePath)
        {
            if (dataTable == null || dataTable.Rows.Count == 0)
            {
                MessageBox.Show("Нет данных для экспорта.", "Информация", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            try
            {
                int columnCount = dataTable.Columns.Count;
                bool[] isNumeric = new bool[columnCount];

                // Анализ типов колонок
                for (int i = 0; i < columnCount; i++)
                {
                    Type type = dataTable.Columns[i].DataType;
                    isNumeric[i] = type == typeof(decimal) || type == typeof(double) || type == typeof(int) || type == typeof(float) || type == typeof(long);
                }

                decimal[] grandTotals = new decimal[columnCount];
                decimal[] groupTotals = new decimal[columnCount];

                Document.Create(container =>
                {
                    container.Page(page =>
                    {
                        // Настройка страницы
                        if (columnCount > 5) page.Size(PageSizes.A4.Landscape());
                        else page.Size(PageSizes.A4);

                        page.Margin(1.5f, Unit.Centimetre);
                        page.DefaultTextStyle(x => x.FontFamily("Segoe UI").FontSize(9)); // Чуть уменьшили шрифт для плотности

                        // 1. ШАПКА
                        page.Header().PaddingBottom(10).Row(row =>
                        {
                            row.RelativeItem().Column(col =>
                            {
                                col.Item().Text("ООО ТД «БРЯНСКИЙ МЯСОКОМБИНАТ»").FontSize(14).SemiBold().FontColor(PrimaryColor);
                                col.Item().Text("Служба управления персоналом").FontSize(10).FontColor(Colors.Grey.Darken1);
                            });
                            row.RelativeItem().AlignRight().Column(col =>
                            {
                                col.Item().Text(title.ToUpper()).FontSize(14).Black().Bold();
                                col.Item().Text($"Сформировано: {DateTime.Now:dd.MM.yyyy HH:mm}").FontSize(8).FontColor(Colors.Grey.Darken1);
                            });
                        });

                        // 2. ТАБЛИЦА
                        page.Content().Table(table =>
                        {
                            table.ColumnsDefinition(columns =>
                            {
                                for (int i = 0; i < columnCount; i++) columns.RelativeColumn();
                            });

                            // Заголовки столбцов
                            table.Header(header =>
                            {
                                foreach (DataColumn col in dataTable.Columns)
                                {
                                    header.Cell().Element(CellStyle).Text(col.ColumnName).SemiBold();
                                }

                                QuestPDF.Infrastructure.IContainer CellStyle(QuestPDF.Infrastructure.IContainer c) =>
                                    c.Background(PrimaryColor)
                                     .Border(1).BorderColor(Colors.White) // Белые разделители в шапке
                                     .PaddingVertical(6).PaddingHorizontal(4)
                                     .AlignCenter()
                                     .DefaultTextStyle(t => t.Color(Colors.White).FontSize(10));
                            });

                            string lastGroupValue = null;
                            uint rowIndex = 0;

                            for (int i = 0; i < dataTable.Rows.Count; i++)
                            {
                                DataRow row = dataTable.Rows[i];
                                string currentGroup = row[0]?.ToString();

                                // --- ИТОГИ ГРУППЫ (при смене) ---
                                if (lastGroupValue != null && currentGroup != lastGroupValue)
                                {
                                    RenderSummaryRow(table, $"Итого по '{lastGroupValue}':", groupTotals, isNumeric, columnCount, isSubtotal: true);
                                    Array.Clear(groupTotals, 0, groupTotals.Length);
                                }

                                // --- ЗАГОЛОВОК НОВОЙ ГРУППЫ ---
                                if (currentGroup != lastGroupValue)
                                {
                                    // Пустая строка отступа перед новой группой (если не первая)
                                    if (lastGroupValue != null)
                                        table.Cell().ColumnSpan((uint)columnCount).Height(10);

                                    table.Cell().ColumnSpan((uint)columnCount)
                                        .Background(GroupHeaderBg)
                                        .Border(1).BorderColor(BorderColor)
                                        .Padding(6)
                                        .Text(currentGroup).Bold().FontSize(10).FontColor(PrimaryColor);

                                    lastGroupValue = currentGroup;
                                    rowIndex = 0; // Сброс зебры для новой группы
                                }

                                // --- СТРОКА ДАННЫХ ---
                                for (int j = 0; j < columnCount; j++)
                                {
                                    var cell = table.Cell().Element(e => DataCellStyle(e, rowIndex, j == columnCount - 1));

                                    // Пусто в первой колонке, чтобы не дублировать название группы
                                    string val = (j == 0) ? "" : FormatValue(row[j]);
                                    cell.Text(val);

                                    // Накопление сумм
                                    if (isNumeric[j] && row[j] != DBNull.Value)
                                    {
                                        decimal d = Convert.ToDecimal(row[j]);
                                        groupTotals[j] += d;
                                        grandTotals[j] += d;
                                    }
                                }
                                rowIndex++;
                            }

                            // Итог последней группы
                            if (lastGroupValue != null)
                                RenderSummaryRow(table, $"Итого по '{lastGroupValue}':", groupTotals, isNumeric, columnCount, isSubtotal: true);

                            // Отступ перед общим итогом
                            table.Cell().ColumnSpan((uint)columnCount).Height(15);

                            // --- ОБЩИЙ ИТОГ ---
                            RenderSummaryRow(table, "ВСЕГО ПО ПРЕДПРИЯТИЮ:", grandTotals, isNumeric, columnCount, isSubtotal: false);
                        });

                        // 3. ПОДВАЛ
                        page.Footer().PaddingTop(10).Row(row =>
                        {
                            row.RelativeItem().Text("Система MeatFactory HR").FontSize(8).FontColor(Colors.Grey.Medium);
                            row.RelativeItem().AlignRight().Text(x => {
                                x.Span("Стр. ");
                                x.CurrentPageNumber();
                                x.Span(" / ");
                                x.TotalPages();
                            });
                        });
                    });
                }).GeneratePdf(filePath);

                ShowSuccess(filePath);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка при экспорте: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        // Рендер строки итогов
        private void RenderSummaryRow(TableDescriptor table, string label, decimal[] sums, bool[] isNumeric, int cols, bool isSubtotal)
        {
            for (int i = 0; i < cols; i++)
            {
                var cell = table.Cell().Element(e => isSubtotal ? SubtotalStyle(e) : GrandTotalStyle(e));

                if (i == 0)
                    cell.Text(label).Bold().AlignRight(); // Текст "Итого" прижат вправо к цифрам
                else if (isNumeric[i])
                    cell.Text(FormatValue(sums[i])).Bold();
                else
                    cell.Text("");
            }

            // Стиль подытога (группы)
            QuestPDF.Infrastructure.IContainer SubtotalStyle(QuestPDF.Infrastructure.IContainer c) =>
                c.Background(Colors.White)
                 .BorderBottom(1).BorderColor(Colors.Black) // Четкая черная линия снизу
                 .BorderTop(1).BorderColor(BorderColor)
                 .BorderRight(1).BorderColor(BorderColor)
                 .Padding(5);

            // Стиль общего итога
            QuestPDF.Infrastructure.IContainer GrandTotalStyle(QuestPDF.Infrastructure.IContainer c) =>
                c.Background(GroupHeaderBg)
                 .BorderTop(2).BorderColor(PrimaryColor) // Жирная красная линия сверху
                 .BorderBottom(2).BorderColor(PrimaryColor)
                 .BorderRight(1).BorderColor(BorderColor)
                 .Padding(8);
        }

        // Стиль ячейки данных с границами
        private QuestPDF.Infrastructure.IContainer DataCellStyle(QuestPDF.Infrastructure.IContainer c, uint index, bool isLastColumn)
        {
            var style = c.BorderBottom(1).BorderColor(BorderColor)
                         .BorderLeft(1).BorderColor(BorderColor) // Вертикальная черта слева
                         .PaddingVertical(4).PaddingHorizontal(4);

            if (isLastColumn)
                style = style.BorderRight(1).BorderColor(BorderColor); // Закрываем таблицу справа

            return index % 2 == 0 ? style : style.Background(ZebraBg);
        }

        private string FormatValue(object v)
        {
            if (v == null || v == DBNull.Value) return "-";
            if (v is DateTime d) return d.ToString("dd.MM.yyyy");
            if (v is decimal m) return m.ToString("N2");
            if (v is double db) return db.ToString("N2");
            if (v is float f) return f.ToString("N2");
            if (v is int i) return i.ToString("N0");
            return v.ToString();
        }

        private void ShowSuccess(string path)
        {
            if (MessageBox.Show("PDF успешно сформирован. Открыть файл?", "Экспорт", MessageBoxButton.YesNo, MessageBoxImage.Question) == MessageBoxResult.Yes)
            {
                Process.Start(new ProcessStartInfo(path) { UseShellExecute = true });
            }
        }

        public void ExportVacationsToPdf(ICollectionView v, string p) => ExportReportToPdf(ToDataTable(v), "Отчет по отпускам", p);
        public void ExportMedicalsToPdf(ICollectionView v, string p) => ExportReportToPdf(ToDataTable(v), "Отчет по больничным", p);
        public void ExportDismissalsToPdf(ICollectionView v, string p) => ExportReportToPdf(ToDataTable(v), "Отчет по увольнениям", p);

        private DataTable ToDataTable(ICollectionView view)
        {
            var dt = new DataTable();
            if (view == null) return dt;
            var list = view.Cast<object>().ToList();
            if (!list.Any()) return dt;
            var props = list.First().GetType().GetProperties().Where(p => p.GetCustomAttributes(typeof(DisplayNameAttribute), true).Any()).ToList();
            foreach (var p in props) dt.Columns.Add((p.GetCustomAttributes(typeof(DisplayNameAttribute), true).First() as DisplayNameAttribute).DisplayName, Nullable.GetUnderlyingType(p.PropertyType) ?? p.PropertyType);
            foreach (var item in list) dt.Rows.Add(props.Select(p => p.GetValue(item) ?? DBNull.Value).ToArray());
            return dt;
        }

        // Метод архива оставлен без изменений визуальной части для краткости, он использует свои стили
        public void ExportArchiveToPdf(ArchiveEmployee employee, IEnumerable<ArchiveOrder> orders, string filePath)
        {
            try
            {
                Document.Create(container => {
                    container.Page(page => {
                        page.Size(PageSizes.A4);
                        page.Margin(1.5f, Unit.Centimetre);
                        page.DefaultTextStyle(x => x.FontFamily("Segoe UI").FontSize(11));
                        page.Header().Column(col => {
                            col.Item().Text("АРХИВНАЯ СПРАВКА").FontSize(18).ExtraBold().FontColor(PrimaryColor).AlignCenter();
                            col.Item().PaddingTop(5).Text($"Дата: {DateTime.Now:dd.MM.yyyy}").AlignRight().FontSize(10);
                        });
                        page.Content().PaddingVertical(20).Column(col => {
                            col.Item().Text($"Сотрудник: {employee.FullName}").Bold().FontSize(12);
                            col.Item().PaddingTop(10).Table(table => {
                                table.ColumnsDefinition(c => { c.ConstantColumn(80); c.ConstantColumn(80); c.RelativeColumn(); });
                                table.Header(h => {
                                    h.Cell().Background(SecondaryColor).Padding(5).Text("№").FontColor("#FFF");
                                    h.Cell().Background(SecondaryColor).Padding(5).Text("Дата").FontColor("#FFF");
                                    h.Cell().Background(SecondaryColor).Padding(5).Text("Основание").FontColor("#FFF");
                                });
                                foreach (var o in orders)
                                {
                                    table.Cell().Border(1).BorderColor(BorderColor).Padding(5).Text(o.OrderNumber);
                                    table.Cell().Border(1).BorderColor(BorderColor).Padding(5).Text(o.OrderDate?.ToString("dd.MM.yyyy"));
                                    table.Cell().Border(1).BorderColor(BorderColor).Padding(5).Text(o.Reason);
                                }
                            });
                        });
                    });
                }).GeneratePdf(filePath);
                ShowSuccess(filePath);
            }
            catch (Exception ex) { MessageBox.Show(ex.Message); }
        }
    }
}