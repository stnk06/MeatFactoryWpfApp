using System;
using System.Collections.Generic;
using System.Reflection;
using MeatFactoryWpfApp.Models;
using MeatFactoryWpfApp.DataAccess;
using System.Linq;

namespace MeatFactoryWpfApp.Infrastructure
{
    /// <summary>
    /// Сервис для формирования документов Microsoft Word (приказы, договоры, отчеты)
    /// </summary>
    public class WordExportService
    {
        private const string OrgName = "ООО ТД \"БМК\"";
        private const string OkpoCode = "22329686";

        // Константы Word (WdParagraphAlignment)
        private const int wdAlignParagraphLeft = 0;
        private const int wdAlignParagraphCenter = 1;
        private const int wdAlignParagraphRight = 2;

        // Константы стилей линий и границ
        private const int wdUnderlineSingle = 1;
        private const int wdLineStyleSingle = 1;
        private const int wdBorderTop = -1;
        private const int wdBorderBottom = -3;
        private const int wdBorderLeft = -4;
        private const int wdBorderRight = -2;

        /// <summary>
        /// Универсальный экспорт списка данных в таблицу Word
        /// </summary>
        public void ExportToWord<T>(IEnumerable<T> data, string title)
        {
            dynamic wordApp = CreateWordApp();
            if (wordApp == null) return;

            try
            {
                dynamic document = wordApp.Documents.Add();
                dynamic range = document.Content;
                ApplyFont(range, "Times New Roman", 14);

                dynamic titlePara = document.Content.Paragraphs.Add();
                titlePara.Range.Text = title;
                titlePara.Range.Font.Bold = 1;
                titlePara.Alignment = wdAlignParagraphCenter;
                titlePara.Range.InsertParagraphAfter();

                PropertyInfo[] properties = typeof(T).GetProperties();
                List<T> dataList = data.ToList();

                if (dataList.Count > 0)
                {
                    range = document.Content;
                    range.Start = range.End;

                    dynamic table = document.Tables.Add(range, dataList.Count + 1, properties.Length);
                    table.Borders.Enable = 1;

                    for (int i = 0; i < properties.Length; i++)
                    {
                        table.Cell(1, i + 1).Range.Text = properties[i].Name;
                        table.Cell(1, i + 1).Range.Font.Bold = 1;
                    }

                    for (int row = 0; row < dataList.Count; row++)
                    {
                        for (int col = 0; col < properties.Length; col++)
                        {
                            var value = properties[col].GetValue(dataList[row]);
                            table.Cell(row + 2, col + 1).Range.Text = value?.ToString() ?? "";
                        }
                    }
                }
                wordApp.Visible = true;
            }
            catch (Exception ex) { HandleExportError(ex); }
        }

        /// <summary>
        /// Экспорт трудового договора сотрудника
        /// </summary>
        public void ExportLaborContract(Employee emp, EmployeeFullProfile profile)
        {
            dynamic wordApp = CreateWordApp();
            if (wordApp == null) return;

            try
            {
                dynamic doc = wordApp.Documents.Add();
                dynamic range = doc.Content;
                ApplyFont(range, "Times New Roman", 12);

                string initialPatronymic = !string.IsNullOrEmpty(emp.Patronymic) ? $"{emp.Patronymic[0]}." : "";

                dynamic title = doc.Paragraphs.Add();
                title.Range.Text = "ТРУДОВОЙ ДОГОВОР № " + emp.ID_Employee + "/ТД";
                title.Range.Font.Bold = 1;
                title.Alignment = wdAlignParagraphCenter;
                title.Range.InsertParagraphAfter();

                dynamic cityDate = doc.Paragraphs.Add();
                cityDate.Range.Text = "г. Брянск                                          " + DateTime.Now.ToShortDateString();
                cityDate.Range.InsertParagraphAfter();

                range = doc.Content;
                range.Start = range.End;
                range.Text = $"\nООО ТД \"БМК\", именуемое в дальнейшем \"Работодатель\", в лице Директора Кузнецова И.А., с одной стороны, " +
                             $"и гражданин(ка) {emp.FullName}, именуемый(ая) в дальнейшем \"Работник\", заключили настоящий договор о нижеследующем:\n\n" +
                             $"1. ПРЕДМЕТ ДОГОВОРА\n" +
                             $"1.1. Работник принимается на работу в подразделение: {profile.Department} на должность: {profile.Position}.\n" +
                             $"1.2. Дата начала работы: {profile.EmploymentDate.ToShortDateString()}.\n" +
                             $"1.3. Работа является: основной.\n\n" +
                             $"2. ОПЛАТА ТРУДА\n" +
                             $"2.1. Работнику устанавливается должностной оклад в размере {profile.Salary:N2} рублей.\n\n" +
                             $"3. ОТПУСК\n" +
                             $"3.1. Работнику предоставляется ежегодный основной оплачиваемый отпуск продолжительностью 28 календарных дней.\n\n" +
                             $"ПОДПИСИ СТОРОН:\n\n" +
                             $"Работодатель: ___________ / Кузнецов И.А. /\n\n" +
                             $"Работник: ___________ / {emp.Surname} {emp.Name[0]}. {initialPatronymic} /";

                wordApp.Visible = true;
            }
            catch (Exception ex) { HandleExportError(ex); }
        }

        // --- ИСПРАВЛЕНИЕ ОШИБКИ CS1501: Восстановление перегрузок метода ---

        public void ExportOrderToWord(Order order) => ExportRealisticOrder(order);

        public void ExportOrderToWord(Order order, string titleOrPath) => ExportRealisticOrder(order);

        public void ExportOrderToWord(IEnumerable<Order> orders, string title) => ExportToWord(orders, title);

        /// <summary>
        /// Формирование приказа по унифицированной форме (Т-1, Т-5, Т-6, Т-8)
        /// </summary>
        public void ExportRealisticOrder(object model)
        {
            if (model == null) return;
            dynamic wordApp = CreateWordApp();
            if (wordApp == null) return;

            try
            {
                dynamic doc = wordApp.Documents.Add();
                doc.PageSetup.TopMargin = wordApp.CentimetersToPoints(1.5f);
                doc.PageSetup.BottomMargin = wordApp.CentimetersToPoints(1.5f);
                doc.PageSetup.LeftMargin = wordApp.CentimetersToPoints(2.5f);
                doc.PageSetup.RightMargin = wordApp.CentimetersToPoints(1.2f);

                string formNum = "Т-1";
                string formName = "о приеме работника на работу";
                string okud = "0301001";

                if (model is Dismissal) { formNum = "Т-8"; formName = "о прекращении трудового договора (увольнении)"; okud = "0301006"; }
                else if (model is Vacation) { formNum = "Т-6"; formName = "о предоставлении отпуска работнику"; okud = "0301005"; }
                else if (model is Transfer) { formNum = "Т-5"; formName = "о переводе работника на другую работу"; okud = "0301004"; }

                dynamic range = doc.Content;
                range.Text = $"Унифицированная форма № {formNum}\nУтверждена Постановлением Госкомстата\nРоссии от 05.01.2004 № 1\n";
                range.ParagraphFormat.Alignment = wdAlignParagraphRight;
                range.Font.Size = 8;
                range.Font.Name = "Arial";

                range.Start = range.End;
                range.InsertParagraphAfter();

                dynamic topTable = doc.Tables.Add(range, 2, 2);
                topTable.Columns[1].Width = wordApp.CentimetersToPoints(13.0f);
                topTable.Columns[2].Width = wordApp.CentimetersToPoints(4.0f);

                topTable.Cell(1, 1).Range.Text = OrgName;
                ApplyFont(topTable.Cell(1, 1).Range, "Times New Roman", 14, true);
                topTable.Cell(1, 1).Range.Font.Underline = wdUnderlineSingle;

                topTable.Cell(1, 2).Range.Text = "Код";
                topTable.Cell(1, 2).Range.ParagraphFormat.Alignment = wdAlignParagraphCenter;
                topTable.Cell(1, 2).Borders.Item(wdBorderLeft).LineStyle = wdLineStyleSingle;
                topTable.Cell(1, 2).Borders.Item(wdBorderRight).LineStyle = wdLineStyleSingle;
                topTable.Cell(1, 2).Borders.Item(wdBorderTop).LineStyle = wdLineStyleSingle;

                topTable.Cell(2, 1).Range.Text = "наименование организации";
                topTable.Cell(2, 1).Range.Font.Size = 8;
                topTable.Cell(2, 1).Range.ParagraphFormat.Alignment = wdAlignParagraphCenter;

                topTable.Cell(2, 2).Range.Text = $"Форма по ОКУД: {okud}\nпо ОКПО: {OkpoCode}";
                topTable.Cell(2, 2).Range.Font.Size = 9;
                topTable.Cell(2, 2).Borders.Item(wdBorderLeft).LineStyle = wdLineStyleSingle;
                topTable.Cell(2, 2).Borders.Item(wdBorderRight).LineStyle = wdLineStyleSingle;
                topTable.Cell(2, 2).Borders.Item(wdBorderBottom).LineStyle = wdLineStyleSingle;

                range = doc.Content;
                range.Start = range.End;
                range.InsertParagraphAfter();

                dynamic titlePara = doc.Content.Paragraphs.Add();
                titlePara.Range.Text = "ПРИКАЗ\n(распоряжение)";
                ApplyFont(titlePara.Range, "Times New Roman", 16, true);
                titlePara.Alignment = wdAlignParagraphCenter;

                dynamic subTitlePara = doc.Content.Paragraphs.Add();
                subTitlePara.Range.Text = formName;
                ApplyFont(subTitlePara.Range, "Times New Roman", 12, false);
                subTitlePara.Alignment = wdAlignParagraphCenter;

                string orderNum = GetSafeValue(model, "OrderNumber", "Number", "Id") ?? "_____";
                string orderDate = GetDateValue(model, "Date", "DismissalDate", "StartDate", "TransferDate")?.ToShortDateString() ?? DateTime.Now.ToShortDateString();

                range = doc.Content;
                range.Start = range.End;
                range.InsertParagraphAfter();
                dynamic metaTable = doc.Tables.Add(range, 2, 2);
                metaTable.Borders.Enable = 1;
                metaTable.Rows.Alignment = wdAlignParagraphCenter;
                metaTable.Cell(1, 1).Range.Text = "Номер документа";
                metaTable.Cell(1, 2).Range.Text = "Дата составления";
                metaTable.Cell(2, 1).Range.Text = orderNum;
                metaTable.Cell(2, 2).Range.Text = orderDate;
                ApplyFont(metaTable.Range, "Times New Roman", 12);

                InsertProfessionalBody(doc, model, wordApp);

                range = doc.Content;
                range.Start = range.End;
                range.InsertParagraphAfter();
                dynamic signPara = doc.Content.Paragraphs.Add();
                ApplyFont(signPara.Range, "Times New Roman", 14);
                signPara.Range.Text = $"\nРуководитель организации  Директор  __________ / Кузнецов И.А. /";

                dynamic signPara2 = doc.Content.Paragraphs.Add();
                signPara2.Range.Text = "\nС приказом работник ознакомлен  __________  \"__\" __________ 20__ г.";

                wordApp.Visible = true;
            }
            catch (Exception ex) { HandleExportError(ex); }
        }

        private void InsertProfessionalBody(dynamic doc, object model, dynamic wordApp)
        {
            dynamic range = doc.Content;
            range.Start = range.End;

            string empName = GetSafeValue(model, "EmployeeFullName", "FullName", "EmployeeName") ?? "_______________________________________________";
            string empId = GetSafeValue(model, "ID_Employee", "EmployeeId", "TabNumber") ?? "______";
            string department = GetSafeValue(model, "DepartmentName", "ToDepartmentName", "Department") ?? "_______________________________";
            string position = GetSafeValue(model, "PositionName", "NewPositionName", "Position") ?? "_______________________________";

            if (model is Dismissal)
            {
                dynamic preBodyPara = doc.Paragraphs.Add(range);
                ApplyFont(preBodyPara.Range, "Times New Roman", 14);
                preBodyPara.Range.Text = $"\nПрекратить действие трудового договора от \"__\" _________ 20_ г. № ____,";
                preBodyPara.Range.InsertParagraphAfter();
                preBodyPara.Range.Text = $"уволить {GetDateValue(model, "DateDismissal")?.ToLongDateString() ?? "_________"}";
                preBodyPara.Range.InsertParagraphAfter();
            }

            dynamic empTable = doc.Tables.Add(range, 1, 2);
            empTable.Columns[1].Width = wordApp.CentimetersToPoints(14.0f);
            empTable.Cell(1, 1).Range.Text = empName;
            ApplyFont(empTable.Cell(1, 1).Range, "Times New Roman", 14, true);
            empTable.Cell(1, 1).Range.Font.Underline = wdUnderlineSingle;
            empTable.Cell(1, 2).Range.Text = empId;
            empTable.Cell(1, 2).Borders.Enable = 1;

            range = doc.Content;
            range.Start = range.End;
            dynamic labelPara = doc.Paragraphs.Add();
            labelPara.Range.Text = "(фамилия, имя, отчество)                                             табельный номер";
            labelPara.Range.Font.Size = 8;
            labelPara.Alignment = wdAlignParagraphCenter;

            dynamic bodyPara = doc.Paragraphs.Add();
            ApplyFont(bodyPara.Range, "Times New Roman", 14);

            if (model is Vacation v)
            {
                DateTime? sDate = GetDateValue(model, "StartDate");
                DateTime? eDate = GetDateValue(model, "EndDate");
                int days = (sDate != null && eDate != null) ? (eDate.Value - sDate.Value).Days + 1 : 0;
                string vType = GetSafeValue(model, "TypeVacationName") ?? "ежегодный основной оплачиваемый отпуск";

                bodyPara.Range.Text = $"\nПредоставить отпуск за период работы с {sDate?.AddYears(-1).ToShortDateString()} по {sDate?.ToShortDateString()}\n" +
                                      $"\nВид отпуска: {vType}\n" +
                                      $"на {days} календарных дней\n" +
                                      $"с {sDate?.ToLongDateString()} по {eDate?.ToLongDateString()}";
            }
            else if (model is Transfer)
            {
                bodyPara.Range.Text = $"\nПеревести на другую работу в: {department}\n" +
                                      $"На должность: {position}\n" +
                                      $"\nОснование: {GetSafeValue(model, "Reason") ?? "Производственная необходимость"}";
            }
            else
            {
                bodyPara.Range.Text = $"\nВ подразделение: {department}\n" +
                                      $"На должность: {position}\n" +
                                      $"\nУсловия: основное место работы, бессрочно.";
            }
        }

        private void ApplyFont(dynamic range, string name, int size, bool bold = false)
        {
            range.Font.Name = name;
            range.Font.Size = size;
            range.Font.Bold = bold ? 1 : 0;
        }

        private dynamic CreateWordApp()
        {
            try
            {
                Type wordType = Type.GetTypeFromProgID("Word.Application");
                if (wordType == null) throw new Exception("Word не найден.");
                return Activator.CreateInstance(wordType);
            }
            catch { System.Windows.MessageBox.Show("Не удалось запустить Microsoft Word."); return null; }
        }

        private string GetSafeValue(object obj, params string[] names)
        {
            foreach (var n in names)
            {
                var p = obj.GetType().GetProperty(n);
                if (p != null) return p.GetValue(obj)?.ToString();
            }
            return null;
        }

        private DateTime? GetDateValue(object obj, params string[] names)
        {
            foreach (var n in names)
            {
                var p = obj.GetType().GetProperty(n);
                if (p != null && p.GetValue(obj) is DateTime dt) return dt;
            }
            return null;
        }

        private void HandleExportError(Exception ex)
        {
            System.Windows.MessageBox.Show($"Ошибка формирования документа: {ex.Message}");
        }
    }
}