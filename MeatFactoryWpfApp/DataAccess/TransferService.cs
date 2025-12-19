using MeatFactoryWpfApp.Models;
using Microsoft.Data.SqlClient;
using System;
using System.Collections.Generic;
using System.Data;
using System.Windows;

namespace MeatFactoryWpfApp.DataAccess
{
    public class TransferService
    {
        private readonly string _connectionString;

        public TransferService(string connectionString)
        {
            _connectionString = connectionString;
        }

        public List<Transfer> GetTransfersWithDetails()
        {
            var transfers = new List<Transfer>();
            using (SqlConnection connection = new SqlConnection(_connectionString))
            {
                string query = @"SELECT
                                    t.ID_Transfer, t.TransferDate,
                                    t.ID_Order, o.OrderNumber,
                                    t.Where_ID_Department, d_to.Name_Department AS ToDepartmentName,
                                    t.WhereFrom_ID_Department, d_from.Name_Department AS FromDepartmentName,
                                    t.ID_Position, p.Name_Position AS NewPositionName,
                                    t.ID_TypeTransfer, tt.TypeTransfer AS TypeTransferName,
                                    e.Surname + ' ' + e.Name + ' ' + ISNULL(e.Patronymic, '') AS EmployeeFullName
                                 FROM [dbo].[Transfer] t
                                 JOIN [dbo].[Order] o ON t.ID_Order = o.ID_Order
                                 JOIN [dbo].[Employee] e ON o.ID_Employee = e.ID_Employee
                                 JOIN [dbo].[Department] d_to ON t.Where_ID_Department = d_to.ID
                                 JOIN [dbo].[Department] d_from ON t.WhereFrom_ID_Department = d_from.ID
                                 JOIN [dbo].[Position] p ON t.ID_Position = p.ID
                                 JOIN [dbo].[TypeTransfer] tt ON t.ID_TypeTransfer = tt.ID_TypeTransfer";

                SqlCommand command = new SqlCommand(query, connection);

                try
                {
                    connection.Open();
                    using (SqlDataReader reader = command.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            transfers.Add(MapTransferFromReader(reader));
                        }
                    }
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Ошибка загрузки данных о переводах: {ex.Message}", "Ошибка БД", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
            return transfers;
        }

        public Transfer GetTransferById(int id)
        {
            Transfer transfer = null;
            using (SqlConnection connection = new SqlConnection(_connectionString))
            {
                string query = @"SELECT
                                    t.ID_Transfer, t.TransferDate,
                                    t.ID_Order, o.OrderNumber,
                                    t.Where_ID_Department, d_to.Name_Department AS ToDepartmentName,
                                    t.WhereFrom_ID_Department, d_from.Name_Department AS FromDepartmentName,
                                    t.ID_Position, p.Name_Position AS NewPositionName,
                                    t.ID_TypeTransfer, tt.TypeTransfer AS TypeTransferName,
                                    e.Surname + ' ' + e.Name + ' ' + ISNULL(e.Patronymic, '') AS EmployeeFullName
                                 FROM [dbo].[Transfer] t
                                 JOIN [dbo].[Order] o ON t.ID_Order = o.ID_Order
                                 JOIN [dbo].[Employee] e ON o.ID_Employee = e.ID_Employee
                                 JOIN [dbo].[Department] d_to ON t.Where_ID_Department = d_to.ID
                                 JOIN [dbo].[Department] d_from ON t.WhereFrom_ID_Department = d_from.ID
                                 JOIN [dbo].[Position] p ON t.ID_Position = p.ID
                                 JOIN [dbo].[TypeTransfer] tt ON t.ID_TypeTransfer = tt.ID_TypeTransfer
                                 WHERE t.ID_Transfer = @id";
                SqlCommand command = new SqlCommand(query, connection);
                command.Parameters.AddWithValue("@id", id);

                try
                {
                    connection.Open();
                    using (SqlDataReader reader = command.ExecuteReader())
                    {
                        if (reader.Read())
                        {
                            transfer = MapTransferFromReader(reader);
                        }
                    }
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Ошибка загрузки перевода по ID: {ex.Message}", "Ошибка БД", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
            return transfer;
        }

        public bool AddTransfer(Transfer transfer)
        {
            using (SqlConnection connection = new SqlConnection(_connectionString))
            {
                string query = @"INSERT INTO [dbo].[Transfer]
                                   (TransferDate, Where_ID_Department, WhereFrom_ID_Department, ID_TypeTransfer, ID_Order, ID_Position)
                                VALUES
                                   (@TransferDate, @Where_ID_Department, @WhereFrom_ID_Department, @ID_TypeTransfer, @ID_Order, @ID_Position)";
                SqlCommand command = new SqlCommand(query, connection);
                MapTransferToParameters(transfer, command);

                try
                {
                    connection.Open();
                    int result = command.ExecuteNonQuery();
                    return result > 0;
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Ошибка при добавлении перевода в БД: {ex.Message}", "Ошибка AddTransfer", MessageBoxButton.OK, MessageBoxImage.Error);
                    return false;
                }
            }
        }

        public bool UpdateTransfer(Transfer transfer)
        {
            using (SqlConnection connection = new SqlConnection(_connectionString))
            {
                string query = @"UPDATE [dbo].[Transfer] SET
                                    TransferDate = @TransferDate,
                                    Where_ID_Department = @Where_ID_Department,
                                    WhereFrom_ID_Department = @WhereFrom_ID_Department,
                                    ID_TypeTransfer = @ID_TypeTransfer,
                                    ID_Order = @ID_Order,
                                    ID_Position = @ID_Position
                                 WHERE ID_Transfer = @ID_Transfer";
                SqlCommand command = new SqlCommand(query, connection);
                MapTransferToParameters(transfer, command);
                command.Parameters.AddWithValue("@ID_Transfer", transfer.ID_Transfer);

                try
                {
                    connection.Open();
                    int result = command.ExecuteNonQuery();
                    return result > 0;
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Ошибка при обновлении перевода в БД: {ex.Message}", "Ошибка UpdateTransfer", MessageBoxButton.OK, MessageBoxImage.Error);
                    return false;
                }
            }
        }

        public bool DeleteTransfer(int id)
        {
            using (SqlConnection connection = new SqlConnection(_connectionString))
            {
                string query = "DELETE FROM [dbo].[Transfer] WHERE ID_Transfer = @ID_Transfer";
                SqlCommand command = new SqlCommand(query, connection);
                command.Parameters.AddWithValue("@ID_Transfer", id);

                try
                {
                    connection.Open();
                    int result = command.ExecuteNonQuery();
                    return result > 0;
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Ошибка при удалении перевода из БД: {ex.Message}", "Ошибка DeleteTransfer", MessageBoxButton.OK, MessageBoxImage.Error);
                    return false;
                }
            }
        }


        private Transfer MapTransferFromReader(SqlDataReader reader)
        {
            return new Transfer
            {
                ID_Transfer = reader.GetInt32(reader.GetOrdinal("ID_Transfer")),
                TransferDate = reader.GetDateTime(reader.GetOrdinal("TransferDate")),
                ID_Order = reader.GetInt32(reader.GetOrdinal("ID_Order")),
                Where_ID_Department = reader.GetInt32(reader.GetOrdinal("Where_ID_Department")),
                WhereFrom_ID_Department = reader.GetInt32(reader.GetOrdinal("WhereFrom_ID_Department")),
                ID_Position = reader.GetInt32(reader.GetOrdinal("ID_Position")),
                ID_TypeTransfer = reader.GetInt32(reader.GetOrdinal("ID_TypeTransfer")),
                OrderNumber = reader.GetString(reader.GetOrdinal("OrderNumber")),
                ToDepartmentName = reader.GetString(reader.GetOrdinal("ToDepartmentName")),
                FromDepartmentName = reader.GetString(reader.GetOrdinal("FromDepartmentName")),
                NewPositionName = reader.GetString(reader.GetOrdinal("NewPositionName")),
                TypeTransferName = reader.GetString(reader.GetOrdinal("TypeTransferName")),
                EmployeeFullName = reader.GetString(reader.GetOrdinal("EmployeeFullName"))
            };
        }

        private void MapTransferToParameters(Transfer transfer, SqlCommand command)
        {
            command.Parameters.AddWithValue("@TransferDate", transfer.TransferDate);
            command.Parameters.AddWithValue("@Where_ID_Department", transfer.Where_ID_Department);
            command.Parameters.AddWithValue("@WhereFrom_ID_Department", transfer.WhereFrom_ID_Department);
            command.Parameters.AddWithValue("@ID_TypeTransfer", transfer.ID_TypeTransfer);
            command.Parameters.AddWithValue("@ID_Order", transfer.ID_Order);
            command.Parameters.AddWithValue("@ID_Position", transfer.ID_Position);
        }
    }
}