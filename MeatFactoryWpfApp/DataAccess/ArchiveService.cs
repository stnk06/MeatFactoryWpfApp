using MeatFactoryWpfApp.Models;
using Microsoft.Data.SqlClient;
using System;
using System.Collections.Generic;
using System.Windows;

namespace MeatFactoryWpfApp.DataAccess
{
    public class ArchiveService
    {
        private readonly string _connectionString;

        public ArchiveService(string connectionString)
        {
            _connectionString = connectionString;
        }

        public List<ArchiveEmployee> GetArchivedEmployees()
        {
            var list = new List<ArchiveEmployee>();
            using (SqlConnection connection = new SqlConnection(_connectionString))
            {
                string query = "SELECT Archive_ID, Original_ID_Employee, Surname, Name, Patronymic, ArchivedDate FROM [dbo].[Archive_Employee] ORDER BY ArchivedDate DESC";
                SqlCommand cmd = new SqlCommand(query, connection);

                try
                {
                    connection.Open();
                    using (SqlDataReader reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            list.Add(new ArchiveEmployee
                            {
                                Archive_ID = reader.GetInt32(reader.GetOrdinal("Archive_ID")),
                                // Добавляем Original_ID_Employee для поиска связанных данных
                                Original_ID_Employee = reader.GetInt32(reader.GetOrdinal("Original_ID_Employee")),
                                Surname = reader.GetString(reader.GetOrdinal("Surname")),
                                Name = reader.GetString(reader.GetOrdinal("Name")),
                                Patronymic = reader.IsDBNull(reader.GetOrdinal("Patronymic")) ? "" : reader.GetString(reader.GetOrdinal("Patronymic")),
                                ArchivedDate = reader.IsDBNull(reader.GetOrdinal("ArchivedDate")) ? DateTime.MinValue : reader.GetDateTime(reader.GetOrdinal("ArchivedDate"))
                            });
                        }
                    }
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Ошибка загрузки архива: {ex.Message}", "Ошибка БД", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
            return list;
        }

        // --- НОВЫЙ МЕТОД: Получение архивных приказов сотрудника ---
        public List<ArchiveOrder> GetArchiveOrdersByEmployee(int originalEmployeeId)
        {
            var list = new List<ArchiveOrder>();
            using (SqlConnection connection = new SqlConnection(_connectionString))
            {
                string query = @"SELECT OrderNumber, OrderDate, Reason, ArchivedDate 
                                 FROM [dbo].[Archive_Order] 
                                 WHERE Original_ID_Employee = @EmpID 
                                 ORDER BY OrderDate DESC";
                SqlCommand cmd = new SqlCommand(query, connection);
                cmd.Parameters.AddWithValue("@EmpID", originalEmployeeId);

                try
                {
                    connection.Open();
                    using (SqlDataReader reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            list.Add(new ArchiveOrder
                            {
                                OrderNumber = reader.GetString(reader.GetOrdinal("OrderNumber")),
                                OrderDate = reader.IsDBNull(reader.GetOrdinal("OrderDate")) ? (DateTime?)null : reader.GetDateTime(reader.GetOrdinal("OrderDate")),
                                Reason = reader.IsDBNull(reader.GetOrdinal("Reason")) ? "" : reader.GetString(reader.GetOrdinal("Reason")),
                                ArchivedDate = reader.IsDBNull(reader.GetOrdinal("ArchivedDate")) ? DateTime.MinValue : reader.GetDateTime(reader.GetOrdinal("ArchivedDate"))
                            });
                        }
                    }
                }
                catch { /* Игнорируем, если нет данных или ошибка, возвращаем пустой список */ }
            }
            return list;
        }

        public bool ArchiveEmployeeData(int employeeId)
        {
            using (SqlConnection connection = new SqlConnection(_connectionString))
            {
                connection.Open();
                SqlTransaction transaction = connection.BeginTransaction();

                try
                {
                    // 1. Архивируем самого сотрудника
                    string archiveEmployeeQuery = @"
                        INSERT INTO [dbo].[Archive_Employee] 
                        (Original_ID_Employee, Name, Surname, Patronymic, DateOfBirth, Gender, PhoneNumber, Email, ResidentialAddress, WorkExperience, MilitaryRegistration, ID_Education, ArchivedDate)
                        SELECT 
                        ID_Employee, Name, Surname, Patronymic, DateOfBirth, Gender, PhoneNumber, Email, ResidentialAddress, WorkExperience, MilitaryRegistration, ID_Education, GETDATE()
                        FROM [dbo].[Employee]
                        WHERE ID_Employee = @EmpID";

                    using (SqlCommand cmd = new SqlCommand(archiveEmployeeQuery, connection, transaction))
                    {
                        cmd.Parameters.AddWithValue("@EmpID", employeeId);
                        cmd.ExecuteNonQuery();
                    }

                    // 2. Архивируем приказы
                    string archiveOrdersQuery = @"
                        INSERT INTO [dbo].[Archive_Order] (Original_ID_Order, OrderNumber, OrderDate, Reason, Original_ID_Employee, ID_OrderStatus, ArchivedDate)
                        SELECT ID_Order, OrderNumber, OrderDate, Reason, ID_Employee, ID_OrderStatus, GETDATE()
                        FROM [dbo].[Order]
                        WHERE ID_Employee = @EmpID";

                    using (SqlCommand cmd = new SqlCommand(archiveOrdersQuery, connection, transaction))
                    {
                        cmd.Parameters.AddWithValue("@EmpID", employeeId);
                        cmd.ExecuteNonQuery();
                    }

                    ExecuteArchiveDetail("INSERT INTO [dbo].[Archive_Employment] (DateEmployment, Original_ID_Order, ID_Department, ID_Position) SELECT e.DateEmployment, e.ID_Order, e.ID_Department, e.ID_Position FROM [dbo].[Employment] e INNER JOIN [dbo].[Order] o ON e.ID_Order = o.ID_Order WHERE o.ID_Employee = @EmpID", employeeId, connection, transaction);
                    ExecuteArchiveDetail("INSERT INTO [dbo].[Archive_Transfer] (TransferDate, Where_ID_Department, WhereFrom_ID_Department, ID_TypeTransfer, Original_ID_Order, ID_Position) SELECT t.TransferDate, t.Where_ID_Department, t.WhereFrom_ID_Department, t.ID_TypeTransfer, t.ID_Order, t.ID_Position FROM [dbo].[Transfer] t INNER JOIN [dbo].[Order] o ON t.ID_Order = o.ID_Order WHERE o.ID_Employee = @EmpID", employeeId, connection, transaction);
                    ExecuteArchiveDetail("INSERT INTO [dbo].[Archive_Vacation] (StartDate, EndDate, Original_ID_Order, ID_TypeVacation) SELECT v.StartDate, v.EndDate, v.ID_Order, v.ID_TypeVacation FROM [dbo].[Vacation] v INNER JOIN [dbo].[Order] o ON v.ID_Order = o.ID_Order WHERE o.ID_Employee = @EmpID", employeeId, connection, transaction);
                    ExecuteArchiveDetail("INSERT INTO [dbo].[Archive_Medical] (StartDate, EndDate, Document, Original_ID_Order) SELECT m.StartDate, m.EndDate, m.Document, m.ID_Order FROM [dbo].[Medical] m INNER JOIN [dbo].[Order] o ON m.ID_Order = o.ID_Order WHERE o.ID_Employee = @EmpID", employeeId, connection, transaction);
                    ExecuteArchiveDetail("INSERT INTO [dbo].[Archive_Encouragement] (DateOfIssue, Sum, Original_ID_Order, ID_TypeEncouragement) SELECT en.DateOfIssue, en.Sum, en.ID_Order, en.ID_TypeEncouragement FROM [dbo].[Encouragement] en INNER JOIN [dbo].[Order] o ON en.ID_Order = o.ID_Order WHERE o.ID_Employee = @EmpID", employeeId, connection, transaction);
                    ExecuteArchiveDetail("INSERT INTO [dbo].[Archive_Dismissal] (DateDismissal, Compensation, Original_ID_Order) SELECT d.DateDismissal, d.Compensation, d.ID_Order FROM [dbo].[Dismissal] d INNER JOIN [dbo].[Order] o ON d.ID_Order = o.ID_Order WHERE o.ID_Employee = @EmpID", employeeId, connection, transaction);

                    transaction.Commit();
                    return true;
                }
                catch (Exception ex)
                {
                    transaction.Rollback();
                    MessageBox.Show($"Ошибка при архивации данных: {ex.Message}", "Ошибка архивации", MessageBoxButton.OK, MessageBoxImage.Error);
                    return false;
                }
            }
        }

        private void ExecuteArchiveDetail(string query, int empId, SqlConnection conn, SqlTransaction trans)
        {
            using (SqlCommand cmd = new SqlCommand(query, conn, trans))
            {
                cmd.Parameters.AddWithValue("@EmpID", empId);
                cmd.ExecuteNonQuery();
            }
        }
    }
}