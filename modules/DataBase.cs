using MySql.Data.MySqlClient;
using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data;
using System.Linq;

namespace InsuranceApp.modules
{
    // Клас для роботи з базою даних MySQL
    internal class DataBase
    {
        private readonly string _connectionString;

        public DataBase(string server, uint port, string userID, string password, string database)
        {
            var builder = new MySqlConnectionStringBuilder
            {
                Server = server,
                Port = port,
                UserID = userID,
                Password = password,
                Database = database,
                ConnectionTimeout = 15,
                SslMode = MySqlSslMode.Disabled,
                Pooling = true,
                ConnectionLifeTime = 60
            };
            _connectionString = builder.ToString() + ";AllowPublicKeyRetrieval=True;";
        }

        // Створює екземпляр DataBase з налаштувань App.config
        public static DataBase Create()
        {
            return new DataBase(
                ConfigurationManager.ConnectionStrings["Server"].ConnectionString,
                Convert.ToUInt32(ConfigurationManager.ConnectionStrings["Port"].ConnectionString),
                ConfigurationManager.ConnectionStrings["UserID"].ConnectionString,
                ConfigurationManager.ConnectionStrings["Password"].ConnectionString,
                ConfigurationManager.ConnectionStrings["Database"].ConnectionString);
        }

        // Виконує запит і повертає одне значення
        public string ExecuteScalar(string query, Dictionary<string, object> parameters = null)
        {
            try
            {
                using (var connection = new MySqlConnection(_connectionString))
                {
                    connection.Open();
                    using (var command = new MySqlCommand(query, connection))
                    {
                        if (parameters != null)
                        {
                            foreach (var param in parameters)
                                command.Parameters.AddWithValue(param.Key, param.Value);
                        }
                        var result = command.ExecuteScalar();
                        return result?.ToString();
                    }
                }
            }
            catch (Exception ex)
            {
                throw new Exception("Помилка виконання Scalar-запиту. Детальніше: " + ex.Message, ex);
            }
        }

        // Виконує SELECT запит і повертає таблицю
        public DataTable ExecuteSelect(string query, Dictionary<string, object> parameters = null)
        {
            DataTable dataTable = new DataTable();
            try
            {
                using (var connection = new MySqlConnection(_connectionString))
                {
                    connection.Open();
                    using (var command = new MySqlCommand(query, connection))
                    {
                        if (parameters != null)
                        {
                            foreach (var param in parameters)
                                command.Parameters.AddWithValue(param.Key, param.Value);
                        }

                        using (var adapter = new MySqlDataAdapter(command))
                        {
                            adapter.Fill(dataTable);
                        }
                    }
                }
                return dataTable;
            }
            catch (Exception ex)
            {
                throw new Exception($"Помилка виконання SELECT запиту. Детальніше: {ex.Message}", ex);
            }
        }

        // Виконує INSERT, UPDATE або DELETE запит
        public int ExecuteNonQuery(string query, Dictionary<string, object> parameters = null)
        {
            try
            {
                using (var connection = new MySqlConnection(_connectionString))
                {
                    connection.Open();
                    using (var command = new MySqlCommand(query, connection))
                    {
                        if (parameters != null)
                        {
                            foreach (var param in parameters)
                                command.Parameters.AddWithValue(param.Key, param.Value);
                        }
                        return command.ExecuteNonQuery();
                    }
                }
            }
            catch (Exception ex)
            {
                throw new Exception($"Помилка виконання INSERT/UPDATE/DELETE запиту. Детальніше: {ex.Message}", ex);
            }
        }

        // Виконує запит і конвертує результат у потрібний тип
        public T ExecuteScalar<T>(string query, Dictionary<string, object> parameters = null) where T : struct
        {
            string result = ExecuteScalar(query, parameters);
            if (string.IsNullOrEmpty(result))
                return default(T);

            try
            {
                return (T)Convert.ChangeType(result, typeof(T));
            }
            catch
            {
                return default(T);
            }
        }

        // Перевіряє чи існує запис в таблиці
        public bool RecordExists(string tableName, Dictionary<string, object> whereConditions)
        {
            try
            {
                string conditions = string.Join(" AND ", whereConditions.Keys.Select(k => $"{k} = @{k}"));
                string query = $"SELECT COUNT(*) FROM {tableName} WHERE {conditions}";

                string result = ExecuteScalar(query, whereConditions);
                return !string.IsNullOrEmpty(result) && int.Parse(result) > 0;
            }
            catch (Exception ex)
            {
                throw new Exception($"Помилка перевірки існування запису: {ex.Message}", ex);
            }
        }
    }
}
