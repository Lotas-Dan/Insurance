using InsuranceApp.modules;
using System;
using System.Collections.Generic;
using System.Data;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;

namespace InsuranceApp.views.admin
{
    public partial class AdminUsers : UserControl
    {
        private DataBase _database;

        public AdminUsers()
        {
            InitializeComponent();

            // Підключаємось до бази
            try
            {
                _database = DataBase.Create();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Помилка підключення до БД: {ex.Message}", "Помилка", MessageBoxButton.OK, MessageBoxImage.Error);
            }

            // Підписуємось на кнопки і пошук
            RefreshUsersButton.Click += (s, e) => LoadUsersAsync();
            AddUserButton.Click += AddUserButton_Click;
            SearchUserBox.TextChanged += (s, e) => SearchUsers();

            // Placeholder для пошуку
            SearchUserBox.GotFocus += (s, e) =>
            {
                if (SearchUserBox.Text == "Пошук по імені або email...")
                    SearchUserBox.Text = "";
            };
            SearchUserBox.LostFocus += (s, e) =>
            {
                if (string.IsNullOrWhiteSpace(SearchUserBox.Text))
                    SearchUserBox.Text = "Пошук по імені або email...";
            };
            SearchUserBox.Text = "Пошук по імені або email...";

            LoadUsersAsync();
        }

        private void AddUserButton_Click(object sender, RoutedEventArgs e)
        {
            var addUserWindow = new AddUserWindow();
            if (addUserWindow.ShowDialog() == true)
            {
                LoadUsersAsync();
            }
        }

        private void EditButton_Click(object sender, RoutedEventArgs e)
        {
            Button btn = sender as Button;
            if (btn?.Tag == null) return;

            int userId = Convert.ToInt32(btn.Tag);
            
            var editUserWindow = new EditUserWindow(userId, _database);
            if (editUserWindow.ShowDialog() == true)
            {
                LoadUsersAsync();
            }
        }

        private void DeleteButton_Click(object sender, RoutedEventArgs e)
        {
            Button btn = sender as Button;
            if (btn?.Tag == null) return;

            int userId = Convert.ToInt32(btn.Tag);

            // Не можна видалити себе
            if (userId == UserSession.Instance.Id)
            {
                MessageBox.Show("Ви не можете видалити свій власний акаунт!", "Помилка", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            var result = MessageBox.Show($"Ви впевнені, що хочете видалити користувача #{userId}?\nЦю дію не можна скасувати.", "Підтвердження видалення", MessageBoxButton.YesNo, MessageBoxImage.Warning);
            if (result != MessageBoxResult.Yes)
                return;

            try
            {
                string query = "DELETE FROM users WHERE id = @id";
                var parameters = new Dictionary<string, object> { { "@id", userId } };

                int rows = _database.ExecuteNonQuery(query, parameters);
                if (rows > 0)
                {
                    MessageBox.Show("✅ Користувача видалено!", "Успіх", MessageBoxButton.OK, MessageBoxImage.Information);
                    LoadUsersAsync();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Помилка видалення: {ex.Message}", "Помилка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void SearchUsers()
        {
            if (_database == null)
                return;

            string searchText = SearchUserBox.Text.Trim();
            if (string.IsNullOrEmpty(searchText) || searchText == "Пошук по імені або email...")
            {
                LoadUsersAsync();
                return;
            }

            string query = @"SELECT id, name, email, role, status, created_at FROM users 
                            WHERE name LIKE @search OR email LIKE @search 
                            ORDER BY created_at DESC";

            var parameters = new Dictionary<string, object>
            {
                { "@search", $"%{searchText}%" }
            };

            try
            {
                DataTable dt = _database.ExecuteSelect(query, parameters);
                this.Dispatcher.Invoke(() =>
                {
                    UsersDataGrid.ItemsSource = ConvertToUsersList(dt);
                });
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Помилка пошуку: {ex.Message}", "Помилка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private async void LoadUsersAsync()
        {
            await Task.Run(() => LoadUsers());
        }

        private void LoadUsers()
        {
            if (_database == null)
                return;

            string query = "SELECT id, name, email, role, status, created_at FROM users ORDER BY created_at DESC LIMIT 100";

            try
            {
                DataTable dt = _database.ExecuteSelect(query, null);

                this.Dispatcher.Invoke(() =>
                {
                    UsersDataGrid.ItemsSource = ConvertToUsersList(dt);
                });
            }
            catch (Exception ex)
            {
                this.Dispatcher.Invoke(() =>
                {
                    MessageBox.Show($"Помилка завантаження користувачів: {ex.Message}", "Помилка", MessageBoxButton.OK, MessageBoxImage.Error);
                });
            }
        }

        // Конвертує DataTable в список для DataGrid
        private List<dynamic> ConvertToUsersList(DataTable dt)
        {
            var usersList = new List<dynamic>();
            if (dt != null && dt.Rows.Count > 0)
            {
                foreach (DataRow row in dt.Rows)
                {
                    usersList.Add(new
                    {
                        Id = row["id"].ToString(),
                        Name = row["name"].ToString(),
                        Email = row["email"].ToString(),
                        Role = row["role"].ToString(),
                        Status = row["status"].ToString(),
                        CreatedAt = Convert.ToDateTime(row["created_at"]).ToString("dd.MM.yyyy")
                    });
                }
            }
            return usersList;
        }

        // Хелпер для створення лейбла
        private TextBlock CreateLabel(string text)
        {
            return new TextBlock
            {
                Text = text,
                Foreground = new System.Windows.Media.SolidColorBrush((System.Windows.Media.Color)System.Windows.Media.ColorConverter.ConvertFromString("#8B93B0")),
                FontSize = 12,
                FontWeight = FontWeights.Medium,
                Margin = new Thickness(0, 0, 0, 6)
            };
        }

        // Хелпер для створення текстового поля
        private TextBox CreateTextBox()
        {
            return new TextBox
            {
                MinHeight = 38,
                FontSize = 13,
                Margin = new Thickness(0, 0, 0, 12)
            };
        }
    }
}
