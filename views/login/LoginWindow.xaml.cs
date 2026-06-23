using InsuranceApp.modules;
using System;
using System.Collections.Generic;
using System.Data;
using System.Windows;
using System.Windows.Input;

namespace InsuranceApp.views.login
{
    public partial class LoginWindow : Window
    {
        private DataBase _database;
        private int _loginAttempts = 0;
        private const int MaxLoginAttempts = 5;

        public LoginWindow()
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
            LoadRememberedCredentials();
        }

        // Завантажуємо збережені дані для входу
        private void LoadRememberedCredentials()
        {
            try
            {
                var remEmail = Properties.Settings.Default["RememberedEmail"]?.ToString();
                var remPassword = Properties.Settings.Default["RememberedPassword"]?.ToString();

                if (!string.IsNullOrEmpty(remEmail))
                {
                    Login_Input.Text = remEmail;
                    Password_Input.Password = remPassword ?? "";
                    RememberMe_Check.IsChecked = true;
                }
            }
            catch { }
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

            Login_Button.Click += (s, e) => TryAuthorize();
            GoToRegister_Link.Click += (s, e) => OpenRegisterWindow();
            ForgotPassword_Link.Click += (s, e) => ShowForgotPasswordDialog();
            ContinueGuest_Button.Click += (s, e) => ContinueAsGuest();

            // Enter для входу
            Login_Input.KeyDown += (s, e) =>
            {
                if (e.Key == Key.Return)
                    TryAuthorize();
            };

            Password_Input.KeyDown += (s, e) =>
            {
                if (e.Key == Key.Return)
                    TryAuthorize();
            };
        }

        private void TryAuthorize()
        {
            // Перевіряємо кількість спроб
            if (_loginAttempts >= MaxLoginAttempts)
            {
                MessageBox.Show("Ви перевищили кількість спроб входу. Спробуйте пізніше.", "Доступ заблокований",
                                MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            string email = Login_Input.Text.Trim();
            string password = Password_Input.Password.Trim();

            // Перевіряємо заповненість полів
            if (string.IsNullOrEmpty(email) || string.IsNullOrEmpty(password))
            {
                MessageBox.Show("Будь ласка, заповніть усі поля!", "Перевірка даних", MessageBoxButton.OK, MessageBoxImage.Warning);
                Password_Input.Clear();
                return;
            }

            if (!Helpers.IsValidEmail(email))
            {
                MessageBox.Show("Введіть коректну адресу електронної пошти", "Помилка валідації", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (password.Length < 3)
            {
                MessageBox.Show("Пароль повинен містити не менше 3 символів", "Помилка валідації", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            try
            {
                // Шукаємо користувача в базі
                string query = @"SELECT id, name, email, role, status FROM users 
                               WHERE email = @email AND password = @password";

                var parameters = new Dictionary<string, object>
                {
                    { "@email", email },
                    { "@password", password }
                };

                DataTable dt = _database.ExecuteSelect(query, parameters);

                if (dt != null && dt.Rows.Count > 0)
                {
                    DataRow userRow = dt.Rows[0];

                    // Перевіряємо чи акаунт активний
                    string status = userRow["status"].ToString();
                    if (status != "active")
                    {
                        MessageBox.Show("Ваш акаунт заблокований. Звяжіться зі службою підтримки.", "Акаунт неактивний",
                                        MessageBoxButton.OK, MessageBoxImage.Warning);
                        return;
                    }

                    // Зберігаємо дані в сесію
                    UserSession.Instance.Id = Convert.ToInt32(userRow["id"]);
                    UserSession.Instance.Name = userRow["name"].ToString();
                    UserSession.Instance.Email = userRow["email"].ToString();
                    UserSession.Instance.Role = userRow["role"].ToString();
                    UserSession.Instance.Status = status;

                    // Запам'ятовуємо дані якщо потрібно
                    if (RememberMe_Check.IsChecked == true)
                    {
                        try
                        {
                            Properties.Settings.Default["RememberedEmail"] = email;
                            Properties.Settings.Default["RememberedPassword"] = password;
                            Properties.Settings.Default.Save();
                        }
                        catch { }
                    }

                    LogActivity("LOGIN", $"Користувач {email} успішно увійшов у систему");

                    // Оновлюємо головне вікно
                    foreach (Window window in Application.Current.Windows)
                    {
                        if (window is MainWindow mainWindow)
                        {
                            mainWindow.UpdateUIAfterLogin();
                            
                            if (mainWindow.ContentHolder.Content is home.Catalog)
                            {
                                mainWindow.ContentHolder.Content = new home.Catalog();
                            }
                            break;
                        }
                    }

                    try { this.DialogResult = true; } catch { }
                    this.Close();
                }
                else
                {
                    _loginAttempts++;
                    MessageBox.Show($"Невірна адреса електронної пошти або пароль! (Спроб: {_loginAttempts}/{MaxLoginAttempts})",
                                    "Помилка авторизації", MessageBoxButton.OK, MessageBoxImage.Error);
                    Password_Input.Clear();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Помилка при авторизації: {ex.Message}", "Критична помилка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void ContinueAsGuest()
        {
            UserSession.Instance.Id = 0;
            UserSession.Instance.Name = "Гість";
            UserSession.Instance.Email = "";
            UserSession.Instance.Role = "guest";

            foreach (Window window in Application.Current.Windows)
            {
                if (window is MainWindow mainWindow)
                {
                    mainWindow.UpdateUIAfterLogin();
                    break;
                }
            }

            try { this.DialogResult = true; } catch { }
            this.Close();
        }

        private void OpenRegisterWindow()
        {
            RegisterWindow registerWindow = new RegisterWindow();
            registerWindow.Show();
            this.Close();
        }

        private void ShowForgotPasswordDialog()
        {
            MessageBox.Show("Функція відновлення пароля буде доступна пізніше.\nЗвяжіться зі службою підтримки по електронній пошті: support@insurance.com",
                            "Відновлення пароля", MessageBoxButton.OK, MessageBoxImage.Information);
        }

        // Записує дію в лог
        private void LogActivity(string action, string description)
        {
            if (_database == null)
                return;

            try
            {
                string query = @"INSERT INTO activity_logs (user_id, action, description, ip_address) 
                               VALUES (@user_id, @action, @description, @ip)";

                var parameters = new Dictionary<string, object>
                {
                    { "@user_id", UserSession.Instance.Id },
                    { "@action", action },
                    { "@description", description },
                    { "@ip", Helpers.GetClientIp() }
                };

                _database.ExecuteNonQuery(query, parameters);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Помилка логування: {ex.Message}");
            }
        }
    }
}