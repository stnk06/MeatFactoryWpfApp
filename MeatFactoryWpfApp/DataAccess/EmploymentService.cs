using MeatFactoryWpfApp.Models;
using Microsoft.Data.SqlClient;
using System;
using System.Collections.Generic;
using System.Data;
using System.Windows;

namespace MeatFactoryWpfApp.DataAccess
{
    public class EmploymentService
    {
        private readonly string _connectionString;

        public EmploymentService(string connectionString)
        {
            _connectionString = connectionString;
        }

        public List<Employment> GetEmploymentsWithDetails()
        {
            var employments = new List<Employment>();
            using (SqlConnection connection = new SqlConnection(_connectionString))
            {
                string query = @"SELECT
                                    emp.ID_Employment, emp.DateEmployment,
                                    emp.ID_Order, o.OrderNumber,
                                    emp.ID_Department, d.Name_Department AS DepartmentName,
                                    emp.ID_Position, p.Name_Position AS PositionName,
                                    e.Surname + ' ' + e.Name + ' ' + ISNULL(e.Patronymic, '') AS EmployeeFullName
                                 FROM [dbo].[Employment] emp
                                 JOIN [dbo].[Order] o ON emp.ID_Order = o.ID_Order
                                 JOIN [dbo].[Employee] e ON o.ID_Employee = e.ID_Employee
                                 JOIN [dbo].[Department] d ON emp.ID_Department = d.ID
                                 JOIN [dbo].[Position] p ON emp.ID_Position = p.ID";

                SqlCommand command = new SqlCommand(query, connection);

                try
                {
                    connection.Open();
                    using (SqlDataReader reader = command.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            employments.Add(MapEmploymentFromReader(reader));
                        }
                    }
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Ошибка загрузки данных о трудоустройстве: {ex.Message}", "Ошибка БД", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
            return employments;
        }

        public Employment GetEmploymentById(int id)
        {
            Employment employment = null;
            using (SqlConnection connection = new SqlConnection(_connectionString))
            {
                string query = @"SELECT
                                    emp.ID_Employment, emp.DateEmployment,
                                    emp.ID_Order, o.OrderNumber,
                                    emp.ID_Department, d.Name_Department AS DepartmentName,
                                    emp.ID_Position, p.Name_Position AS PositionName,
                                    e.Surname + ' ' + e.Name + ' ' + ISNULL(e.Patronymic, '') AS EmployeeFullName
                                 FROM [dbo].[Employment] emp
                                 JOIN [dbo].[Order] o ON emp.ID_Order = o.ID_Order
                                 JOIN [dbo].[Employee] e ON o.ID_Employee = e.ID_Employee
                                 JOIN [dbo].[Department] d ON emp.ID_Department = d.ID
                                 JOIN [dbo].[Position] p ON emp.ID_Position = p.ID
                                 WHERE emp.ID_Employment = @id";
                SqlCommand command = new SqlCommand(query, connection);
                command.Parameters.AddWithValue("@id", id);

                try
                {
                    connection.Open();
                    using (SqlDataReader reader = command.ExecuteReader())
                    {
                        if (reader.Read())
                        {
                            employment = MapEmploymentFromReader(reader);
                        }
                    }
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Ошибка загрузки трудоустройства по ID: {ex.Message}", "Ошибка БД", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
            return employment;
        }

        public bool AddEmployment(Employment employment)
        {
            using (SqlConnection connection = new SqlConnection(_connectionString))
            {
                string query = @"INSERT INTO [dbo].[Employment]
                                   (DateEmployment, ID_Order, ID_Department, ID_Position)
                                VALUES
                                   (@DateEmployment, @ID_Order, @ID_Department, @ID_Position)";
                SqlCommand command = new SqlCommand(query, connection);
                MapEmploymentToParameters(employment, command);

                try
                {
                    connection.Open();
                    int result = command.ExecuteNonQuery();
                    return result > 0;
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Ошибка при добавлении трудоустройства в БД: {ex.Message}", "Ошибка AddEmployment", MessageBoxButton.OK, MessageBoxImage.Error);
                    return false;
                }
            }
        }


        public bool UpdateEmployment(Employment employment)
        {
            using (SqlConnection connection = new SqlConnection(_connectionString))
            {
                string query = @"UPDATE [dbo].[Employment] SET
                                    DateEmployment = @DateEmployment,
                                    ID_Order = @ID_Order,
                                    ID_Department = @ID_Department,
                                    ID_Position = @ID_Position
                                 WHERE ID_Employment = @ID_Employment";
                SqlCommand command = new SqlCommand(query, connection);
                MapEmploymentToParameters(employment, command);
                command.Parameters.AddWithValue("@ID_Employment", employment.ID_Employment);

                try
                {
                    connection.Open();
                    int result = command.ExecuteNonQuery();
                    return result > 0;
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Ошибка при обновлении трудоустройства в БД: {ex.Message}", "Ошибка UpdateEmployment", MessageBoxButton.OK, MessageBoxImage.Error);
                    return false;
                }
            }
        }


        public bool DeleteEmployment(int id)
        {
            using (SqlConnection connection = new SqlConnection(_connectionString))
            {

                string query = "DELETE FROM [dbo].[Employment] WHERE ID_Employment = @ID_Employment";
                SqlCommand command = new SqlCommand(query, connection);
                command.Parameters.AddWithValue("@ID_Employment", id);

                try
                {
                    connection.Open();
                    int result = command.ExecuteNonQuery();
                    return result > 0;
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Ошибка при удалении трудоустройства из БД: {ex.Message}", "Ошибка DeleteEmployment", MessageBoxButton.OK, MessageBoxImage.Error);
                    return false;
                }
            }
        }


        private Employment MapEmploymentFromReader(SqlDataReader reader)
        {
            return new Employment
            {
                ID_Employment = reader.GetInt32(reader.GetOrdinal("ID_Employment")),
                DateEmployment = reader.GetDateTime(reader.GetOrdinal("DateEmployment")),
                ID_Order = reader.GetInt32(reader.GetOrdinal("ID_Order")),
                ID_Department = reader.GetInt32(reader.GetOrdinal("ID_Department")),
                ID_Position = reader.GetInt32(reader.GetOrdinal("ID_Position")),
                OrderNumber = reader.GetString(reader.GetOrdinal("OrderNumber")),
                DepartmentName = reader.GetString(reader.GetOrdinal("DepartmentName")),
                PositionName = reader.GetString(reader.GetOrdinal("PositionName")),
                EmployeeFullName = reader.GetString(reader.GetOrdinal("EmployeeFullName"))
            };
        }

        private void MapEmploymentToParameters(Employment employment, SqlCommand command)
        {
            command.Parameters.AddWithValue("@DateEmployment", employment.DateEmployment);
            command.Parameters.AddWithValue("@ID_Order", employment.ID_Order);
            command.Parameters.AddWithValue("@ID_Department", employment.ID_Department);
            command.Parameters.AddWithValue("@ID_Position", employment.ID_Position);
        }
    }
}

