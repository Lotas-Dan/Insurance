using InsuranceApp.modules;
using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;

namespace InsuranceApp.views.admin
{
    public partial class AddUserWindow : Window
    {
        private DataBase _database;

        public AddUserWindow()
        {
            InitializeComponent();
            _database = DataBase.Create();
        }

        private void CancelBtn_Click(object sender, RoutedEventArgs e)
        {
            this.Close();
        }

        private void SubmitBtn_Click(object sender, RoutedEventArgs e)
        {
            string name = NameInput.Text.Trim();
            string email = EmailInput.Text.Trim();
            string password = PasswordInput.Password.Trim();
            string role = ((ComboBoxItem)RoleCombo.SelectedItem)?.Content?.ToString() ?? "client";

            if (string.IsNullOrEmpty(name) || string.IsNullOrEmpty(email) || string.IsNullOrEmpty(password))
            {
                MessageBox.Show("Заповніть усі поля!", "Помилка", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            try
            {
                // Перевіряємо чи email вже зайнятий
                string checkQuery = "SELECT COUNT(*) FROM users WHERE email = @email";
                var checkParams = new Dictionary<string, object> { { "@email", email } };
                string exists = _database.ExecuteScalar(checkQuery, checkParams);
                if (!string.IsNullOrEmpty(exists) && Convert.ToInt32(exists) > 0)
                {
                    MessageBox.Show("Користувач з таким email вже існує!", "Помилка", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                // Додаємо користувача
                string insertQuery = @"INSERT INTO users (name, email, password, role, status, created_at) 
                                      VALUES (@name, @email, @password, @role, 'active', NOW())";

                var insertParams = new Dictionary<string, object>
                {
                    { "@name", name },
                    { "@email", email },
                    { "@password", password },
                    { "@role", role }
                };

                int rows = _database.ExecuteNonQuery(insertQuery, insertParams);
                if (rows > 0)
                {
                    MessageBox.Show($"✅ Користувача {name} успішно додано!", "Успіх", MessageBoxButton.OK, MessageBoxImage.Information);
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
