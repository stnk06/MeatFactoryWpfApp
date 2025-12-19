using MeatFactoryWpfApp.Models;
using Microsoft.Data.SqlClient;
using System;
using System.Collections.Generic;

namespace MeatFactoryWpfApp.DataAccess
{
    public class EmployeeStatusService
    {
        private readonly string _connectionString;

        public EmployeeStatusService(string connectionString)
        {
            _connectionString = connectionString;
        }

        public EmployeeFullProfile GetEmployeeProfile(int employeeId)
        {
            var profile = new EmployeeFullProfile();
            using (SqlConnection connection = new SqlConnection(_connectionString))
            {
                connection.Open();

                // 1. Текущий статус и дата возврата
                string statusQuery = @"
                    SELECT TOP 1
                        CASE 
                            WHEN d.ID_Dismissal IS NOT NULL THEN N'Уволен'
                            WHEN v.ID_Vacation IS NOT NULL THEN N'В отпуске (' + tv.TypeVacation + N')'
                            WHEN m.ID_Medical IS NOT NULL THEN N'На больничном'
                            ELSE N'Работает'
                        END AS Status,
                        CASE 
                            WHEN v.ID_Vacation IS NOT NULL THEN v.EndDate
                            WHEN m.ID_Medical IS NOT NULL THEN m.EndDate
                            ELSE NULL
                        END AS ReturnDate
                    FROM dbo.Employee e
                    LEFT JOIN dbo.[Order] o ON e.ID_Employee = o.ID_Employee
                    LEFT JOIN dbo.Dismissal d ON o.ID_Order = d.ID_Order AND d.DateDismissal <= CAST(GETDATE() AS DATE)
                    LEFT JOIN dbo.Vacation v ON o.ID_Order = v.ID_Order AND CAST(GETDATE() AS DATE) BETWEEN v.StartDate AND v.EndDate
                    LEFT JOIN dbo.TypeVacation tv ON v.ID_TypeVacation = tv.ID_TypeVacation
                    LEFT JOIN dbo.Medical m ON o.ID_Order = m.ID_Order AND CAST(GETDATE() AS DATE) BETWEEN m.StartDate AND m.EndDate
                    WHERE e.ID_Employee = @id
                    ORDER BY CASE WHEN d.ID_Dismissal IS NOT NULL THEN 1 WHEN v.ID_Vacation IS NOT NULL THEN 2 WHEN m.ID_Medical IS NOT NULL THEN 3 ELSE 4 END";

                using (var cmd = new SqlCommand(statusQuery, connection))
                {
                    cmd.Parameters.AddWithValue("@id", employeeId);
                    using (var reader = cmd.ExecuteReader())
                    {
                        if (reader.Read())
                        {
                            profile.CurrentStatus = reader.GetString(0);
                            if (!reader.IsDBNull(1)) profile.ReturnDate = reader.GetDateTime(1);
                        }
                    }
                }

                // 2. История отпусков
                profile.VacationHistory = FetchHistory<Vacation>(connection, @"
                    SELECT v.StartDate, v.EndDate, tv.TypeVacation as TypeVacationName, o.OrderNumber
                    FROM dbo.Vacation v
                    JOIN dbo.[Order] o ON v.ID_Order = o.ID_Order
                    JOIN dbo.TypeVacation tv ON v.ID_TypeVacation = tv.ID_TypeVacation
                    WHERE o.ID_Employee = @id ORDER BY v.StartDate DESC", employeeId, r => new Vacation
                {
                    StartDate = r.GetDateTime(0),
                    EndDate = r.GetDateTime(1),
                    TypeVacationName = r.GetString(2),
                    OrderNumber = r.GetString(3)
                });

                // 3. История больничных
                profile.MedicalHistory = FetchHistory<Medical>(connection, @"
                    SELECT m.StartDate, m.EndDate, m.Document, o.OrderNumber
                    FROM dbo.Medical m
                    JOIN dbo.[Order] o ON m.ID_Order = o.ID_Order
                    WHERE o.ID_Employee = @id ORDER BY m.StartDate DESC", employeeId, r => new Medical
                {
                    StartDate = r.GetDateTime(0),
                    EndDate = r.GetDateTime(1),
                    Document = r.GetString(2),
                    OrderNumber = r.GetString(3)
                });

                // 4. История переводов
                profile.TransferHistory = FetchHistory<Transfer>(connection, @"
                    SELECT t.TransferDate, d1.Name_Department as FromDept, d2.Name_Department as ToDept, 
                           p.Name_Position as NewPos, tt.TypeTransfer as TypeName, o.OrderNumber, o.Reason
                    FROM dbo.Transfer t
                    JOIN dbo.[Order] o ON t.ID_Order = o.ID_Order
                    JOIN dbo.Department d1 ON t.WhereFrom_ID_Department = d1.ID
                    JOIN dbo.Department d2 ON t.Where_ID_Department = d2.ID
                    JOIN dbo.Position p ON t.ID_Position = p.ID
                    JOIN dbo.TypeTransfer tt ON t.ID_TypeTransfer = tt.ID_TypeTransfer
                    WHERE o.ID_Employee = @id ORDER BY t.TransferDate DESC", employeeId, r => new Transfer
                {
                    TransferDate = r.GetDateTime(0),
                    FromDepartmentName = r.GetString(1),
                    ToDepartmentName = r.GetString(2),
                    NewPositionName = r.GetString(3),
                    TypeTransferName = r.GetString(4),
                    OrderNumber = r.GetString(5),
                    // Используем Reason для хранения комментария
                });

                // 5. Текущая работа (Департамент, Должность, Оклад)
                string jobQuery = @"
                    SELECT TOP 1 d.Name_Department, p.Name_Position, p.Salary, emp.DateEmployment
                    FROM dbo.Employment emp
                    JOIN dbo.[Order] o ON emp.ID_Order = o.ID_Order
                    JOIN dbo.Department d ON emp.ID_Department = d.ID
                    JOIN dbo.Position p ON emp.ID_Position = p.ID
                    WHERE o.ID_Employee = @id ORDER BY emp.DateEmployment DESC";

                using (var cmd = new SqlCommand(jobQuery, connection))
                {
                    cmd.Parameters.AddWithValue("@id", employeeId);
                    using (var reader = cmd.ExecuteReader())
                    {
                        if (reader.Read())
                        {
                            profile.Department = reader.GetString(0);
                            profile.Position = reader.GetString(1);
                            profile.Salary = reader.GetDecimal(2);
                            profile.EmploymentDate = reader.GetDateTime(3);
                        }
                    }
                }
            }
            return profile;
        }

        private List<T> FetchHistory<T>(SqlConnection conn, string query, int empId, Func<SqlDataReader, T> map)
        {
            var list = new List<T>();
            using (var cmd = new SqlCommand(query, conn))
            {
                cmd.Parameters.AddWithValue("@id", empId);
                using (var reader = cmd.ExecuteReader())
                {
                    while (reader.Read()) list.Add(map(reader));
                }
            }
            return list;
        }
    }

    public class EmployeeFullProfile
    {
        public string CurrentStatus { get; set; } = "Не определен";
        public DateTime? ReturnDate { get; set; }
        public string Department { get; set; } = "Нет данных";
        public string Position { get; set; } = "Нет данных";
        public decimal Salary { get; set; }
        public DateTime EmploymentDate { get; set; }

        public List<Vacation> VacationHistory { get; set; } = new List<Vacation>();
        public List<Medical> MedicalHistory { get; set; } = new List<Medical>();
        public List<Transfer> TransferHistory { get; set; } = new List<Transfer>();

        public int TotalEncouragements { get; set; }
        public decimal TotalEncouragementSum { get; set; }
        public int TotalSickLeaves { get; set; }
    }
}