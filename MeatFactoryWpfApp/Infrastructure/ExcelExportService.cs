using System;
using System.Collections;
using System.Collections.Generic; 
using System.ComponentModel;
using System.Linq;
using System.Reflection;
using System.Windows;
using ClosedXML.Excel;

namespace MeatFactoryWpfApp.Infrastructure
{
    public class ExcelExportService
    {
        public void ExportToExcel<T>(IEnumerable items, string sheetName, string filePath)
        {
            try
            {
                var list = items.Cast<T>().ToList();
                if (!list.Any())
                {
                    MessageBox.Show("Нет данных для экспорта.", "Экспорт Excel", MessageBoxButton.OK, MessageBoxImage.Information);
                    return;
                }

                using (var workbook = new XLWorkbook())
                {
                    string safeSheetName = new string(sheetName.Take(30).ToArray());
                    var worksheet = workbook.Worksheets.Add(safeSheetName);

                    var properties = typeof(T).GetProperties()
                        .Select(p => new
                        {
                            Property = p,
                            DisplayNameAttr = p.GetCustomAttribute<DisplayNameAttribute>()
                        })
                        .Where(p => p.DisplayNameAttr != null)
                        .OrderBy(p => GetPropertyOrder(p.Property))
                        .ToList();

                    int colIdx = 1;
                    var usedHeaders = new HashSet<string>(); 

                    foreach (var propInfo in properties)
                    {
                        string header = propInfo.DisplayNameAttr.DisplayName;

                        if (usedHeaders.Contains(header))
                        {
                            int i = 1;
                            while (usedHeaders.Contains($"{header} ({i})")) i++;
                            header = $"{header} ({i})";
                        }
                        usedHeaders.Add(header);

                        worksheet.Cell(1, colIdx).Value = header;
                        worksheet.Cell(1, colIdx).Style.Font.Bold = true;
                        worksheet.Cell(1, colIdx).Style.Fill.BackgroundColor = XLColor.LightGray; 
                        worksheet.Cell(1, colIdx).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
                        colIdx++;
                    }

                    int rowIdx = 2;
                    foreach (var item in list)
                    {
                        colIdx = 1;
                        foreach (var propInfo in properties)
                        {
                            var value = propInfo.Property.GetValue(item);

                            if (value is DateTime dtValue)
                            {
                                worksheet.Cell(rowIdx, colIdx).Value = dtValue;
                                worksheet.Cell(rowIdx, colIdx).Style.DateFormat.Format = "dd.MM.yyyy";
                            }
                            else if (value is decimal decValue)
                            {
                                worksheet.Cell(rowIdx, colIdx).Value = decValue;
                                worksheet.Cell(rowIdx, colIdx).Style.NumberFormat.Format = "#,##0.00 ₽";
                            }
                            else
                            {
                                worksheet.Cell(rowIdx, colIdx).Value = value?.ToString() ?? string.Empty;
                            }
                            colIdx++;
                        }
                        rowIdx++;
                    }

                    worksheet.Columns().AdjustToContents();
                    workbook.SaveAs(filePath);
                }

                MessageBox.Show($"Данные успешно экспортированы в Excel:\n{filePath}", "Экспорт завершен", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка при экспорте в Excel: {ex.Message}", "Ошибка экспорта", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private int GetPropertyOrder(PropertyInfo propertyInfo)
        {
            return int.MaxValue;
        }
    }
}