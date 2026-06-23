using InsuranceApp.modules;
using System;
using System.Collections.Generic;
using System.Data;
using System.Windows;
using System.Windows.Controls;

namespace InsuranceApp.views.admin
{
    public partial class EditUserWindow : Window
    {
        private DataBase _database;
        private int _userId;

        public EditUserWindow(int userId, DataBase database)
        {
            InitializeComponent();
            _userId = userId;
            _database = database;
            
            TitleText.Text = $"✏️ Редагувати користувача #{_userId}";
            LoadUserData();
        }

        private void LoadUserData()
        {
            try
            {
                string query = "SELECT id, name, email, role, status FROM users WHERE id = @id";
                var parameters = new Dictionary<string, object> { { "@id", _userId } };
                DataTable dt = _database.ExecuteSelect(query, parameters);

                if (dt != null && dt.Rows.Count > 0)
                {
                    DataRow userRow = dt.Rows[0];
                    NameInput.Text = userRow["name"].ToString();
                    EmailInput.Text = userRow["email"].ToString();

                    string role = userRow["role"].ToString();
                    RoleCombo.SelectedIndex = role == "admin" ? 1 : 0;

                    string status = userRow["status"].ToString();
                    StatusCombo.SelectedIndex = status == "blocked" ? 1 : status == "inactive" ? 2 : 0;
                }
                else
                {
                    MessageBox.Show("Користувача не знайдено", "Помилка", MessageBoxButton.OK, MessageBoxImage.Error);
                    this.Close();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Помилка завантаження даних: {ex.Message}", "Помилка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void CancelBtn_Click(object sender, RoutedEventArgs e)
        {
            this.Close();
        }

        private void SaveBtn_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                string updateQuery = @"UPDATE users SET name = @name, email = @email, role = @role, status = @status, updated_at = NOW() WHERE id = @id";
                var updateParams = new Dictionary<string, object>
                {
                    { "@name", NameInput.Text.Trim() },
                    { "@email", EmailInput.Text.Trim() },
                    { "@role", ((ComboBoxItem)RoleCombo.SelectedItem)?.Content?.ToString() ?? "client" },
                    { "@status", ((ComboBoxItem)StatusCombo.SelectedItem)?.Content?.ToString() ?? "active" },
                    { "@id", _userId }
                };

                int rows = _database.ExecuteNonQuery(updateQuery, updateParams);
                if (rows > 0)
                {
                    MessageBox.Show("✅ Дані користувача оновлено!", "Успіх", MessageBoxButton.OK, MessageBoxImage.Information);
                    this.DialogResult = true;
                    this.Close();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Помилка: {ex.Message}", "Помилка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
    }
}
