using InsuranceApp.modules;
using System;
using System.Collections.Generic;
using System.Windows;

namespace InsuranceApp.views.home
{
    public partial class PolicyOrderWindow : Window
    {
        private InsuranceTypeModel _policy;
        private DataBase _database;
        private decimal _totalPrice;

        internal PolicyOrderWindow(InsuranceTypeModel policy, DataBase database)
        {
            InitializeComponent();
            _policy = policy;
            _database = database;
            LoadPolicyData();
            SetupEventHandlers();
        }

        private void LoadPolicyData()
        {
            PolicyTitle.Text = $"Оформлення - {_policy.Name}";
            PolicyIcon.Text = _policy.Icon;
            PolicyName.Text = _policy.Name;
            PolicyDescription.Text = _policy.Description;
            PolicyPrice.Text = $"Базова ціна: {_policy.BasePrice} ₴";
            PolicySubtitle.Text = _policy.Name;

            if (UserSession.Instance.IsAuthorized())
            {
                FullName_Input.Text = UserSession.Instance.Name;
                Email_Input.Text = UserSession.Instance.Email;
            }

            CalculateTotal();
        }

        private void SetupEventHandlers()
        {
            Close_Btn.Click += (s, e) => this.Close();
            Cancel_Button.Click += (s, e) => this.Close();
            Submit_Button.Click += (s, e) => SubmitPolicy();

            ExtendedCoverage_Check.Checked += (s, e) => CalculateTotal();
            ExtendedCoverage_Check.Unchecked += (s, e) => CalculateTotal();
            FastInvestigation_Check.Checked += (s, e) => CalculateTotal();
            FastInvestigation_Check.Unchecked += (s, e) => CalculateTotal();
        }

        private void CalculateTotal()
        {
            _totalPrice = _policy.BasePrice;

            if (ExtendedCoverage_Check.IsChecked == true)
            {
                _totalPrice += _policy.BasePrice * 0.10m;
            }

            if (FastInvestigation_Check.IsChecked == true)
            {
                _totalPrice += _policy.BasePrice * 0.05m;
            }

            TotalPrice.Text = $"₴ {_totalPrice:N0}";
            MonthlyPrice.Text = $"на місяць: {(_totalPrice / 12):N0}₴";
        }

        private void SubmitPolicy()
        {
            string fullName = FullName_Input.Text.Trim();
            string email = Email_Input.Text.Trim();
            string phone = Phone_Input.Text.Trim();
            string extraData = ExtraData_Input.Text.Trim();

            if (string.IsNullOrEmpty(fullName) || string.IsNullOrEmpty(email) || string.IsNullOrEmpty(phone) || string.IsNullOrEmpty(extraData))
            {
                MessageBox.Show("Будь ласка, заповніть всі обов'язкові поля!", "Помилка", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (!Helpers.IsValidEmail(email))
            {
                MessageBox.Show("Введіть коректну адресу електронної пошти", "Помилка", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (!IsValidPhone(phone))
            {
                MessageBox.Show("Введіть коректний номер телефону", "Помилка", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (Terms_Check.IsChecked != true)
            {
                MessageBox.Show("Ви повинні погодитися з умовами полісу", "Помилка", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            try
            {
                if (_database == null)
                {
                    MessageBox.Show("Помилка підключення до БД", "Помилка", MessageBoxButton.OK, MessageBoxImage.Error);
                    return;
                }

                int userId = UserSession.Instance.IsAuthorized() ? UserSession.Instance.Id : CreateGuestUser(fullName, email);

                if (userId <= 0)
                {
                    MessageBox.Show("Помилка при створенні даних користувача", "Помилка", MessageBoxButton.OK, MessageBoxImage.Error);
                    return;
                }

                string fullInsuranceType = $"{_policy.Name} ({extraData})";
                string query = @"INSERT INTO policies (user_id, insurance_type, amount, status, created_at) 
                               VALUES (@user_id, @insurance_type, @amount, @status, NOW());
                               SELECT LAST_INSERT_ID();";

                var parameters = new Dictionary<string, object>
                {
                    { "@user_id", userId },
                    { "@insurance_type", fullInsuranceType },
                    { "@amount", _totalPrice },
                    { "@status", "active" }
                };

                string idResult = _database.ExecuteScalar(query, parameters);
                int policyId = string.IsNullOrEmpty(idResult) ? 0 : Convert.ToInt32(idResult);

                if (policyId > 0)
                {
                    string paymentQuery = @"INSERT INTO payments (user_id, policy_id, amount, due_date, status, payment_method) 
                                           VALUES (@user_id, @policy_id, @amount, DATE_ADD(NOW(), INTERVAL 30 DAY), @status, @method)";

                    var paymentParams = new Dictionary<string, object>
                    {
                        { "@user_id", userId },
                        { "@policy_id", policyId },
                        { "@amount", _totalPrice },
                        { "@status", "pending" },
                        { "@method", "online" }
                    };

                    _database.ExecuteNonQuery(paymentQuery, paymentParams);

                    ShowSuccessWindow(userId, fullName, email, phone);
                }
                else
                {
                    MessageBox.Show("Помилка при оформленні полісу. Спробуйте ще раз.", "Помилка", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Помилка при оформленні: {ex.Message}", "Помилка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private int CreateGuestUser(string name, string email)
        {
            try
            {
                string checkQuery = "SELECT id FROM users WHERE email = @email";
                var checkParams = new Dictionary<string, object> { { "@email", email } };
                var result = _database.ExecuteScalar(checkQuery, checkParams);

                if (!string.IsNullOrEmpty(result))
                {
                    return Convert.ToInt32(result);
                }

                string insertQuery = @"INSERT INTO users (name, email, password, role, status, created_at) 
                                      VALUES (@name, @email, @password, @role, @status, NOW())";

                var insertParams = new Dictionary<string, object>
                {
                    { "@name", name },
                    { "@email", email },
                    { "@password", Guid.NewGuid().ToString().Substring(0, 8) },
                    { "@role", "guest" },
                    { "@status", "active" }
                };

                _database.ExecuteNonQuery(insertQuery, insertParams);

                string getIdQuery = "SELECT id FROM users WHERE email = @email";
                var idParams = new Dictionary<string, object> { { "@email", email } };
                string idResult = _database.ExecuteScalar(getIdQuery, idParams);

                return string.IsNullOrEmpty(idResult) ? 0 : Convert.ToInt32(idResult);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Помилка створення гостьового користувача: {ex.Message}");
                return 0;
            }
        }

        private void ShowSuccessWindow(int userId, string name, string email, string phone)
        {
            string message = $"✅ Поліс успішно оформлено!\n\n" +
                           $"📋 Тип: {_policy.Name}\n" +
                           $"💰 Сума: ₴ {_totalPrice:N0}\n" +
                           $"👤 Ім'я: {name}\n" +
                           $"📧 Пошта: {email}\n" +
                           $"📱 Телефон: {phone}\n\n" +
                           $"Квитанція буде надіслана на вашу електронну пошту.\n" +
                           $"Термін дії полісу: 1 рік";

            MessageBox.Show(message, "Успішне оформлення полісу", MessageBoxButton.OK, MessageBoxImage.Information);
            this.Close();
        }

        private bool IsValidPhone(string phone)
        {
            string digitsOnly = System.Text.RegularExpressions.Regex.Replace(phone, "[^0-9]", "");
            return digitsOnly.Length >= 10;
        }
    }
}

