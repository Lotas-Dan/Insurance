using InsuranceApp.modules;
using System.Windows;
using System.Windows.Controls;

namespace InsuranceApp.views.settings
{
    public partial class Settings : UserControl
    {
        public Settings()
        {
            InitializeComponent();
            LoadProfileData();

            // Кнопка очистки кешу
            ClearCache_Button.Click += (s, e) =>
            {
                MessageBox.Show("Кеш програми очищено.", "Успіх", MessageBoxButton.OK, MessageBoxImage.Information);
            };

            // Кнопка виходу
            Logout_Button.Click += (s, e) =>
            {
                if (UserSession.Instance.IsAuthorized())
                {
                    var result = MessageBox.Show("Ви впевнені, що хочете вийти?", "Підтвердження", MessageBoxButton.YesNo, MessageBoxImage.Question);
                    if (result == MessageBoxResult.Yes)
                    {
                        UserSession.Instance.Clear();
                        MessageBox.Show("Ви успішно вийшли з системи.", "Успіх", MessageBoxButton.OK, MessageBoxImage.Information);

                        LoadProfileData();

                        var mainWindow = Application.Current.MainWindow as MainWindow;
                        mainWindow?.UpdateUIAfterLogin();
                    }
                }
                else
                {
                    MessageBox.Show("Ви не авторизовані.", "Інформація", MessageBoxButton.OK, MessageBoxImage.Information);
                }
            };

            // 2FA (ще не реалізовано)
            Enable2FA_Button.Click += (s, e) =>
            {
                MessageBox.Show("Функція двофакторної аутентифікації буде доступна в наступній версії.", "Інформація", MessageBoxButton.OK, MessageBoxImage.Information);
            };

            // Запам'ятати логін
            RememberCredentials_Check.Checked += (s, e) =>
            {
                if (UserSession.Instance.IsAuthorized())
                {
                    try
                    {
                        Properties.Settings.Default.RememberedEmail = UserSession.Instance.Email;
                        Properties.Settings.Default.Save();
                        MessageBox.Show("Облікові дані будуть запам'ятані на цьому пристрої.", "Інформація", MessageBoxButton.OK, MessageBoxImage.Information);
                    }
                    catch { }
                }
                else
                {
                    MessageBox.Show("Спочатку авторизуйтесь.", "Інформація", MessageBoxButton.OK, MessageBoxImage.Information);
                    RememberCredentials_Check.IsChecked = false;
                }
            };

            RememberCredentials_Check.Unchecked += (s, e) =>
            {
                try
                {
                    Properties.Settings.Default.RememberedEmail = "";
                    Properties.Settings.Default.RememberedPassword = "";
                    Properties.Settings.Default.Save();
                    MessageBox.Show("Запам'ятовані облікові дані видалено.", "Інформація", MessageBoxButton.OK, MessageBoxImage.Information);
                }
                catch { }
            };
        }

        // Завантажує дані профілю
        private void LoadProfileData()
        {
            if (UserSession.Instance.IsAuthorized())
            {
                ProfileNameText.Text = UserSession.Instance.Name ?? "Не визначено";
                ProfileEmailText.Text = UserSession.Instance.Email ?? "Не визначено";
            }
            else
            {
                ProfileNameText.Text = "Гість (без авторизації)";
                ProfileEmailText.Text = "Увійдіть, щоб бачити свої дані";
            }
        }
    }
}
