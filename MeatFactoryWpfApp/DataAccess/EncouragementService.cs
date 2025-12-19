using MeatFactoryWpfApp.Models;
using Microsoft.Data.SqlClient;
using System;
using System.Collections.Generic;
using System.Data;
using System.Windows;

namespace MeatFactoryWpfApp.DataAccess
{
    public class EncouragementService
    {
        private readonly string _connectionString;

        public EncouragementService(string connectionString)
        {
            _connectionString = connectionString;
        }

        public List<Encouragement> GetEncouragementsWithDetails()
        {
            var encouragements = new List<Encouragement>();
            using (SqlConnection connection = new SqlConnection(_connectionString))
            {
                string query = @"SELECT
                                    en.ID_Encouragement, en.DateOfIssue, en.Sum,
                                    en.ID_Order, o.OrderNumber,
                                    en.ID_TypeEncouragement, te.TypeEncouragement AS TypeEncouragementName,
                                    e.Surname + ' ' + e.Name + ' ' + ISNULL(e.Patronymic, '') AS EmployeeFullName
                                 FROM [dbo].[Encouragement] en
                                 JOIN [dbo].[Order] o ON en.ID_Order = o.ID_Order
                                 JOIN [dbo].[Employee] e ON o.ID_Employee = e.ID_Employee
                                 JOIN [dbo].[TypeEncouragement] te ON en.ID_TypeEncouragement = te.ID_TypeEncouragement";

                SqlCommand command = new SqlCommand(query, connection);

                try
                {
                    connection.Open();
                    using (SqlDataReader reader = command.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            encouragements.Add(MapEncouragementFromReader(reader));
                        }
                    }
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Ошибка загрузки данных о поощрениях: {ex.Message}", "Ошибка БД", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
            return encouragements;
        }

        public Encouragement GetEncouragementById(int id)
        {
            Encouragement encouragement = null;
            using (SqlConnection connection = new SqlConnection(_connectionString))
            {
                string query = @"SELECT
                                    en.ID_Encouragement, en.DateOfIssue, en.Sum,
                                    en.ID_Order, o.OrderNumber,
                                    en.ID_TypeEncouragement, te.TypeEncouragement AS TypeEncouragementName,
                                    e.Surname + ' ' + e.Name + ' ' + ISNULL(e.Patronymic, '') AS EmployeeFullName
                                 FROM [dbo].[Encouragement] en
                                 JOIN [dbo].[Order] o ON en.ID_Order = o.ID_Order
                                 JOIN [dbo].[Employee] e ON o.ID_Employee = e.ID_Employee
                                 JOIN [dbo].[TypeEncouragement] te ON en.ID_TypeEncouragement = te.ID_TypeEncouragement
                                 WHERE en.ID_Encouragement = @id";
                SqlCommand command = new SqlCommand(query, connection);
                command.Parameters.AddWithValue("@id", id);

                try
                {
                    connection.Open();
                    using (SqlDataReader reader = command.ExecuteReader())
                    {
                        if (reader.Read())
                        {
                            encouragement = MapEncouragementFromReader(reader);
                        }
                    }
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Ошибка загрузки поощрения по ID: {ex.Message}", "Ошибка БД", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
            return encouragement;
        }

        public bool AddEncouragement(Encouragement encouragement)
        {
            using (SqlConnection connection = new SqlConnection(_connectionString))
            {
                string query = @"INSERT INTO [dbo].[Encouragement]
                                   (DateOfIssue, Sum, ID_Order, ID_TypeEncouragement)
                                VALUES
                                   (@DateOfIssue, @Sum, @ID_Order, @ID_TypeEncouragement)";
                SqlCommand command = new SqlCommand(query, connection);
                MapEncouragementToParameters(encouragement, command);

                try
                {
                    connection.Open();
                    int result = command.ExecuteNonQuery();
                    return result > 0;
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Ошибка при добавлении поощрения в БД: {ex.Message}", "Ошибка AddEncouragement", MessageBoxButton.OK, MessageBoxImage.Error);
                    return false;
                }
            }
        }

        public bool UpdateEncouragement(Encouragement encouragement)
        {
            using (SqlConnection connection = new SqlConnection(_connectionString))
            {
                string query = @"UPDATE [dbo].[Encouragement] SET
                                    DateOfIssue = @DateOfIssue,
                                    Sum = @Sum,
                                    ID_Order = @ID_Order,
                                    ID_TypeEncouragement = @ID_TypeEncouragement
                                 WHERE ID_Encouragement = @ID_Encouragement";
                SqlCommand command = new SqlCommand(query, connection);
                MapEncouragementToParameters(encouragement, command);
                command.Parameters.AddWithValue("@ID_Encouragement", encouragement.ID_Encouragement);

                try
                {
                    connection.Open();
                    int result = command.ExecuteNonQuery();
                    return result > 0;
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Ошибка при обновлении поощрения в БД: {ex.Message}", "Ошибка UpdateEncouragement", MessageBoxButton.OK, MessageBoxImage.Error);
                    return false;
                }
            }
        }

        public bool DeleteEncouragement(int id)
        {
            using (SqlConnection connection = new SqlConnection(_connectionString))
            {
                string query = "DELETE FROM [dbo].[Encouragement] WHERE ID_Encouragement = @ID_Encouragement";
                SqlCommand command = new SqlCommand(query, connection);
                command.Parameters.AddWithValue("@ID_Encouragement", id);

                try
                {
                    connection.Open();
                    int result = command.ExecuteNonQuery();
                    return result > 0;
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Ошибка при удалении поощрения из БД: {ex.Message}", "Ошибка DeleteEncouragement", MessageBoxButton.OK, MessageBoxImage.Error);
                    return false;
                }
            }
        }


        private Encouragement MapEncouragementFromReader(SqlDataReader reader)
        {
            return new Encouragement
            {
                ID_Encouragement = reader.GetInt32(reader.GetOrdinal("ID_Encouragement")),
                DateOfIssue = reader.GetDateTime(reader.GetOrdinal("DateOfIssue")),
                Sum = reader.GetDecimal(reader.GetOrdinal("Sum")),
                ID_Order = reader.GetInt32(reader.GetOrdinal("ID_Order")),
                ID_TypeEncouragement = reader.GetInt32(reader.GetOrdinal("ID_TypeEncouragement")),
                OrderNumber = reader.GetString(reader.GetOrdinal("OrderNumber")),
                TypeEncouragementName = reader.GetString(reader.GetOrdinal("TypeEncouragementName")),
                EmployeeFullName = reader.GetString(reader.GetOrdinal("EmployeeFullName"))
            };
        }

        private void MapEncouragementToParameters(Encouragement encouragement, SqlCommand command)
        {
            command.Parameters.AddWithValue("@DateOfIssue", encouragement.DateOfIssue);
            command.Parameters.AddWithValue("@Sum", encouragement.Sum);
            command.Parameters.AddWithValue("@ID_Order", encouragement.ID_Order);
            command.Parameters.AddWithValue("@ID_TypeEncouragement", encouragement.ID_TypeEncouragement);
        }
    }
}