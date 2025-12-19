using MeatFactoryWpfApp.Models;
using Microsoft.Data.SqlClient;
using System;
using System.Collections.Generic;
using System.Data;

namespace MeatFactoryWpfApp.DataAccess
{
    public class DatabaseService
    {
        private readonly string _connectionString;

        public DatabaseService(string connectionString)
        {
            _connectionString = connectionString;
        }

        private bool IsIdInUse(string tableName, string idColumnName, int id)
        {
            using (var conn = new SqlConnection(_connectionString))
            {
                string query = $"SELECT COUNT(*) FROM dbo.[{tableName}] WHERE [{idColumnName}] = @id";
                var cmd = new SqlCommand(query, conn);
                cmd.Parameters.AddWithValue("@id", id);
                conn.Open();
                int count = (int)cmd.ExecuteScalar();
                return count > 0;
            }
        }

        public List<Department> GetDepartments()
        {
            var departments = new List<Department>();
            using (var conn = new SqlConnection(_connectionString))
            {
                var cmd = new SqlCommand("SELECT ID, Name_Department FROM dbo.Department", conn);
                conn.Open();
                using (var reader = cmd.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        departments.Add(new Department
                        {
                            ID = reader.GetInt32(0),
                            Name_Department = reader.GetString(1)
                        });
                    }
                }
            }
            return departments;
        }

        public void AddDepartment(Department department)
        {
            using (var conn = new SqlConnection(_connectionString))
            {
                var cmd = new SqlCommand("INSERT INTO dbo.Department (Name_Department) VALUES (@Name)", conn);
                cmd.Parameters.AddWithValue("@Name", department.Name_Department);
                conn.Open();
                cmd.ExecuteNonQuery();
            }
        }

        public void UpdateDepartment(Department department)
        {
            using (var conn = new SqlConnection(_connectionString))
            {
                var cmd = new SqlCommand("UPDATE dbo.Department SET Name_Department = @Name WHERE ID = @ID", conn);
                cmd.Parameters.AddWithValue("@Name", department.Name_Department);
                cmd.Parameters.AddWithValue("@ID", department.ID);
                conn.Open();
                cmd.ExecuteNonQuery();
            }
        }

        public bool IsDepartmentInUse(int id)
        {
            return IsIdInUse("Employment", "ID_Department", id) ||
                   IsIdInUse("Transfer", "Where_ID_Department", id) ||
                   IsIdInUse("Transfer", "WhereFrom_ID_Department", id);
        }


        public void DeleteDepartment(int id)
        {
            using (var conn = new SqlConnection(_connectionString))
            {
                var cmd = new SqlCommand("DELETE FROM dbo.Department WHERE ID = @ID", conn);
                cmd.Parameters.AddWithValue("@ID", id);
                conn.Open();
                cmd.ExecuteNonQuery();
            }
        }

        public List<Position> GetPositions()
        {
            var positions = new List<Position>();
            using (var conn = new SqlConnection(_connectionString))
            {
                var cmd = new SqlCommand("SELECT ID, Name_Position, Salary FROM dbo.Position", conn);
                conn.Open();
                using (var reader = cmd.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        positions.Add(new Position
                        {
                            ID = reader.GetInt32(0),
                            Name_Position = reader.GetString(1),
                            Salary = reader.GetDecimal(2)
                        });
                    }
                }
            }
            return positions;
        }

        public void AddPosition(Position position)
        {
            using (var conn = new SqlConnection(_connectionString))
            {
                var cmd = new SqlCommand("INSERT INTO dbo.Position (Name_Position, Salary) VALUES (@Name, @Salary)", conn);
                cmd.Parameters.AddWithValue("@Name", position.Name_Position);
                cmd.Parameters.AddWithValue("@Salary", position.Salary);
                conn.Open();
                cmd.ExecuteNonQuery();
            }
        }

        public void UpdatePosition(Position position)
        {
            using (var conn = new SqlConnection(_connectionString))
            {
                var cmd = new SqlCommand("UPDATE dbo.Position SET Name_Position = @Name, Salary = @Salary WHERE ID = @ID", conn);
                cmd.Parameters.AddWithValue("@Name", position.Name_Position);
                cmd.Parameters.AddWithValue("@Salary", position.Salary);
                cmd.Parameters.AddWithValue("@ID", position.ID);
                conn.Open();
                cmd.ExecuteNonQuery();
            }
        }

        public bool IsPositionInUse(int id)
        {
            return IsIdInUse("Employment", "ID_Position", id) ||
                   IsIdInUse("Transfer", "ID_Position", id);
        }

        public void DeletePosition(int id)
        {
            using (var conn = new SqlConnection(_connectionString))
            {
                var cmd = new SqlCommand("DELETE FROM dbo.Position WHERE ID = @ID", conn);
                cmd.Parameters.AddWithValue("@ID", id);
                conn.Open();
                cmd.ExecuteNonQuery();
            }
        }
        public List<Education> GetEducations()
        {
            var educations = new List<Education>();
            using (var conn = new SqlConnection(_connectionString))
            {
                var cmd = new SqlCommand("SELECT ID_Education, Education FROM dbo.Education", conn);
                conn.Open();
                using (var reader = cmd.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        educations.Add(new Education
                        {
                            ID_Education = reader.GetInt32(0),
                            EducationName = reader.GetString(1)
                        });
                    }
                }
            }
            return educations;
        }

        public void AddEducation(Education education)
        {
            using (var conn = new SqlConnection(_connectionString))
            {
                var cmd = new SqlCommand("INSERT INTO dbo.Education (Education) VALUES (@Name)", conn);
                cmd.Parameters.AddWithValue("@Name", education.EducationName);
                conn.Open();
                cmd.ExecuteNonQuery();
            }
        }

        public void UpdateEducation(Education education)
        {
            using (var conn = new SqlConnection(_connectionString))
            {
                var cmd = new SqlCommand("UPDATE dbo.Education SET Education = @Name WHERE ID_Education = @ID", conn);
                cmd.Parameters.AddWithValue("@Name", education.EducationName);
                cmd.Parameters.AddWithValue("@ID", education.ID_Education);
                conn.Open();
                cmd.ExecuteNonQuery();
            }
        }

        public bool IsEducationInUse(int id)
        {
            return IsIdInUse("Employee", "ID_Education", id);
        }

        public void DeleteEducation(int id)
        {
            using (var conn = new SqlConnection(_connectionString))
            {
                var cmd = new SqlCommand("DELETE FROM dbo.Education WHERE ID_Education = @ID", conn);
                cmd.Parameters.AddWithValue("@ID", id);
                conn.Open();
                cmd.ExecuteNonQuery();
            }
        }
        public List<TypeEncouragement> GetTypeEncouragements()
        {
            var types = new List<TypeEncouragement>();
            using (var conn = new SqlConnection(_connectionString))
            {
                var cmd = new SqlCommand("SELECT ID_TypeEncouragement, TypeEncouragement FROM dbo.TypeEncouragement", conn);
                conn.Open();
                using (var reader = cmd.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        types.Add(new TypeEncouragement
                        {
                            ID_TypeEncouragement = reader.GetInt32(0),
                            TypeEncouragementName = reader.GetString(1)
                        });
                    }
                }
            }
            return types;
        }

        public void AddTypeEncouragement(TypeEncouragement typeEncouragement)
        {
            using (var conn = new SqlConnection(_connectionString))
            {
                var cmd = new SqlCommand("INSERT INTO dbo.TypeEncouragement (TypeEncouragement) VALUES (@Name)", conn);
                cmd.Parameters.AddWithValue("@Name", typeEncouragement.TypeEncouragementName);
                conn.Open();
                cmd.ExecuteNonQuery();
            }
        }

        public void UpdateTypeEncouragement(TypeEncouragement typeEncouragement)
        {
            using (var conn = new SqlConnection(_connectionString))
            {
                var cmd = new SqlCommand("UPDATE dbo.TypeEncouragement SET TypeEncouragement = @Name WHERE ID_TypeEncouragement = @ID", conn);
                cmd.Parameters.AddWithValue("@Name", typeEncouragement.TypeEncouragementName);
                cmd.Parameters.AddWithValue("@ID", typeEncouragement.ID_TypeEncouragement);
                conn.Open();
                cmd.ExecuteNonQuery();
            }
        }

        public bool IsTypeEncouragementInUse(int id)
        {
            return IsIdInUse("Encouragement", "ID_TypeEncouragement", id);
        }

        public void DeleteTypeEncouragement(int id)
        {
            using (var conn = new SqlConnection(_connectionString))
            {
                var cmd = new SqlCommand("DELETE FROM dbo.TypeEncouragement WHERE ID_TypeEncouragement = @ID", conn);
                cmd.Parameters.AddWithValue("@ID", id);
                conn.Open();
                cmd.ExecuteNonQuery();
            }
        }

        public List<TypeVacation> GetTypeVacations()
        {
            var types = new List<TypeVacation>();
            using (var conn = new SqlConnection(_connectionString))
            {
                var cmd = new SqlCommand("SELECT ID_TypeVacation, TypeVacation FROM dbo.TypeVacation", conn);
                conn.Open();
                using (var reader = cmd.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        types.Add(new TypeVacation
                        {
                            ID_TypeVacation = reader.GetInt32(0),
                            TypeVacationName = reader.GetString(1)
                        });
                    }
                }
            }
            return types;
        }

        public void AddTypeVacation(TypeVacation typeVacation)
        {
            using (var conn = new SqlConnection(_connectionString))
            {
                var cmd = new SqlCommand("INSERT INTO dbo.TypeVacation (TypeVacation) VALUES (@Name)", conn);
                cmd.Parameters.AddWithValue("@Name", typeVacation.TypeVacationName);
                conn.Open();
                cmd.ExecuteNonQuery();
            }
        }

        public void UpdateTypeVacation(TypeVacation typeVacation)
        {
            using (var conn = new SqlConnection(_connectionString))
            {
                var cmd = new SqlCommand("UPDATE dbo.TypeVacation SET TypeVacation = @Name WHERE ID_TypeVacation = @ID", conn);
                cmd.Parameters.AddWithValue("@Name", typeVacation.TypeVacationName);
                cmd.Parameters.AddWithValue("@ID", typeVacation.ID_TypeVacation);
                conn.Open();
                cmd.ExecuteNonQuery();
            }
        }

        public bool IsTypeVacationInUse(int id)
        {
            return IsIdInUse("Vacation", "ID_TypeVacation", id);
        }

        public void DeleteTypeVacation(int id)
        {
            using (var conn = new SqlConnection(_connectionString))
            {
                var cmd = new SqlCommand("DELETE FROM dbo.TypeVacation WHERE ID_TypeVacation = @ID", conn);
                cmd.Parameters.AddWithValue("@ID", id);
                conn.Open();
                cmd.ExecuteNonQuery();
            }
        }

        public List<TypeTransfer> GetTypeTransfers()
        {
            var types = new List<TypeTransfer>();
            using (var conn = new SqlConnection(_connectionString))
            {
                var cmd = new SqlCommand("SELECT ID_TypeTransfer, TypeTransfer FROM dbo.TypeTransfer", conn);
                conn.Open();
                using (var reader = cmd.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        types.Add(new TypeTransfer
                        {
                            ID_TypeTransfer = reader.GetInt32(0),
                            TypeTransferName = reader.GetString(1)
                        });
                    }
                }
            }
            return types;
        }

        public void AddTypeTransfer(TypeTransfer typeTransfer)
        {
            using (var conn = new SqlConnection(_connectionString))
            {
                var cmd = new SqlCommand("INSERT INTO dbo.TypeTransfer (TypeTransfer) VALUES (@Name)", conn);
                cmd.Parameters.AddWithValue("@Name", typeTransfer.TypeTransferName);
                conn.Open();
                cmd.ExecuteNonQuery();
            }
        }

        public void UpdateTypeTransfer(TypeTransfer typeTransfer)
        {
            using (var conn = new SqlConnection(_connectionString))
            {
                var cmd = new SqlCommand("UPDATE dbo.TypeTransfer SET TypeTransfer = @Name WHERE ID_TypeTransfer = @ID", conn);
                cmd.Parameters.AddWithValue("@Name", typeTransfer.TypeTransferName);
                cmd.Parameters.AddWithValue("@ID", typeTransfer.ID_TypeTransfer);
                conn.Open();
                cmd.ExecuteNonQuery();
            }
        }

        public bool IsTypeTransferInUse(int id)
        {
            return IsIdInUse("Transfer", "ID_TypeTransfer", id);
        }

        public void DeleteTypeTransfer(int id)
        {
            using (var conn = new SqlConnection(_connectionString))
            {
                var cmd = new SqlCommand("DELETE FROM dbo.TypeTransfer WHERE ID_TypeTransfer = @ID", conn);
                cmd.Parameters.AddWithValue("@ID", id);
                conn.Open();
                cmd.ExecuteNonQuery();
            }
        }

        public List<OrderStatus> GetOrderStatuses()
        {
            var statuses = new List<OrderStatus>();
            using (var conn = new SqlConnection(_connectionString))
            {
                var cmd = new SqlCommand("SELECT ID_OrderStatus, OrderStatus FROM dbo.OrderStatus", conn);
                conn.Open();
                using (var reader = cmd.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        statuses.Add(new OrderStatus
                        {
                            ID_OrderStatus = reader.GetInt32(0),
                            OrderStatusName = reader.GetString(1)
                        });
                    }
                }
            }
            return statuses;
        }

        public void AddOrderStatus(OrderStatus orderStatus)
        {
            using (var conn = new SqlConnection(_connectionString))
            {
                var cmd = new SqlCommand("INSERT INTO dbo.OrderStatus (OrderStatus) VALUES (@Name)", conn);
                cmd.Parameters.AddWithValue("@Name", orderStatus.OrderStatusName);
                conn.Open();
                cmd.ExecuteNonQuery();
            }
        }

        public void UpdateOrderStatus(OrderStatus orderStatus)
        {
            using (var conn = new SqlConnection(_connectionString))
            {
                var cmd = new SqlCommand("UPDATE dbo.OrderStatus SET OrderStatus = @Name WHERE ID_OrderStatus = @ID", conn);
                cmd.Parameters.AddWithValue("@Name", orderStatus.OrderStatusName);
                cmd.Parameters.AddWithValue("@ID", orderStatus.ID_OrderStatus);
                conn.Open();
                cmd.ExecuteNonQuery();
            }
        }

        public bool IsOrderStatusInUse(int id)
        {
            // Проверяем в Order
            return IsIdInUse("Order", "ID_OrderStatus", id);
        }

        public void DeleteOrderStatus(int id)
        {
            using (var conn = new SqlConnection(_connectionString))
            {
                var cmd = new SqlCommand("DELETE FROM dbo.OrderStatus WHERE ID_OrderStatus = @ID", conn);
                cmd.Parameters.AddWithValue("@ID", id);
                conn.Open();
                cmd.ExecuteNonQuery();
            }
        }
    }
}

