using MeatFactoryWpfApp.Models;
using Microsoft.Data.SqlClient;
using System;
using System.Collections.Generic;
using System.Data;
using System.Windows;

namespace MeatFactoryWpfApp.DataAccess
{
    public class OrderService
    {
        private readonly string _connectionString;

        public OrderService(string connectionString)
        {
            _connectionString = connectionString;
        }

        public List<Order> GetOrdersWithDetails()
        {
            var orders = new List<Order>();
            using (SqlConnection connection = new SqlConnection(_connectionString))
            {
                string query = @"SELECT
                                    o.ID_Order, o.OrderNumber, o.OrderDate, o.Reason,
                                    o.ID_Employee, e.Surname + ' ' + e.Name + ' ' + ISNULL(e.Patronymic, '') AS EmployeeFullName,
                                    o.ID_OrderStatus, os.OrderStatus AS OrderStatusName
                                 FROM [dbo].[Order] o
                                 LEFT JOIN [dbo].[Employee] e ON o.ID_Employee = e.ID_Employee
                                 LEFT JOIN [dbo].[OrderStatus] os ON o.ID_OrderStatus = os.ID_OrderStatus";

                SqlCommand command = new SqlCommand(query, connection);

                try
                {
                    connection.Open();
                    using (SqlDataReader reader = command.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            orders.Add(MapOrderFromReader(reader));
                        }
                    }
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Ошибка загрузки приказов: {ex.Message}", "Ошибка БД", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
            return orders;
        }

        public Order GetOrderById(int id)
        {
            Order order = null;
            using (SqlConnection connection = new SqlConnection(_connectionString))
            {
                string query = @"SELECT
                                    o.ID_Order, o.OrderNumber, o.OrderDate, o.Reason,
                                    o.ID_Employee, e.Surname + ' ' + e.Name + ' ' + ISNULL(e.Patronymic, '') AS EmployeeFullName,
                                    o.ID_OrderStatus, os.OrderStatus AS OrderStatusName
                                 FROM [dbo].[Order] o
                                 LEFT JOIN [dbo].[Employee] e ON o.ID_Employee = e.ID_Employee
                                 LEFT JOIN [dbo].[OrderStatus] os ON o.ID_OrderStatus = os.ID_OrderStatus
                                 WHERE o.ID_Order = @id";
                SqlCommand command = new SqlCommand(query, connection);
                command.Parameters.AddWithValue("@id", id);

                try
                {
                    connection.Open();
                    using (SqlDataReader reader = command.ExecuteReader())
                    {
                        if (reader.Read())
                        {
                            order = MapOrderFromReader(reader);
                        }
                    }
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Ошибка загрузки приказа по ID: {ex.Message}", "Ошибка БД", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
            return order;
        }


        public int AddOrder(Order order)
        {
            using (SqlConnection connection = new SqlConnection(_connectionString))
            {
                string query = @"INSERT INTO [dbo].[Order]
                                   (OrderNumber, OrderDate, Reason, ID_Employee, ID_OrderStatus)
                                OUTPUT INSERTED.ID_Order -- Возвращаем ID вставленной строки
                                VALUES
                                   (@OrderNumber, @OrderDate, @Reason, @ID_Employee, @ID_OrderStatus)";

                SqlCommand command = new SqlCommand(query, connection);
                MapOrderToParameters(order, command);

                try
                {
                    connection.Open();
                    object result = command.ExecuteScalar();
                    if (result != null && result != DBNull.Value)
                    {
                        return Convert.ToInt32(result);
                    }
                    else
                    {
                        MessageBox.Show("Не удалось получить ID нового приказа после вставки.", "Ошибка AddOrder", MessageBoxButton.OK, MessageBoxImage.Warning);
                        return 0;
                    }
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Ошибка при добавлении приказа в БД: {ex.Message}", "Ошибка AddOrder", MessageBoxButton.OK, MessageBoxImage.Error);
                    return 0;
                }
            }
        }


        public bool UpdateOrder(Order order)
        {
            using (SqlConnection connection = new SqlConnection(_connectionString))
            {
                string query = @"UPDATE [dbo].[Order] SET
                                    OrderNumber = @OrderNumber, OrderDate = @OrderDate, Reason = @Reason,
                                    ID_Employee = @ID_Employee, ID_OrderStatus = @ID_OrderStatus
                                 WHERE ID_Order = @ID_Order";
                SqlCommand command = new SqlCommand(query, connection);
                MapOrderToParameters(order, command);
                command.Parameters.AddWithValue("@ID_Order", order.ID_Order);

                try
                {
                    connection.Open();
                    int result = command.ExecuteNonQuery();
                    return result > 0;
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Ошибка при обновлении приказа в БД: {ex.Message}", "Ошибка UpdateOrder", MessageBoxButton.OK, MessageBoxImage.Error);
                    return false;
                }
            }
        }

        public bool DeleteOrderAndRelatedData(int orderId)
        {
            using (SqlConnection connection = new SqlConnection(_connectionString))
            {
                connection.Open();
                SqlTransaction transaction = connection.BeginTransaction();
                try
                {
                    DeleteRelatedRecord("Employment", "ID_Order", orderId, connection, transaction);
                    DeleteRelatedRecord("Transfer", "ID_Order", orderId, connection, transaction);
                    DeleteRelatedRecord("Vacation", "ID_Order", orderId, connection, transaction);
                    DeleteRelatedRecord("Medical", "ID_Order", orderId, connection, transaction);
                    DeleteRelatedRecord("Encouragement", "ID_Order", orderId, connection, transaction);
                    DeleteRelatedRecord("Dismissal", "ID_Order", orderId, connection, transaction);

                    SqlCommand cmdDeleteOrder = new SqlCommand("DELETE FROM [dbo].[Order] WHERE ID_Order = @ID_Order", connection, transaction);
                    cmdDeleteOrder.Parameters.AddWithValue("@ID_Order", orderId);
                    int result = cmdDeleteOrder.ExecuteNonQuery();

                    transaction.Commit();
                    return result > 0; 
                }
                catch (Exception ex)
                {
                    transaction.Rollback();
                    MessageBox.Show($"Ошибка при удалении приказа и связанных данных: {ex.Message}", "Ошибка DeleteOrder", MessageBoxButton.OK, MessageBoxImage.Error);
                    return false; 
                }
            }
        }

        private void DeleteRelatedRecord(string tableName, string fkColumnName, int orderId, SqlConnection connection, SqlTransaction transaction)
        {
            string query = $"DELETE FROM dbo.[{tableName}] WHERE [{fkColumnName}] = @OrderId";
            SqlCommand cmd = new SqlCommand(query, connection, transaction);
            cmd.Parameters.AddWithValue("@OrderId", orderId);
            cmd.ExecuteNonQuery(); 
        }


        private Order MapOrderFromReader(SqlDataReader reader)
        {
            return new Order
            {
                ID_Order = reader.GetInt32(reader.GetOrdinal("ID_Order")),
                OrderNumber = reader.GetString(reader.GetOrdinal("OrderNumber")),
                OrderDate = reader.IsDBNull(reader.GetOrdinal("OrderDate")) ? (DateTime?)null : reader.GetDateTime(reader.GetOrdinal("OrderDate")),
                Reason = reader.IsDBNull(reader.GetOrdinal("Reason")) ? null : reader.GetString(reader.GetOrdinal("Reason")),
                ID_Employee = reader.IsDBNull(reader.GetOrdinal("ID_Employee")) ? (int?)null : reader.GetInt32(reader.GetOrdinal("ID_Employee")),
                ID_OrderStatus = reader.IsDBNull(reader.GetOrdinal("ID_OrderStatus")) ? (int?)null : reader.GetInt32(reader.GetOrdinal("ID_OrderStatus")),
                EmployeeFullName = reader.IsDBNull(reader.GetOrdinal("EmployeeFullName")) ? string.Empty : reader.GetString(reader.GetOrdinal("EmployeeFullName")),
                OrderStatusName = reader.IsDBNull(reader.GetOrdinal("OrderStatusName")) ? string.Empty : reader.GetString(reader.GetOrdinal("OrderStatusName"))
            };
        }

        private void MapOrderToParameters(Order order, SqlCommand command)
        {
            command.Parameters.AddWithValue("@OrderNumber", order.OrderNumber);
            command.Parameters.AddWithValue("@OrderDate", (object)order.OrderDate ?? DBNull.Value);
            command.Parameters.AddWithValue("@Reason", (object)order.Reason ?? DBNull.Value);
            command.Parameters.AddWithValue("@ID_Employee", (object)order.ID_Employee ?? DBNull.Value);
            command.Parameters.AddWithValue("@ID_OrderStatus", (object)order.ID_OrderStatus ?? DBNull.Value);
        }
    }
}

