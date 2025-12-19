using MeatFactoryWpfApp.Models;
using Microsoft.Data.SqlClient;
using System;
using System.Collections.Generic;
using System.Data;
using System.Windows;

namespace MeatFactoryWpfApp.DataAccess
{
    public class VacationService
    {
        private readonly string _connectionString;

        public VacationService(string connectionString)
        {
            _connectionString = connectionString;
        }

        public List<Vacation> GetVacationsWithDetails()
        {
            var vacations = new List<Vacation>();
            using (SqlConnection connection = new SqlConnection(_connectionString))
            {
                string query = @"SELECT
                                    v.ID_Vacation, v.StartDate, v.EndDate,
                                    v.ID_Order, o.OrderNumber,
                                    v.ID_TypeVacation, tv.TypeVacation AS TypeVacationName,
                                    e.Surname + ' ' + e.Name + ' ' + ISNULL(e.Patronymic, '') AS EmployeeFullName
                                 FROM [dbo].[Vacation] v
                                 JOIN [dbo].[Order] o ON v.ID_Order = o.ID_Order
                                 JOIN [dbo].[Employee] e ON o.ID_Employee = e.ID_Employee
                                 JOIN [dbo].[TypeVacation] tv ON v.ID_TypeVacation = tv.ID_TypeVacation";

                SqlCommand command = new SqlCommand(query, connection);

                try
                {
                    connection.Open();
                    using (SqlDataReader reader = command.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            vacations.Add(MapVacationFromReader(reader));
                        }
                    }
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Ошибка загрузки данных об отпусках: {ex.Message}", "Ошибка БД", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
            return vacations;
        }

        public Vacation GetVacationById(int id)
        {
            Vacation vacation = null;
            using (SqlConnection connection = new SqlConnection(_connectionString))
            {
                string query = @"SELECT
                                    v.ID_Vacation, v.StartDate, v.EndDate,
                                    v.ID_Order, o.OrderNumber,
                                    v.ID_TypeVacation, tv.TypeVacation AS TypeVacationName,
                                    e.Surname + ' ' + e.Name + ' ' + ISNULL(e.Patronymic, '') AS EmployeeFullName
                                 FROM [dbo].[Vacation] v
                                 JOIN [dbo].[Order] o ON v.ID_Order = o.ID_Order
                                 JOIN [dbo].[Employee] e ON o.ID_Employee = e.ID_Employee
                                 JOIN [dbo].[TypeVacation] tv ON v.ID_TypeVacation = tv.ID_TypeVacation
                                 WHERE v.ID_Vacation = @id";
                SqlCommand command = new SqlCommand(query, connection);
                command.Parameters.AddWithValue("@id", id);

                try
                {
                    connection.Open();
                    using (SqlDataReader reader = command.ExecuteReader())
                    {
                        if (reader.Read())
                        {
                            vacation = MapVacationFromReader(reader);
                        }
                    }
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Ошибка загрузки отпуска по ID: {ex.Message}", "Ошибка БД", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
            return vacation;
        }

        public bool AddVacation(Vacation vacation)
        {
            using (SqlConnection connection = new SqlConnection(_connectionString))
            {
                string query = @"INSERT INTO [dbo].[Vacation]
                                   (StartDate, EndDate, ID_Order, ID_TypeVacation)
                                VALUES
                                   (@StartDate, @EndDate, @ID_Order, @ID_TypeVacation)";
                SqlCommand command = new SqlCommand(query, connection);
                MapVacationToParameters(vacation, command);

                try
                {
                    connection.Open();
                    int result = command.ExecuteNonQuery();
                    return result > 0;
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Ошибка при добавлении отпуска в БД: {ex.Message}", "Ошибка AddVacation", MessageBoxButton.OK, MessageBoxImage.Error);
                    return false;
                }
            }
        }

        public bool UpdateVacation(Vacation vacation)
        {
            using (SqlConnection connection = new SqlConnection(_connectionString))
            {
                string query = @"UPDATE [dbo].[Vacation] SET
                                    StartDate = @StartDate,
                                    EndDate = @EndDate,
                                    ID_Order = @ID_Order,
                                    ID_TypeVacation = @ID_TypeVacation
                                 WHERE ID_Vacation = @ID_Vacation";
                SqlCommand command = new SqlCommand(query, connection);
                MapVacationToParameters(vacation, command);
                command.Parameters.AddWithValue("@ID_Vacation", vacation.ID_Vacation);

                try
                {
                    connection.Open();
                    int result = command.ExecuteNonQuery();
                    return result > 0;
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Ошибка при обновлении отпуска в БД: {ex.Message}", "Ошибка UpdateVacation", MessageBoxButton.OK, MessageBoxImage.Error);
                    return false;
                }
            }
        }

        public bool DeleteVacation(int id)
        {
            using (SqlConnection connection = new SqlConnection(_connectionString))
            {
                string query = "DELETE FROM [dbo].[Vacation] WHERE ID_Vacation = @ID_Vacation";
                SqlCommand command = new SqlCommand(query, connection);
                command.Parameters.AddWithValue("@ID_Vacation", id);

                try
                {
                    connection.Open();
                    int result = command.ExecuteNonQuery();
                    return result > 0;
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Ошибка при удалении отпуска из БД: {ex.Message}", "Ошибка DeleteVacation", MessageBoxButton.OK, MessageBoxImage.Error);
                    return false;
                }
            }
        }

        private Vacation MapVacationFromReader(SqlDataReader reader)
        {
            return new Vacation
            {
                ID_Vacation = reader.GetInt32(reader.GetOrdinal("ID_Vacation")),
                StartDate = reader.GetDateTime(reader.GetOrdinal("StartDate")),
                EndDate = reader.GetDateTime(reader.GetOrdinal("EndDate")),
                ID_Order = reader.GetInt32(reader.GetOrdinal("ID_Order")),
                ID_TypeVacation = reader.GetInt32(reader.GetOrdinal("ID_TypeVacation")),
                OrderNumber = reader.GetString(reader.GetOrdinal("OrderNumber")),
                TypeVacationName = reader.GetString(reader.GetOrdinal("TypeVacationName")),
                EmployeeFullName = reader.GetString(reader.GetOrdinal("EmployeeFullName"))
            };
        }

        private void MapVacationToParameters(Vacation vacation, SqlCommand command)
        {
            command.Parameters.AddWithValue("@StartDate", vacation.StartDate);
            command.Parameters.AddWithValue("@EndDate", vacation.EndDate);
            command.Parameters.AddWithValue("@ID_Order", vacation.ID_Order);
            command.Parameters.AddWithValue("@ID_TypeVacation", vacation.ID_TypeVacation);
        }
    }
}