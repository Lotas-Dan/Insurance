using InsuranceApp.modules;
using System;
using System.Collections.Generic;
using System.Data;
using System.IO;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;

namespace InsuranceApp.views.admin
{
    public partial class AdminReports : UserControl
    {
        private DataBase _database;

        // Кешовані значення для CSV експорту
        private decimal _cachedPremiums;
        private decimal _cachedClaimsAmount;
        private decimal _cachedProfit;
        private int _cachedTotalPolicies;
        private int _cachedActivePolicies;
        private int _cachedNewPolicies;
        private int _cachedExpiredPolicies;
        private int _cachedCancelledPolicies;
        private int _cachedTotalClaims;
        private string _cachedAvgDays;
        private string _cachedApprovalPct;

        public AdminReports()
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

            // Підписуємось на кнопки
            RefreshReportsButton.Click += (s, e) => LoadReportsAsync();
            ExportCsvButton.Click += (s, e) => ExportCSV();

            LoadReportsAsync();
        }

        private async void LoadReportsAsync()
        {
            await Task.Run(() => LoadReports());
        }

        private void LoadReports()
        {
            if (_database == null)
                return;

            try
            {
                LoadFinancialMetrics();
                LoadPolicyStatistics();
                LoadClaimsStatistics();
            }
            catch (Exception ex)
            {
                this.Dispatcher.Invoke(() =>
                {
                    MessageBox.Show($"Помилка завантаження звітів: {ex.Message}", "Помилка", MessageBoxButton.OK, MessageBoxImage.Error);
                });
            }
        }

        private void LoadFinancialMetrics()
        {
            // Загальна сума премій
            string queryPremiums = @"SELECT COALESCE(SUM(amount), 0) as total_premiums FROM policies WHERE status = 'active'";
            string result = _database.ExecuteScalar(queryPremiums, null);
            _cachedPremiums = decimal.TryParse(result, out var p) ? p : 0;

            // Виплати по претензіях
            string queryClaims = @"SELECT COALESCE(SUM(amount), 0) as total_claims FROM insurance_claims WHERE status = 'approved'";
            result = _database.ExecuteScalar(queryClaims, null);
            _cachedClaimsAmount = decimal.TryParse(result, out var c) ? c : 0;

            _cachedProfit = _cachedPremiums - _cachedClaimsAmount;

            this.Dispatcher.Invoke(() =>
            {
                TotalPremiums.Text = $"₴ {_cachedPremiums:N0}";
                TotalClaimsAmount.Text = $"₴ {_cachedClaimsAmount:N0}";
                NetProfit.Text = $"₴ {_cachedProfit:N0}";

                // Зелений якщо прибуток, червоний якщо збиток
                if (_cachedProfit >= 0)
                    NetProfit.Foreground = new System.Windows.Media.SolidColorBrush((System.Windows.Media.Color)System.Windows.Media.ColorConverter.ConvertFromString("#2ECC71"));
                else
                    NetProfit.Foreground = new System.Windows.Media.SolidColorBrush((System.Windows.Media.Color)System.Windows.Media.ColorConverter.ConvertFromString("#E74C3C"));
            });
        }

        private void LoadPolicyStatistics()
        {
            string query = @"SELECT 
                            COUNT(*) as total_policies,
                            SUM(CASE WHEN status = 'active' THEN 1 ELSE 0 END) as active_policies,
                            SUM(CASE WHEN status = 'expired' THEN 1 ELSE 0 END) as expired_policies,
                            SUM(CASE WHEN status = 'cancelled' THEN 1 ELSE 0 END) as cancelled_policies,
                            SUM(CASE WHEN DATE_FORMAT(created_at, '%Y-%m') = DATE_FORMAT(NOW(), '%Y-%m') THEN 1 ELSE 0 END) as new_this_month
                            FROM policies";

            try
            {
                DataTable dt = _database.ExecuteSelect(query, null);
                if (dt != null && dt.Rows.Count > 0)
                {
                    DataRow row = dt.Rows[0];
                    _cachedTotalPolicies = Helpers.GetInt(row, "total_policies");
                    _cachedActivePolicies = Helpers.GetInt(row, "active_policies");
                    _cachedExpiredPolicies = Helpers.GetInt(row, "expired_policies");
                    _cachedCancelledPolicies = Helpers.GetInt(row, "cancelled_policies");
                    _cachedNewPolicies = Helpers.GetInt(row, "new_this_month");

                    this.Dispatcher.Invoke(() =>
                    {
                        ActivePoliciesCount.Text = _cachedActivePolicies.ToString();
                        TotalPoliciesLabel.Text = $"з {_cachedTotalPolicies} загалом";
                        NewPoliciesCount.Text = _cachedNewPolicies.ToString();
                        ExpiredPoliciesCount.Text = _cachedExpiredPolicies.ToString();
                        CancelledPoliciesCount.Text = _cachedCancelledPolicies.ToString();
                    });
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Помилка при завантаженні статистики полісів: {ex.Message}");
            }
        }

        private void LoadClaimsStatistics()
        {
            string query = @"SELECT 
                            COUNT(*) as total_claims,
                            ROUND(AVG(DATEDIFF(COALESCE(updated_at, created_at), created_at)), 1) as avg_processing_days,
                            CASE WHEN COUNT(*) > 0 
                                THEN ROUND(SUM(CASE WHEN status = 'approved' THEN 1 ELSE 0 END) / COUNT(*) * 100, 1)
                                ELSE 0 
                            END as approval_percentage
                            FROM insurance_claims";

            try
            {
                DataTable dt = _database.ExecuteSelect(query, null);
                if (dt != null && dt.Rows.Count > 0)
                {
                    DataRow row = dt.Rows[0];
                    _cachedTotalClaims = Helpers.GetInt(row, "total_claims");
                    
                    double avgDays = Helpers.GetDouble(row, "avg_processing_days");
                    _cachedAvgDays = avgDays > 0 ? $"{avgDays:F1}" : "—";

                    double approvalPct = Helpers.GetDouble(row, "approval_percentage");
                    _cachedApprovalPct = _cachedTotalClaims > 0 ? $"{approvalPct:F0}" : "—";

                    this.Dispatcher.Invoke(() =>
                    {
                        TotalClaimsCount.Text = _cachedTotalClaims.ToString();
                        AvgProcessingDays.Text = _cachedAvgDays == "—" ? "— днів" : $"{_cachedAvgDays} днів";
                        ApprovalPercentage.Text = _cachedApprovalPct == "—" ? "—%" : $"{_cachedApprovalPct}%";
                    });
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Помилка при завантаженні статистики претензій: {ex.Message}");
            }
        }

        private void ExportCSV()
        {
            try
            {
                var dialog = new Microsoft.Win32.SaveFileDialog
                {
                    FileName = $"ProInsure_Report_{DateTime.Now:yyyyMMdd_HHmmss}",
                    DefaultExt = ".csv",
                    Filter = "CSV файли (*.csv)|*.csv"
                };

                if (dialog.ShowDialog() == true)
                {
                    var sb = new StringBuilder();

                    // Заголовки
                    sb.AppendLine("Категорія;Показник;Значення");
                    sb.AppendLine($"Фінанси;Загальна сума премій;₴ {_cachedPremiums:N0}");
                    sb.AppendLine($"Фінанси;Виплачено по претензіях;₴ {_cachedClaimsAmount:N0}");
                    sb.AppendLine($"Фінанси;Чистий прибуток;₴ {_cachedProfit:N0}");
                    sb.AppendLine($"Поліси;Активні;{_cachedActivePolicies}");
                    sb.AppendLine($"Поліси;Нові (цей місяць);{_cachedNewPolicies}");
                    sb.AppendLine($"Поліси;Завершені;{_cachedExpiredPolicies}");
                    sb.AppendLine($"Поліси;Скасовані;{_cachedCancelledPolicies}");
                    sb.AppendLine($"Поліси;Загалом;{_cachedTotalPolicies}");
                    sb.AppendLine($"Претензії;Загалом;{_cachedTotalClaims}");
                    sb.AppendLine($"Претензії;Середній час обробки;{_cachedAvgDays} днів");
                    sb.AppendLine($"Претензії;Відсоток схвалень;{_cachedApprovalPct}%");

                    // Детальна інформація по полісах
                    if (_database != null)
                    {
                        try
                        {
                            sb.AppendLine();
                            sb.AppendLine("ID полісу;Тип страхування;Сума;Статус;Дата створення");

                            string detailQuery = "SELECT id, insurance_type, amount, status, created_at FROM policies ORDER BY created_at DESC";
                            DataTable dt = _database.ExecuteSelect(detailQuery, null);

                            if (dt != null)
                            {
                                foreach (DataRow row in dt.Rows)
                                {
                                    sb.AppendLine($"{row["id"]};{row["insurance_type"]};{row["amount"]};{row["status"]};{Convert.ToDateTime(row["created_at"]):dd.MM.yyyy}");
                                }
                            }
                        }
                        catch { }
                    }

                    File.WriteAllText(dialog.FileName, sb.ToString(), Encoding.UTF8);
                    MessageBox.Show($"✅ Звіт успішно збережено:\n{dialog.FileName}", "Експорт завершено", MessageBoxButton.OK, MessageBoxImage.Information);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Помилка експорту: {ex.Message}", "Помилка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
    }
}
