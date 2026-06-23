using InsuranceApp.modules;
using System;
using System.Collections.ObjectModel;
using System.Data;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;

namespace InsuranceApp.views.home
{
    public partial class Catalog : UserControl
    {
        private DataBase _database;
        public ObservableCollection<InsuranceTypeModel> Policies { get; set; }

        public Catalog()
        {
            InitializeComponent();
            Policies = new ObservableCollection<InsuranceTypeModel>();
            PoliciesItemsControl.ItemsSource = Policies;

            // Підключаємось до бази даних і завантажуємо поліси
            try
            {
                _database = DataBase.Create();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Помилка підключення до БД: {ex.Message}", "Помилка", MessageBoxButton.OK, MessageBoxImage.Error);
            }

            LoadPoliciesAsync();
        }

        private async void LoadPoliciesAsync()
        {
            await Task.Run(() => LoadPolicies());
        }

        private void LoadPolicies()
        {
            if (_database == null)
                return;

            string query = "SELECT id, name, description, base_price, icon FROM insurance_types WHERE is_active = TRUE";

            try
            {
                DataTable dt = _database.ExecuteSelect(query, null);

                this.Dispatcher.Invoke(() =>
                {
                    Policies.Clear();

                    if (dt != null && dt.Rows.Count > 0)
                    {
                        foreach (DataRow row in dt.Rows)
                        {
                            Policies.Add(new InsuranceTypeModel
                            {
                                Id = Convert.ToInt32(row["id"]),
                                Name = row["name"].ToString(),
                                Description = row["description"].ToString(),
                                BasePrice = Convert.ToDecimal(row["base_price"]),
                                Icon = row["icon"].ToString(),
                                FormattedPrice = $"від ₴ {Convert.ToDecimal(row["base_price"]):N0}"
                            });
                        }
                    }
                });
            }
            catch (Exception ex)
            {
                this.Dispatcher.Invoke(() =>
                {
                    MessageBox.Show($"Помилка завантаження полісів: {ex.Message}", "Помилка", MessageBoxButton.OK, MessageBoxImage.Error);
                });
            }
        }

        private void OrderButton_Click(object sender, RoutedEventArgs e)
        {
            Button button = sender as Button;
            int policyId = Convert.ToInt32(button.Tag);

            var policy = Policies.FirstOrDefault(p => p.Id == policyId);
            if (policy == null)
                return;

            PolicyOrderWindow orderWindow = new PolicyOrderWindow(policy, _database);
            orderWindow.ShowDialog();
        }
    }

    // Модель для відображення типу страхування в каталозі
    public class InsuranceTypeModel
    {
        public int Id { get; set; }
        public string Name { get; set; }
        public string Description { get; set; }
        public decimal BasePrice { get; set; }
        public string Icon { get; set; }
        public string FormattedPrice { get; set; }
    }
}
