using MeatFactoryWpfApp.Models;
using Microsoft.Data.SqlClient;
using System;
using System.Collections.Generic;
using System.Data;

namespace MeatFactoryWpfApp.DataAccess
{
    public class EmployeeService
    {
        private readonly string _connectionString;

        public EmployeeService(string connectionString)
        {
            _connectionString = connectionString;
        }

        public List<Employee> GetEmployeesWithDetails()
        {
            var employees = new List<Employee>();
            using (SqlConnection connection = new SqlConnection(_connectionString))
            {
                string query = @"SELECT
                                    e.ID_Employee, e.Name, e.Surname, e.Patronymic, e.DateOfBirth,
                                    e.Gender, e.PhoneNumber, e.Email, e.ResidentialAddress,
                                    e.WorkExperience, e.MilitaryRegistration, e.ID_Education,
                                    ed.Education AS EducationName
                                 FROM [dbo].[Employee] e
                                 JOIN [dbo].[Education] ed ON e.ID_Education = ed.ID_Education";

                SqlCommand command = new SqlCommand(query, connection);

                connection.Open();
                using (SqlDataReader reader = command.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        employees.Add(MapEmployeeFromReader(reader));
                    }
                }
            }
            return employees;
        }

        public Employee GetEmployeeById(int id)
        {
            Employee employee = null;
            using (SqlConnection connection = new SqlConnection(_connectionString))
            {
                string query = @"SELECT
                                    e.ID_Employee, e.Name, e.Surname, e.Patronymic, e.DateOfBirth,
                                    e.Gender, e.PhoneNumber, e.Email, e.ResidentialAddress,
                                    e.WorkExperience, e.MilitaryRegistration, e.ID_Education,
                                    ed.Education AS EducationName
                                 FROM [dbo].[Employee] e
                                 JOIN [dbo].[Education] ed ON e.ID_Education = ed.ID_Education
                                 WHERE e.ID_Employee = @id";
                SqlCommand command = new SqlCommand(query, connection);
                command.Parameters.AddWithValue("@id", id);
                connection.Open();
                using (SqlDataReader reader = command.ExecuteReader())
                {
                    if (reader.Read())
                    {
                        employee = MapEmployeeFromReader(reader);
                    }
                }
            }
            return employee;
        }

        public bool AddEmployee(Employee employee)
        {
            using (SqlConnection connection = new SqlConnection(_connectionString))
            {
                string query = @"INSERT INTO [dbo].[Employee]
                                   (Name, Surname, Patronymic, DateOfBirth, Gender, PhoneNumber,
                                    Email, ResidentialAddress, WorkExperience, MilitaryRegistration, ID_Education)
                                VALUES
                                   (@Name, @Surname, @Patronymic, @DateOfBirth, @Gender, @PhoneNumber,
                                    @Email, @ResidentialAddress, @WorkExperience, @MilitaryRegistration, @ID_Education)";
                SqlCommand command = new SqlCommand(query, connection);
                MapEmployeeToParameters(employee, command);

                connection.Open();
                int result = command.ExecuteNonQuery();
                return result > 0;
            }
        }

        public bool UpdateEmployee(Employee employee)
        {
            using (SqlConnection connection = new SqlConnection(_connectionString))
            {
                string query = @"UPDATE [dbo].[Employee] SET
                                    Name = @Name, Surname = @Surname, Patronymic = @Patronymic,
                                    DateOfBirth = @DateOfBirth, Gender = @Gender, PhoneNumber = @PhoneNumber,
                                    Email = @Email, ResidentialAddress = @ResidentialAddress,
                                    WorkExperience = @WorkExperience, MilitaryRegistration = @MilitaryRegistration,
                                    ID_Education = @ID_Education
                                 WHERE ID_Employee = @ID_Employee";
                SqlCommand command = new SqlCommand(query, connection);
                MapEmployeeToParameters(employee, command);
                command.Parameters.AddWithValue("@ID_Employee", employee.ID_Employee);

                connection.Open();
                int result = command.ExecuteNonQuery();
                return result > 0;
            }
        }

        public bool DeleteEmployee(int id)
        {
            using (SqlConnection connection = new SqlConnection(_connectionString))
            {
                string query = "DELETE FROM [dbo].[Employee] WHERE ID_Employee = @ID_Employee";
                SqlCommand command = new SqlCommand(query, connection);
                command.Parameters.AddWithValue("@ID_Employee", id);

                connection.Open();
                int result = command.ExecuteNonQuery();
                return result > 0;
            }
        }

        private Employee MapEmployeeFromReader(SqlDataReader reader)
        {
            return new Employee
            {
                ID_Employee = reader.GetInt32(reader.GetOrdinal("ID_Employee")),
                Name = reader.GetString(reader.GetOrdinal("Name")),
                Surname = reader.GetString(reader.GetOrdinal("Surname")),
                Patronymic = reader.IsDBNull(reader.GetOrdinal("Patronymic")) ? null : reader.GetString(reader.GetOrdinal("Patronymic")),
                DateOfBirth = reader.GetDateTime(reader.GetOrdinal("DateOfBirth")),
                Gender = reader.GetString(reader.GetOrdinal("Gender")),
                PhoneNumber = reader.IsDBNull(reader.GetOrdinal("PhoneNumber")) ? null : reader.GetString(reader.GetOrdinal("PhoneNumber")),
                Email = reader.IsDBNull(reader.GetOrdinal("Email")) ? null : reader.GetString(reader.GetOrdinal("Email")),
                ResidentialAddress = reader.IsDBNull(reader.GetOrdinal("ResidentialAddress")) ? null : reader.GetString(reader.GetOrdinal("ResidentialAddress")),
                WorkExperience = reader.GetInt32(reader.GetOrdinal("WorkExperience")),
                MilitaryRegistration = reader.IsDBNull(reader.GetOrdinal("MilitaryRegistration")) ? (int?)null : reader.GetInt32(reader.GetOrdinal("MilitaryRegistration")),
                ID_Education = reader.GetInt32(reader.GetOrdinal("ID_Education")),
                EducationName = reader.IsDBNull(reader.GetOrdinal("EducationName")) ? string.Empty : reader.GetString(reader.GetOrdinal("EducationName")) // Добавляем EducationName
            };
        }

        private void MapEmployeeToParameters(Employee employee, SqlCommand command)
        {
            command.Parameters.AddWithValue("@Name", employee.Name);
            command.Parameters.AddWithValue("@Surname", employee.Surname);
            command.Parameters.AddWithValue("@Patronymic", (object)employee.Patronymic ?? DBNull.Value);
            command.Parameters.AddWithValue("@DateOfBirth", employee.DateOfBirth);
            command.Parameters.AddWithValue("@Gender", employee.Gender);
            command.Parameters.AddWithValue("@PhoneNumber", (object)employee.PhoneNumber ?? DBNull.Value);
            command.Parameters.AddWithValue("@Email", (object)employee.Email ?? DBNull.Value);
            command.Parameters.AddWithValue("@ResidentialAddress", (object)employee.ResidentialAddress ?? DBNull.Value);
            command.Parameters.AddWithValue("@WorkExperience", employee.WorkExperience);
            command.Parameters.AddWithValue("@MilitaryRegistration", (object)employee.MilitaryRegistration ?? DBNull.Value);
            command.Parameters.AddWithValue("@ID_Education", employee.ID_Education);
        }
    }
}

