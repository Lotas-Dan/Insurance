using InsuranceApp.modules;
using InsuranceApp.views.admin;
using InsuranceApp.views.home;
using InsuranceApp.views.login;
using InsuranceApp.views.settings;
using System;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;

namespace InsuranceApp
{
    public partial class MainWindow : Window
    {
        private Catalog _catalogPage;
        private MyPolicies _policiesPage;
        private Issues _issuesPage;

        private AdminClaims _adminClaimsPage;
        private AdminReports _adminReportsPage;
        private AdminUsers _adminUsersPage;

        private Settings _settingsPage;
        private AboutProgram _aboutPage;

        public MainWindow()
        {
            InitializeComponent();
            LinkEvents();
            this.Loaded += MainWindow_Loaded;
        }

        private async void MainWindow_Loaded(object sender, RoutedEventArgs e)
        {
            // При запуску показуємо каталог
            _catalogPage = new Catalog();
            ContentHolder.Content = _catalogPage;

            UpdateUIAfterLogin();
            await CheckDatabaseConnectionAsync();
        }

        void LinkEvents()
        {
            // Навігація — основне меню
            Catalog_Button.Click += (s, e) =>
            {
                if (_catalogPage == null) _catalogPage = new Catalog();
                ContentHolder.Content = _catalogPage;
            };
            MyPolicies_Button.Click += (s, e) =>
            {
                _policiesPage = new MyPolicies(); 
                ContentHolder.Content = _policiesPage;
            };
            Issue_Button.Click += (s, e) =>
            {
                _issuesPage = new Issues(); 
                ContentHolder.Content = _issuesPage;
            };

            // Навігація — адмін панель
            Admin_Button1.Click += (s, e) =>
            {
                _adminClaimsPage = new AdminClaims();
                ContentHolder.Content = _adminClaimsPage;
            };
            Admin_Button2.Click += (s, e) =>
            {
                _adminUsersPage = new AdminUsers();
                ContentHolder.Content = _adminUsersPage;
            };
            Admin_Button3.Click += (s, e) =>
            {
                _adminReportsPage = new AdminReports();
                ContentHolder.Content = _adminReportsPage;
            };

            // Навігація — налаштування
            Settings_Button.Click += (s, e) =>
            {
                _settingsPage = new Settings();
                ContentHolder.Content = _settingsPage;
            };
            AboutProgram_Button.Click += (s, e) =>
            {
                if (_aboutPage == null) _aboutPage = new AboutProgram();
                ContentHolder.Content = _aboutPage;
            };

            // Кнопки заголовка
            HeaderMinimize_Button.Click += (s, e) => { this.WindowState = WindowState.Minimized; };
            HeaderClose_Button.Click += (s, e) => { Application.Current.Shutdown(); };

            Login_Button.Click += Login_Button_Click;
        }

        private void Login_Button_Click(object sender, RoutedEventArgs e)
        {
            if (UserSession.Instance.IsAuthorized())
            {
                // Якщо вже авторизований — питаємо чи хоче вийти
                var result = MessageBox.Show(
                    $"Ви увійшли як: {UserSession.Instance.Name}\n\nБажаєте вийти з системи?",
                    "Авторизація",
                    MessageBoxButton.YesNo,
                    MessageBoxImage.Question);

                if (result == MessageBoxResult.Yes)
                {
                    UserSession.Instance.Clear();
                    UpdateUIAfterLogin();

                    _catalogPage = new Catalog();
                    ContentHolder.Content = _catalogPage;
                }
            }
            else
            {
                // Відкриваємо вікно входу
                LoginWindow loginWindow = new LoginWindow();
                if (loginWindow.ShowDialog() == true)
                {
                    UpdateUIAfterLogin();

                    _catalogPage = new Catalog();
                    ContentHolder.Content = _catalogPage;
                }
            }
        }

        // Оновлює інтерфейс після входу/виходу
        public void UpdateUIAfterLogin()
        {
            if (UserSession.Instance.IsAuthorized())
            {
                UserName.Text = UserSession.Instance.Name;
                Login_Button.Content = "🚪 Вихід";
                Login_Button.Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#E74C3C"));
            }
            else
            {
                UserName.Text = "Гість";
                Login_Button.Content = "🔑 Авторизація";
                Login_Button.Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#58A6FF"));
            }

            // Показуємо/ховаємо адмін-секцію
            AdminSection.Visibility = UserSession.Instance.IsAdmin()
                ? Visibility.Visible
                : Visibility.Collapsed;
        }

        // Перевіряє підключення до бази даних
        private async Task CheckDatabaseConnectionAsync()
        {
            try
            {
                await Task.Run(() =>
                {
                    var db = DataBase.Create();
                    db.ExecuteScalar("SELECT 1");

                    this.Dispatcher.Invoke(() =>
                    {
                        ConnectionStatus.Content = "🟢 Підключено";
                        ConnectionStatus.Foreground = new SolidColorBrush(Colors.LimeGreen);
                    });
                });
            }
            catch
            {
                this.Dispatcher.Invoke(() =>
                {
                    ConnectionStatus.Content = "🔴 Немає з'єднання";
                    ConnectionStatus.Foreground = new SolidColorBrush(Colors.Red);
                });
            }
        }

        private void TitleBar_MouseDown(object sender, MouseButtonEventArgs e)
        {
            if (e.ChangedButton == MouseButton.Left)
            {
                this.DragMove();
            }
        }
    }
}
