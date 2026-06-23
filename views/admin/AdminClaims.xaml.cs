using InsuranceApp.modules;
using System;
using System.Collections.Generic;
using System.Data;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;

namespace InsuranceApp.views.admin
{
    public partial class AdminClaims : UserControl
    {
        private DataBase _database;

        public AdminClaims()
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

            LoadClaimsAsync();
        }

        private void ApproveButton_Click(object sender, RoutedEventArgs e)
        {
            Button btn = sender as Button;
            if (btn?.Tag == null) return;

            int claimId = Convert.ToInt32(btn.Tag);

            var result = MessageBox.Show($"Схвалити претензію #{claimId}?", "Підтвердження", MessageBoxButton.YesNo, MessageBoxImage.Question);
            if (result == MessageBoxResult.Yes)
            {
                UpdateClaimStatus(claimId, "approved");
            }
        }

        private void RejectButton_Click(object sender, RoutedEventArgs e)
        {
            Button btn = sender as Button;
            if (btn?.Tag == null) return;

            int claimId = Convert.ToInt32(btn.Tag);

            var result = MessageBox.Show($"Відхилити претензію #{claimId}?", "Підтвердження", MessageBoxButton.YesNo, MessageBoxImage.Question);
            if (result == MessageBoxResult.Yes)
            {
                UpdateClaimStatus(claimId, "rejected");
            }
        }

        // Оновлює статус претензії в базі
        private void UpdateClaimStatus(int claimId, string newStatus)
        {
            if (_database == null) return;

            string query = "UPDATE insurance_claims SET status = @status, updated_at = NOW() WHERE id = @id";
            var parameters = new Dictionary<string, object>
            {
                { "@status", newStatus },
                { "@id", claimId }
            };

            try
            {
                int rowsAffected = _database.ExecuteNonQuery(query, parameters);
                if (rowsAffected > 0)
                {
                    string statusText = newStatus == "approved" ? "схвалено" : "відхилено";
                    MessageBox.Show($"Претензію #{claimId} {statusText}", "Успіх", MessageBoxButton.OK, MessageBoxImage.Information);
                    LoadClaimsAsync();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Помилка оновлення статусу: {ex.Message}", "Помилка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private async void LoadClaimsAsync()
        {
            await Task.Run(() =>
            {
                LoadClaims();
                LoadStatistics();
            });
        }

        private void LoadClaims()
        {
            if (_database == null)
                return;

            string query = @"SELECT ic.id, u.name, ic.policy_id, ic.description, ic.status, ic.created_at 
                            FROM insurance_claims ic
                            JOIN users u ON ic.user_id = u.id
                            ORDER BY ic.created_at DESC
                            LIMIT 100";

            try
            {
                DataTable dt = _database.ExecuteSelect(query, null);

                this.Dispatcher.Invoke(() =>
                {
                    var claimsList = new List<dynamic>();
                    if (dt != null && dt.Rows.Count > 0)
                    {
                        foreach (DataRow row in dt.Rows)
                        {
                            claimsList.Add(new
                            {
                                ClaimId = row["id"].ToString(),
                                ClientName = row["name"].ToString(),
                                PolicyNumber = $"POL-{row["policy_id"]:D6}",
                                Description = row["description"].ToString(),
                                Status = GetStatusText(row["status"].ToString()),
                                CreatedAt = Convert.ToDateTime(row["created_at"]).ToString("dd.MM.yyyy")
                            });
                        }
                    }
                    ClaimsDataGrid.ItemsSource = claimsList;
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

        private void LoadStatistics()
        {
            if (_database == null) return;

            try
            {
                string query = @"SELECT 
                    SUM(CASE WHEN status = 'pending' THEN 1 ELSE 0 END) as pending_count,
                    SUM(CASE WHEN status = 'approved' THEN 1 ELSE 0 END) as approved_count,
                    SUM(CASE WHEN status = 'rejected' THEN 1 ELSE 0 END) as rejected_count,
                    SUM(CASE WHEN DATE(created_at) >= DATE_SUB(CURDATE(), INTERVAL 7 DAY) THEN 1 ELSE 0 END) as new_count
                    FROM insurance_claims";

                DataTable dt = _database.ExecuteSelect(query, null);

                if (dt != null && dt.Rows.Count > 0)
                {
                    DataRow row = dt.Rows[0];
                    this.Dispatcher.Invoke(() =>
                    {
                        // Використовуємо хелпер для безпечного читання з бази
                        NewClaimsCount.Text = Helpers.GetInt(row, "new_count").ToString();
                        PendingClaimsCount.Text = Helpers.GetInt(row, "pending_count").ToString();
                        ApprovedClaimsCount.Text = Helpers.GetInt(row, "approved_count").ToString();
                        RejectedClaimsCount.Text = Helpers.GetInt(row, "rejected_count").ToString();
                    });
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Помилка завантаження статистики: {ex.Message}");
            }
        }

        private string GetStatusText(string status)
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
