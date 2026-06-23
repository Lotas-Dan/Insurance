using InsuranceApp.modules;
using System;
using System.Collections.Generic;
using System.Data;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;

namespace InsuranceApp.views.home
{
    public partial class Issues : UserControl
    {
        private DataBase _database;

        public Issues()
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

            CreateIssueButton.Click += CreateIssueButton_Click;
            LoadIssuesAsync();
        }

        private void CreateIssueButton_Click(object sender, RoutedEventArgs e)
        {
            // Перевіряємо чи користувач авторизований
            if (!UserSession.Instance.IsAuthorized())
            {
                MessageBox.Show("Будь ласка, авторизуйтесь для створення претензії", "Потрібен вхід", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            if (_database == null)
            {
                MessageBox.Show("Немає підключення до бази даних", "Помилка", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            // Завантажуємо активні поліси користувача
            string policiesQuery = @"SELECT id, insurance_type FROM policies 
                                    WHERE user_id = @user_id AND status = 'active'
                                    ORDER BY created_at DESC";
            var policiesParams = new Dictionary<string, object> { { "@user_id", UserSession.Instance.Id } };

            DataTable policiesDt;
            try
            {
                policiesDt = _database.ExecuteSelect(policiesQuery, policiesParams);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Помилка завантаження полісів: {ex.Message}", "Помилка", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            if (policiesDt == null || policiesDt.Rows.Count == 0)
            {
                MessageBox.Show("У вас немає активних полісів для створення претензії.\nСпочатку оформіть поліс у каталозі.", "Немає полісів", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            // Створюємо діалогове вікно
            var createIssueDialog = new CreateIssueWindow(policiesDt, _database);
            if (createIssueDialog.ShowDialog() == true)
            {
                LoadIssuesAsync();
            }
        }

        private async void LoadIssuesAsync()
        {
            await Task.Run(() => LoadIssues());
        }

        private void LoadIssues()
        {
            if (_database == null)
                return;

            // Якщо користувач не авторизований — показуємо пусту сторінку
            if (!UserSession.Instance.IsAuthorized())
            {
                this.Dispatcher.Invoke(() =>
                {
                    IssuesGrid.Visibility = Visibility.Collapsed;
                    EmptyStateBorder.Visibility = Visibility.Visible;
                });
                return;
            }

            // Завантажуємо претензії з бази
            string query = @"SELECT id, policy_id, description, status, created_at 
                           FROM insurance_claims 
                           WHERE user_id = @user_id 
                           ORDER BY created_at DESC";

            var parameters = new Dictionary<string, object> { { "@user_id", UserSession.Instance.Id } };

            try
            {
                DataTable dt = _database.ExecuteSelect(query, parameters);

                this.Dispatcher.Invoke(() =>
                {
                    if (dt != null && dt.Rows.Count > 0)
                    {
                        var issuesList = new List<dynamic>();
                        foreach (DataRow row in dt.Rows)
                        {
                            issuesList.Add(new
                            {
                                ID = row["id"].ToString(),
                                DateSubmitted = Convert.ToDateTime(row["created_at"]).ToString("dd.MM.yyyy"),
                                PolicyId = $"POL-{row["policy_id"]:D6}",
                                Description = row["description"].ToString(),
                                Status = GetStatusDisplay(row["status"].ToString())
                            });
                        }
                        IssuesGrid.ItemsSource = issuesList;
                        EmptyStateBorder.Visibility = Visibility.Collapsed;
                        IssuesGrid.Visibility = Visibility.Visible;
                    }
                    else
                    {
                        IssuesGrid.Visibility = Visibility.Collapsed;
                        EmptyStateBorder.Visibility = Visibility.Visible;
                    }
                });
            }
            catch (Exception ex)
            {
                this.Dispatcher.Invoke(() =>
                {
                    MessageBox.Show($"Помилка завантаження претензій: {ex.Message}", "Помилка", MessageBoxButton.OK, MessageBoxImage.Error);
                });
            }
        }

        // Повертає текстове відображення статусу
        private string GetStatusDisplay(string status)
        {
            switch (status)
            {
                case "pending":
                    return "⏳ На розгляді";
                case "approved":
                    return "✅ Схвалено";
                case "rejected":
                    return "❌ Відхилено";
                case "closed":
                    return "🔒 Закрито";
                default:
                    return status;
            }
        }
    }
}
