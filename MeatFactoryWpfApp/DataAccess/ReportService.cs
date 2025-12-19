using System;
using System.Data;
using Microsoft.Data.SqlClient;
using System.Windows;

namespace MeatFactoryWpfApp.DataAccess
{
    public class ReportService
    {
        private readonly string _connectionString;

        public ReportService(string connectionString)
        {
            _connectionString = connectionString;
        }

        private DataTable ExecuteReportQuery(string query)
        {
            var dataTable = new DataTable();
            using (var conn = new SqlConnection(_connectionString))
            {
                using (var cmd = new SqlCommand(query, conn))
                {
                    try
                    {
                        conn.Open();
                        using (var adapter = new SqlDataAdapter(cmd))
                        {
                            adapter.Fill(dataTable);
                        }
                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show($"Ошибка выполнения запроса: {ex.Message}");
                    }
                }
            }
            return dataTable;
        }

        // Общая сводка
        public DataTable GetEmployeeActivityReport()
        {
            string query = @"
                SELECT 
                    ISNULL(d.Name_Department, 'Без отдела') AS [Отдел],
                    e.Surname + ' ' + e.Name + ' ' + ISNULL(e.Patronymic, '') AS [Сотрудник],
                    p.Name_Position AS [Должность],
                    ISNULL(TransferCounts.TotalTransfers, 0) AS [Переводов],
                    ISNULL(VacationCounts.TotalVacations, 0) AS [Отпусков],
                    ISNULL(MedicalCounts.TotalMedicals, 0) AS [Больничных],
                    e.WorkExperience AS [Стаж (лет)]
                FROM dbo.Employee e
                LEFT JOIN dbo.Employment emp ON e.ID_Employee = (SELECT TOP 1 ID_Employee FROM dbo.[Order] WHERE ID_Order = emp.ID_Order)
                LEFT JOIN dbo.Department d ON emp.ID_Department = d.ID
                LEFT JOIN dbo.Position p ON emp.ID_Position = p.ID
                LEFT JOIN (SELECT o.ID_Employee, COUNT(t.ID_Transfer) AS TotalTransfers FROM dbo.[Transfer] t JOIN dbo.[Order] o ON t.ID_Order = o.ID_Order GROUP BY o.ID_Employee) AS TransferCounts ON e.ID_Employee = TransferCounts.ID_Employee
                LEFT JOIN (SELECT o.ID_Employee, COUNT(v.ID_Vacation) AS TotalVacations FROM dbo.Vacation v JOIN dbo.[Order] o ON v.ID_Order = o.ID_Order GROUP BY o.ID_Employee) AS VacationCounts ON e.ID_Employee = VacationCounts.ID_Employee
                LEFT JOIN (SELECT o.ID_Employee, COUNT(m.ID_Medical) AS TotalMedicals FROM dbo.Medical m JOIN dbo.[Order] o ON m.ID_Order = o.ID_Order GROUP BY o.ID_Employee) AS MedicalCounts ON e.ID_Employee = MedicalCounts.ID_Employee
                ORDER BY d.Name_Department, e.Surname";
            return ExecuteReportQuery(query);
        }

        // Финансовый отчет
        public DataTable GetDepartmentFinancialReport()
        {
            string query = @"
                SELECT 
                    ISNULL(d.Name_Department, 'Без отдела') AS [Отдел],
                    COUNT(DISTINCT e.ID_Employee) AS [Кол-во сотрудников],
                    SUM(p.Salary) AS [Фонд окладов],
                    ISNULL(SUM(enc.[Sum]), 0) AS [Выплачено поощрений],
                    SUM(p.Salary) + ISNULL(SUM(enc.[Sum]), 0) AS [Общие затраты]
                FROM dbo.Department d
                JOIN dbo.Employment emp ON d.ID = emp.ID_Department
                JOIN dbo.Position p ON emp.ID_Position = p.ID
                JOIN dbo.[Order] o_emp ON emp.ID_Order = o_emp.ID_Order
                JOIN dbo.Employee e ON o_emp.ID_Employee = e.ID_Employee
                LEFT JOIN (
                    SELECT o.ID_Employee, SUM(en.[Sum]) as [Sum]
                    FROM dbo.Encouragement en
                    JOIN dbo.[Order] o ON en.ID_Order = o.ID_Order
                    GROUP BY o.ID_Employee
                ) enc ON e.ID_Employee = enc.ID_Employee
                GROUP BY d.Name_Department
                ORDER BY d.Name_Department";
            return ExecuteReportQuery(query);
        }

        // Статистика по типам отпусков
        public DataTable GetVacationTypeStatistics()
        {
            string query = @"
                SELECT 
                    tv.TypeVacation AS [Тип отпуска],
                    ISNULL(d.Name_Department, 'Без отдела') AS [Отдел],
                    COUNT(v.ID_Vacation) AS [Количество],
                    SUM(DATEDIFF(day, v.StartDate, v.EndDate) + 1) AS [Всего дней]
                FROM dbo.TypeVacation tv
                JOIN dbo.Vacation v ON tv.ID_TypeVacation = v.ID_TypeVacation
                JOIN dbo.[Order] o ON v.ID_Order = o.ID_Order
                JOIN dbo.Employment emp ON o.ID_Employee = (SELECT TOP 1 ID_Employee FROM dbo.[Order] WHERE ID_Order = emp.ID_Order)
                JOIN dbo.Department d ON emp.ID_Department = d.ID
                GROUP BY tv.TypeVacation, d.Name_Department
                ORDER BY tv.TypeVacation, d.Name_Department";
            return ExecuteReportQuery(query);
        }

        // НОВЫЙ ОТЧЕТ: Свод по поощрениям с группировкой по типу
        public DataTable GetEncouragementAnalysisReport()
        {
            string query = @"
                SELECT 
                    ISNULL(DeptData.Name_Department, 'Без отдела') AS [Отдел],
                    e.Surname + ' ' + e.Name + ' ' + ISNULL(e.Patronymic, '') AS [Сотрудник],
                    te.TypeEncouragement AS [Тип поощрения],
                    COUNT(en.ID_Encouragement) AS [Кол-во поощрений],
                    SUM(en.[Sum]) AS [Общая сумма]
                FROM dbo.Encouragement en
                JOIN dbo.[Order] o ON en.ID_Order = o.ID_Order
                JOIN dbo.TypeEncouragement te ON en.ID_TypeEncouragement = te.ID_TypeEncouragement
                JOIN dbo.Employee e ON o.ID_Employee = e.ID_Employee
                OUTER APPLY (
                    SELECT TOP 1 d.Name_Department
                    FROM dbo.Employment em
                    JOIN dbo.[Order] ord ON em.ID_Order = ord.ID_Order
                    JOIN dbo.Department d ON em.ID_Department = d.ID
                    WHERE ord.ID_Employee = e.ID_Employee
                    ORDER BY em.DateEmployment DESC
                ) AS DeptData
                GROUP BY DeptData.Name_Department, e.Surname, e.Name, e.Patronymic, te.TypeEncouragement
                ORDER BY DeptData.Name_Department, [Сотрудник]";
            return ExecuteReportQuery(query);
        }

        // Детализация отсутствия
        public DataTable GetAbsenceAnalysisReport()
        {
            string query = @"
                SELECT 
                    Data.DepartmentName AS [Отдел],
                    Data.EmployeeName AS [Сотрудник],
                    Data.Reason AS [Причина],
                    Data.StartDate AS [Начало],
                    Data.EndDate AS [Конец],
                    Data.Days AS [Дней]
                FROM (
                    -- Отпуска
                    SELECT 
                        ISNULL(d.Name_Department, 'Без отдела') AS DepartmentName, 
                        e.Surname + ' ' + e.Name + ' ' + ISNULL(e.Patronymic, '') AS EmployeeName,
                        tv.TypeVacation AS Reason,
                        v.StartDate,
                        v.EndDate,
                        DATEDIFF(day, v.StartDate, v.EndDate) + 1 AS Days
                    FROM dbo.Vacation v
                    JOIN dbo.[Order] o ON v.ID_Order = o.ID_Order
                    JOIN dbo.Employee e ON o.ID_Employee = e.ID_Employee
                    JOIN dbo.TypeVacation tv ON v.ID_TypeVacation = tv.ID_TypeVacation
                    OUTER APPLY (
                        SELECT TOP 1 d.Name_Department
                        FROM dbo.Employment em
                        JOIN dbo.[Order] ord ON em.ID_Order = ord.ID_Order
                        JOIN dbo.Department d ON em.ID_Department = d.ID
                        WHERE ord.ID_Employee = o.ID_Employee
                        ORDER BY em.DateEmployment DESC
                    ) AS d

                    UNION ALL

                    -- Больничные
                    SELECT 
                        ISNULL(d.Name_Department, 'Без отдела'), 
                        e.Surname + ' ' + e.Name + ' ' + ISNULL(e.Patronymic, ''),
                        N'Больничный лист',
                        m.StartDate,
                        m.EndDate,
                        DATEDIFF(day, m.StartDate, m.EndDate) + 1
                    FROM dbo.Medical m
                    JOIN dbo.[Order] o ON m.ID_Order = o.ID_Order
                    JOIN dbo.Employee e ON o.ID_Employee = e.ID_Employee
                    OUTER APPLY (
                        SELECT TOP 1 d.Name_Department
                        FROM dbo.Employment em
                        JOIN dbo.[Order] ord ON em.ID_Order = ord.ID_Order
                        JOIN dbo.Department d ON em.ID_Department = d.ID
                        WHERE ord.ID_Employee = o.ID_Employee
                        ORDER BY em.DateEmployment DESC
                    ) AS d
                ) AS Data
                ORDER BY Data.DepartmentName, Data.StartDate";
            return ExecuteReportQuery(query);
        }
    }
}