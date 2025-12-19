using MeatFactoryWpfApp.Models;
using Microsoft.Data.SqlClient;
using System;
using System.Collections.Generic;
using System.Data;
using System.Windows;

namespace MeatFactoryWpfApp.DataAccess
{
    public class MedicalService
    {
        private readonly string _connectionString;

        public MedicalService(string connectionString)
        {
            _connectionString = connectionString;
        }

        public List<Medical> GetMedicalsWithDetails()
        {
            var medicals = new List<Medical>();
            using (SqlConnection connection = new SqlConnection(_connectionString))
            {
                string query = @"SELECT
                                    m.ID_Medical, m.StartDate, m.EndDate, m.Document,
                                    m.ID_Order, o.OrderNumber,
                                    e.Surname + ' ' + e.Name + ' ' + ISNULL(e.Patronymic, '') AS EmployeeFullName
                                 FROM [dbo].[Medical] m
                                 JOIN [dbo].[Order] o ON m.ID_Order = o.ID_Order
                                 JOIN [dbo].[Employee] e ON o.ID_Employee = e.ID_Employee";

                SqlCommand command = new SqlCommand(query, connection);

                try
                {
                    connection.Open();
                    using (SqlDataReader reader = command.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            medicals.Add(MapMedicalFromReader(reader));
                        }
                    }
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Ошибка загрузки данных о больничных: {ex.Message}", "Ошибка БД", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
            return medicals;
        }

        public Medical GetMedicalById(int id)
        {
            Medical medical = null;
            using (SqlConnection connection = new SqlConnection(_connectionString))
            {
                string query = @"SELECT
                                    m.ID_Medical, m.StartDate, m.EndDate, m.Document,
                                    m.ID_Order, o.OrderNumber,
                                    e.Surname + ' ' + e.Name + ' ' + ISNULL(e.Patronymic, '') AS EmployeeFullName
                                 FROM [dbo].[Medical] m
                                 JOIN [dbo].[Order] o ON m.ID_Order = o.ID_Order
                                 JOIN [dbo].[Employee] e ON o.ID_Employee = e.ID_Employee
                                 WHERE m.ID_Medical = @id";
                SqlCommand command = new SqlCommand(query, connection);
                command.Parameters.AddWithValue("@id", id);

                try
                {
                    connection.Open();
                    using (SqlDataReader reader = command.ExecuteReader())
                    {
                        if (reader.Read())
                        {
                            medical = MapMedicalFromReader(reader);
                        }
                    }
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Ошибка загрузки больничного по ID: {ex.Message}", "Ошибка БД", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
            return medical;
        }

        public bool AddMedical(Medical medical)
        {
            using (SqlConnection connection = new SqlConnection(_connectionString))
            {
                string query = @"INSERT INTO [dbo].[Medical]
                                   (StartDate, EndDate, Document, ID_Order)
                                VALUES
                                   (@StartDate, @EndDate, @Document, @ID_Order)";
                SqlCommand command = new SqlCommand(query, connection);
                MapMedicalToParameters(medical, command);

                try
                {
                    connection.Open();
                    int result = command.ExecuteNonQuery();
                    return result > 0;
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Ошибка при добавлении больничного в БД: {ex.Message}", "Ошибка AddMedical", MessageBoxButton.OK, MessageBoxImage.Error);
                    return false;
                }
            }
        }

        public bool UpdateMedical(Medical medical)
        {
            using (SqlConnection connection = new SqlConnection(_connectionString))
            {
                string query = @"UPDATE [dbo].[Medical] SET
                                    StartDate = @StartDate,
                                    EndDate = @EndDate,
                                    Document = @Document,
                                    ID_Order = @ID_Order
                                 WHERE ID_Medical = @ID_Medical";
                SqlCommand command = new SqlCommand(query, connection);
                MapMedicalToParameters(medical, command);
                command.Parameters.AddWithValue("@ID_Medical", medical.ID_Medical);

                try
                {
                    connection.Open();
                    int result = command.ExecuteNonQuery();
                    return result > 0;
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Ошибка при обновлении больничного в БД: {ex.Message}", "Ошибка UpdateMedical", MessageBoxButton.OK, MessageBoxImage.Error);
                    return false;
                }
            }
        }

        public bool DeleteMedical(int id)
        {
            using (SqlConnection connection = new SqlConnection(_connectionString))
            {
                string query = "DELETE FROM [dbo].[Medical] WHERE ID_Medical = @ID_Medical";
                SqlCommand command = new SqlCommand(query, connection);
                command.Parameters.AddWithValue("@ID_Medical", id);

                try
                {
                    connection.Open();
                    int result = command.ExecuteNonQuery();
                    return result > 0;
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Ошибка при удалении больничного из БД: {ex.Message}", "Ошибка DeleteMedical", MessageBoxButton.OK, MessageBoxImage.Error);
                    return false;
                }
            }
        }


        private Medical MapMedicalFromReader(SqlDataReader reader)
        {
            return new Medical
            {
                ID_Medical = reader.GetInt32(reader.GetOrdinal("ID_Medical")),
                StartDate = reader.GetDateTime(reader.GetOrdinal("StartDate")),
                EndDate = reader.GetDateTime(reader.GetOrdinal("EndDate")),
                Document = reader.GetString(reader.GetOrdinal("Document")),
                ID_Order = reader.GetInt32(reader.GetOrdinal("ID_Order")),
                OrderNumber = reader.GetString(reader.GetOrdinal("OrderNumber")),
                EmployeeFullName = reader.GetString(reader.GetOrdinal("EmployeeFullName"))
            };
        }

        private void MapMedicalToParameters(Medical medical, SqlCommand command)
        {
            command.Parameters.AddWithValue("@StartDate", medical.StartDate);
            command.Parameters.AddWithValue("@EndDate", medical.EndDate);
            command.Parameters.AddWithValue("@Document", medical.Document);
            command.Parameters.AddWithValue("@ID_Order", medical.ID_Order);
        }
    }
}