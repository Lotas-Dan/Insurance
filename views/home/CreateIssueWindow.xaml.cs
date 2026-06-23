using InsuranceApp.modules;
using System;
using System.Collections.Generic;
using System.Data;
using System.Windows;
using System.Windows.Controls;

namespace InsuranceApp.views.home
{
    public partial class CreateIssueWindow : Window
    {
        private DataBase _database;

        internal CreateIssueWindow(DataTable policiesDt, DataBase database)
        {
            InitializeComponent();
            _database = database;

            foreach (DataRow row in policiesDt.Rows)
            {
                PolicyComboBox.Items.Add(new ComboBoxItem
                {
                    Content = $"POL-{row["id"]:D6} — {row["insurance_type"]}",
                    Tag = row["id"]
                });
            }
            if (PolicyComboBox.Items.Count > 0)
                PolicyComboBox.SelectedIndex = 0;
        }

        private void CancelBtn_Click(object sender, RoutedEventArgs e)
        {
            this.Close();
        }

        private void SubmitBtn_Click(object sender, RoutedEventArgs e)
        {
            string description = DescriptionBox.Text.Trim();
            if (string.IsNullOrEmpty(description))
            {
                MessageBox.Show("Будь ласка, опишіть страховий випадок", "Помилка", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (PolicyComboBox.SelectedItem == null)
            {
                MessageBox.Show("Виберіть поліс", "Помилка", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            int selectedPolicyId = Convert.ToInt32(((ComboBoxItem)PolicyComboBox.SelectedItem).Tag);

            try
            {
                string insertQuery = @"INSERT INTO insurance_claims (user_id, policy_id, description, status, created_at) 
                                      VALUES (@user_id, @policy_id, @description, @status, NOW())";

                var insertParams = new Dictionary<string, object>
                {
                    { "@user_id", UserSession.Instance.Id },
                    { "@policy_id", selectedPolicyId },
                    { "@description", description },
                    { "@status", "pending" }
                };

                int rows = _database.ExecuteNonQuery(insertQuery, insertParams);
                if (rows > 0)
                {
                    MessageBox.Show("✅ Претензію успішно створено!\nВона буде розглянута найближчим часом.", "Успіх", MessageBoxButton.OK, MessageBoxImage.Information);
                    this.DialogResult = true;
                    this.Close();
                }
                else
                {
                    MessageBox.Show("Не вдалося створити претензію. Спробуйте ще раз.", "Помилка", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Помилка при створенні претензії: {ex.Message}", "Помилка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
    }
}
