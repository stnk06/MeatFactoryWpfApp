using MeatFactoryWpfApp.Models;
using Microsoft.Data.SqlClient;
using System;
using System.Collections.Generic;
using System.Data;
using System.Windows;

namespace MeatFactoryWpfApp.DataAccess
{
    public class DismissalService
    {
        private readonly string _connectionString;

        public DismissalService(string connectionString)
        {
            _connectionString = connectionString;
        }

        public List<Dismissal> GetDismissalsWithDetails()
        {
            var dismissals = new List<Dismissal>();
            using (SqlConnection connection = new SqlConnection(_connectionString))
            {
                string query = @"SELECT
                                    d.ID_Dismissal, d.DateDismissal, d.Compensation,
                                    d.ID_Order, o.OrderNumber,
                                    e.Surname + ' ' + e.Name + ' ' + ISNULL(e.Patronymic, '') AS EmployeeFullName
                                 FROM [dbo].[Dismissal] d
                                 JOIN [dbo].[Order] o ON d.ID_Order = o.ID_Order
                                 JOIN [dbo].[Employee] e ON o.ID_Employee = e.ID_Employee";

                SqlCommand command = new SqlCommand(query, connection);

                try
                {
                    connection.Open();
                    using (SqlDataReader reader = command.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            dismissals.Add(MapDismissalFromReader(reader));
                        }
                    }
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Ошибка загрузки данных об увольнениях: {ex.Message}", "Ошибка БД", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
            return dismissals;
        }

        public Dismissal GetDismissalById(int id)
        {
            Dismissal dismissal = null;
            using (SqlConnection connection = new SqlConnection(_connectionString))
            {
                string query = @"SELECT
                                    d.ID_Dismissal, d.DateDismissal, d.Compensation,
                                    d.ID_Order, o.OrderNumber,
                                    e.Surname + ' ' + e.Name + ' ' + ISNULL(e.Patronymic, '') AS EmployeeFullName
                                 FROM [dbo].[Dismissal] d
                                 JOIN [dbo].[Order] o ON d.ID_Order = o.ID_Order
                                 JOIN [dbo].[Employee] e ON o.ID_Employee = e.ID_Employee
                                 WHERE d.ID_Dismissal = @id";
                SqlCommand command = new SqlCommand(query, connection);
                command.Parameters.AddWithValue("@id", id);

                try
                {
                    connection.Open();
                    using (SqlDataReader reader = command.ExecuteReader())
                    {
                        if (reader.Read())
                        {
                            dismissal = MapDismissalFromReader(reader);
                        }
                    }
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Ошибка загрузки увольнения по ID: {ex.Message}", "Ошибка БД", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
            return dismissal;
        }

        public bool AddDismissal(Dismissal dismissal)
        {
            using (SqlConnection connection = new SqlConnection(_connectionString))
            {
                string query = @"INSERT INTO [dbo].[Dismissal]
                                   (DateDismissal, Compensation, ID_Order)
                                VALUES
                                   (@DateDismissal, @Compensation, @ID_Order)";
                SqlCommand command = new SqlCommand(query, connection);
                MapDismissalToParameters(dismissal, command);

                try
                {
                    connection.Open();
                    int result = command.ExecuteNonQuery();
                    return result > 0;
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Ошибка при добавлении увольнения в БД: {ex.Message}", "Ошибка AddDismissal", MessageBoxButton.OK, MessageBoxImage.Error);
                    return false;
                }
            }
        }

        public bool UpdateDismissal(Dismissal dismissal)
        {
            using (SqlConnection connection = new SqlConnection(_connectionString))
            {
                string query = @"UPDATE [dbo].[Dismissal] SET
                                    DateDismissal = @DateDismissal,
                                    Compensation = @Compensation,
                                    ID_Order = @ID_Order
                                 WHERE ID_Dismissal = @ID_Dismissal";
                SqlCommand command = new SqlCommand(query, connection);
                MapDismissalToParameters(dismissal, command);
                command.Parameters.AddWithValue("@ID_Dismissal", dismissal.ID_Dismissal);

                try
                {
                    connection.Open();
                    int result = command.ExecuteNonQuery();
                    return result > 0;
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Ошибка при обновлении увольнения в БД: {ex.Message}", "Ошибка UpdateDismissal", MessageBoxButton.OK, MessageBoxImage.Error);
                    return false;
                }
            }
        }

        public bool DeleteDismissal(int id)
        {
            using (SqlConnection connection = new SqlConnection(_connectionString))
            {
                string query = "DELETE FROM [dbo].[Dismissal] WHERE ID_Dismissal = @ID_Dismissal";
                SqlCommand command = new SqlCommand(query, connection);
                command.Parameters.AddWithValue("@ID_Dismissal", id);

                try
                {
                    connection.Open();
                    int result = command.ExecuteNonQuery();
                    return result > 0;
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Ошибка при удалении увольнения из БД: {ex.Message}", "Ошибка DeleteDismissal", MessageBoxButton.OK, MessageBoxImage.Error);
                    return false;
                }
            }
        }


        private Dismissal MapDismissalFromReader(SqlDataReader reader)
        {
            return new Dismissal
            {
                ID_Dismissal = reader.GetInt32(reader.GetOrdinal("ID_Dismissal")),
                DateDismissal = reader.GetDateTime(reader.GetOrdinal("DateDismissal")),
                Compensation = reader.GetDecimal(reader.GetOrdinal("Compensation")),
                ID_Order = reader.GetInt32(reader.GetOrdinal("ID_Order")),
                OrderNumber = reader.GetString(reader.GetOrdinal("OrderNumber")),
                EmployeeFullName = reader.GetString(reader.GetOrdinal("EmployeeFullName"))
            };
        }

        private void MapDismissalToParameters(Dismissal dismissal, SqlCommand command)
        {
            command.Parameters.AddWithValue("@DateDismissal", dismissal.DateDismissal);
            command.Parameters.AddWithValue("@Compensation", dismissal.Compensation);
            command.Parameters.AddWithValue("@ID_Order", dismissal.ID_Order);
        }
    }
}
