using InsuranceApp.modules;
using System;
using System.Collections.Generic;
using System.Data;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;

namespace InsuranceApp.views.home
{
    public partial class MyPolicies : UserControl
    {
        private DataBase _database;

        public MyPolicies()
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

            // Показуємо поліси або повідомлення для гостя
            if (UserSession.Instance.IsAuthorized())
            {
                GuestMessage.Visibility = Visibility.Collapsed;
                PoliciesPanel.Visibility = Visibility.Visible;
                LoadUserPoliciesAsync();
            }
            else
            {
                GuestMessage.Visibility = Visibility.Visible;
                PoliciesPanel.Visibility = Visibility.Collapsed;
                ActivePoliciesCount.Text = "0";
                NextPaymentText.Text = "—";
            }
        }

        private async void LoadUserPoliciesAsync()
        {
            await Task.Run(() => FetchPolicies());
        }

        private void FetchPolicies()
        {
            if (_database == null || !UserSession.Instance.IsAuthorized())
                return;

            var policiesList = new List<PolicyDisplayModel>();
            string query = @"SELECT id, insurance_type, amount, created_at, status 
                           FROM policies 
                           WHERE user_id = @id 
                           ORDER BY created_at DESC";

            var paramsList = new Dictionary<string, object> { { "@id", UserSession.Instance.Id } };

            try
            {
                DataTable dt = _database.ExecuteSelect(query, paramsList);

                int activeCount = 0;

                if (dt != null && dt.Rows.Count > 0)
                {
                    foreach (DataRow row in dt.Rows)
                    {
                        DateTime startDate = Convert.ToDateTime(row["created_at"]);
                        string status = row["status"].ToString();
                        decimal amount = Convert.ToDecimal(row["amount"]);

                        if (status == "active") activeCount++;

                        policiesList.Add(new PolicyDisplayModel
                        {
                            Id = Convert.ToInt32(row["id"]),
                            ContractNumber = $"POL-{row["id"]:D6}",
                            InsuranceType = row["insurance_type"].ToString(),
                            Amount = amount,
                            FormattedAmount = $"₴ {amount:N0}",
                            StartDate = startDate.ToString("dd.MM.yyyy"),
                            EndDate = startDate.AddYears(1).ToString("dd.MM.yyyy"),
                            Status = status,
                            StatusDisplay = GetStatusDisplay(status),
                            StatusBackground = GetStatusBackground(status),
                            StatusForeground = GetStatusForeground(status)
                        });
                    }
                }

                // Наступний платіж
                string nextPayment = "—";
                try
                {
                    string paymentQuery = @"SELECT MIN(due_date) as next_date, amount 
                                          FROM payments 
                                          WHERE user_id = @id AND status = 'pending'
                                          GROUP BY due_date
                                          ORDER BY due_date ASC
                                          LIMIT 1";

                    DataTable payDt = _database.ExecuteSelect(paymentQuery, paramsList);
                    if (payDt != null && payDt.Rows.Count > 0)
                    {
                        DateTime nextDate = Convert.ToDateTime(payDt.Rows[0]["next_date"]);
                        decimal payAmount = Convert.ToDecimal(payDt.Rows[0]["amount"]);
                        nextPayment = $"{nextDate:dd.MM.yyyy} — {payAmount:N0} ₴";
                    }
                }
                catch { }

                // Оновлюємо інтерфейс
                this.Dispatcher.Invoke(() =>
                {
                    PoliciesGrid.ItemsSource = policiesList;
                    ActivePoliciesCount.Text = activeCount.ToString();
                    NextPaymentText.Text = nextPayment;
                });
            }
            catch (Exception ex)
            {
                this.Dispatcher.Invoke(() =>
                {
                    PoliciesGrid.ItemsSource = null;
                    MessageBox.Show($"Помилка завантаження полісів: {ex.Message}", "Помилка", MessageBoxButton.OK, MessageBoxImage.Error);
                });
            }
        }

        private string GetStatusDisplay(string status)
        {
            switch (status)
            {
                case "active": return "Активний";
                case "expired": return "Завершений";
                case "cancelled": return "Скасований";
                default: return status;
            }
        }

        private string GetStatusBackground(string status)
        {
            switch (status)
            {
                case "active": return "#102A24";
                case "expired": return "#2A2A1A";
                case "cancelled": return "#2D1F24";
                default: return "#1F2235";
            }
        }

        private string GetStatusForeground(string status)
        {
            switch (status)
            {
                case "active": return "#2ECC71";
                case "expired": return "#FFB822";
                case "cancelled": return "#E74C3C";
                default: return "#666B86";
            }
        }
    }

    // Модель для відображення полісу в таблиці
    public class PolicyDisplayModel
    {
        public int Id { get; set; }
        public string ContractNumber { get; set; }
        public string InsuranceType { get; set; }
        public decimal Amount { get; set; }
        public string FormattedAmount { get; set; }
        public string StartDate { get; set; }
        public string EndDate { get; set; }
        public string Status { get; set; }
        public string StatusDisplay { get; set; }
        public string StatusBackground { get; set; }
        public string StatusForeground { get; set; }
    }
}
