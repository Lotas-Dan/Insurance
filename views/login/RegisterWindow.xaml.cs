using InsuranceApp.modules;
using System;
using System.Collections.Generic;
using System.Data;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Input;

namespace InsuranceApp.views.login
{
    public partial class RegisterWindow : Window
    {
        private DataBase _database;

        public RegisterWindow()
        {
            InitializeComponent();
            
            // Підключаємось до бази
            try
            {
                _database = DataBase.Create();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Помилка підключення до БД: {ex.Message}", "Критична помилка", MessageBoxButton.OK, MessageBoxImage.Error);
            }

            SetupEventHandlers();
        }

        private void SetupEventHandlers()
        {
            // Перетягування вікна
            Header_Panel.MouseLeftButtonDown += (s, e) =>
            {
                if (e.LeftButton == MouseButtonState.Pressed)
                    DragMove();
            };

            Close_Btn.Click += (s, e) => this.Close();
            Register_Button.Click += (s, e) => TryRegister();
            BackToLogin_Link.Click += (s, e) => OpenLoginWindow();
            Terms_Link.Click += (s, e) => ShowTermsOfService();
            Privacy_Link.Click += (s, e) => ShowPrivacyPolicy();

            ConfirmPassword_Input.KeyDown += (s, e) =>
            {
                if (e.Key == Key.Return)
                    TryRegister();
            };
        }

        private void TryRegister()
        {
            string name = Name_Input.Text.Trim();
            string email = Email_Input.Text.Trim();
            string password = Password_Input.Password.Trim();
            string confirmPassword = ConfirmPassword_Input.Password.Trim();

            // Базові перевірки
            if (string.IsNullOrEmpty(name) || string.IsNullOrEmpty(email) ||
                string.IsNullOrEmpty(password) || string.IsNullOrEmpty(confirmPassword))
            {
                MessageBox.Show("Будь ласка, заповніть усі поля!", "Перевірка даних", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (name.Length < 5)
            {
                MessageBox.Show("Введіть повне ім'я (мінімум 5 символів)", "Помилка валідації", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (!Helpers.IsValidEmail(email))
            {
                MessageBox.Show("Введіть коректну адресу електронної пошти (наприклад: user@example.com)",
                                "Помилка валідації", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (password.Length < 6)
            {
                MessageBox.Show("Пароль повинен містити мінімум 6 символів", "Помилка валідації", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (!Regex.IsMatch(password, @"[a-zA-Z]") || !Regex.IsMatch(password, @"[0-9]"))
            {
                MessageBox.Show("Пароль повинен містити букви та цифри", "Помилка валідації", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (password != confirmPassword)
            {
                MessageBox.Show("Паролі не збігаються! Будь ласка, перевірте введені паролі.", "Помилка", MessageBoxButton.OK, MessageBoxImage.Error);
                ConfirmPassword_Input.Clear();
                return;
            }

            if (Terms_Check.IsChecked != true)
            {
                MessageBox.Show("Ви повинні погодитися з умовами використання", "Необхідна згода", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (_database == null)
            {
                MessageBox.Show("Помилка підключення до бази даних", "Помилка", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            try
            {
                // Перевіряємо чи email вже використовується
                string checkQuery = "SELECT COUNT(*) FROM users WHERE email = @email";
                var checkParams = new Dictionary<string, object> { { "@email", email } };

                string result = _database.ExecuteScalar(checkQuery, checkParams);
                int userExists = string.IsNullOrEmpty(result) ? 0 : Convert.ToInt32(result);

                if (userExists > 0)
                {
                    MessageBox.Show("Користувач з такою електронною поштою вже зареєстрований!\nСпробуйте увійти в систему або використовуйте іншу адресу електронної пошти.",
                                    "Електронна пошта зайнята", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                // Створюємо акаунт
                string insertQuery = @"INSERT INTO users (name, email, password, role, status, created_at) 
                                      VALUES (@name, @email, @password, @role, @status, NOW())";

                var insertParams = new Dictionary<string, object>
                {
                    { "@name", name },
                    { "@email", email },
                    { "@password", password },
                    { "@role", "client" },
                    { "@status", "active" }
                };

                int rowsAffected = _database.ExecuteNonQuery(insertQuery, insertParams);

                if (rowsAffected > 0)
                {
                    LogRegistration(email);

                    // Отримуємо ID нового користувача
                    string getIdQuery = "SELECT id FROM users WHERE email = @email";
                    var idParams = new Dictionary<string, object> { { "@email", email } };
                    string idResult = _database.ExecuteScalar(getIdQuery, idParams);
                    int userId = string.IsNullOrEmpty(idResult) ? 0 : Convert.ToInt32(idResult);

                    // Авторизуємо користувача
                    UserSession.Instance.Id = userId;
                    UserSession.Instance.Name = name;
                    UserSession.Instance.Email = email;
                    UserSession.Instance.Role = "client";
                    UserSession.Instance.Status = "active";

                    MessageBox.Show($"✅ Реєстрація успішно завершена!\n\nПривіт, {name}!", "Успіх", MessageBoxButton.OK, MessageBoxImage.Information);
                    
                    foreach (Window window in Application.Current.Windows)
                    {
                        if (window is MainWindow mainWindow)
                        {
                            mainWindow.UpdateUIAfterLogin();
                            break;
                        }
                    }
                    this.Close();
                }
                else
                {
                    MessageBox.Show("Не вдалося створити акаунт. Будь ласка, спробуйте пізніше.", "Помилка", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Помилка при реєстрації: {ex.Message}", "Критична помилка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void LogRegistration(string email)
        {
            if (_database == null)
                return;

            try
            {
                string query = "SELECT id FROM users WHERE email = @email";
                var parameters = new Dictionary<string, object> { { "@email", email } };

                DataTable dt = _database.ExecuteSelect(query, parameters);
                if (dt != null && dt.Rows.Count > 0)
                {
                    int userId = Convert.ToInt32(dt.Rows[0]["id"]);

                    string logQuery = @"INSERT INTO activity_logs (user_id, action, description, ip_address) 
                                       VALUES (@user_id, @action, @description, @ip)";

                    var logParams = new Dictionary<string, object>
                    {
                        { "@user_id", userId },
                        { "@action", "REGISTRATION" },
                        { "@description", $"Новий користувач зареєстрований: {email}" },
                        { "@ip", Helpers.GetClientIp() }
                    };

                    _database.ExecuteNonQuery(logQuery, logParams);

                    string notifQuery = @"INSERT INTO notifications (user_id, title, message, type, is_read) 
                                         VALUES (@user_id, @title, @message, @type, @is_read)";

                    var notifParams = new Dictionary<string, object>
                    {
                        { "@user_id", userId },
                        { "@title", "Ласкаво просимо!" },
                        { "@message", "Ваш акаунт успішно створено. Ласкаво просимо до Insurance System!" },
                        { "@type", "success" },
                        { "@is_read", false }
                    };

                    _database.ExecuteNonQuery(notifQuery, notifParams);
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Помилка логування реєстрації: {ex.Message}");
            }
        }

        private void OpenLoginWindow()
        {
            LoginWindow loginWindow = new LoginWindow();
            loginWindow.Show();
            this.Close();
        }

        private void ShowTermsOfService()
        {
            MessageBox.Show(
                "УМОВИ ВИКОРИСТАННЯ\n\n" +
                "1. Користувач зобов'язаний надавати точну інформацію\n" +
                "2. Користувач несе відповідальність за збереження пароля\n" +
                "3. Заборонено використання сервісу в незаконних цілях",
                "Умови використання", MessageBoxButton.OK, MessageBoxImage.Information);
        }

        private void ShowPrivacyPolicy()
        {
            MessageBox.Show(
                "ПОЛІТИКА КОНФІДЕНЦІЙНОСТІ\n\n" +
                "1. Ми захищаємо ваші персональні дані\n" +
                "2. Дані не передаються третім особам без згоди\n" +
                "3. Використовується шифрування SSL для захисту",
                "Політика конфіденційності", MessageBoxButton.OK, MessageBoxImage.Information);
        }
    }
}

