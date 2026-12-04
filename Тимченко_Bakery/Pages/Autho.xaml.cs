using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using HashPasswordLib;
using Тимченко_Bakery.Models;

namespace Тимченко_Bakery.Pages
{
    public partial class Autho : Page
    {
        private int _failedAttempts = 0;
        private string _currentCaptcha = "";

        // ВАЖНО: Если твоя модель называется BakeryDBEntities0, замени имя здесь!
        private BakeryDBEntities _db = new BakeryDBEntities();

        private DispatcherTimer _lockoutTimer = new DispatcherTimer();
        private int _secondsRemaining = 0;

        public Autho()
        {
            InitializeComponent();

            // Настройка таймера блокировки
            _lockoutTimer.Interval = TimeSpan.FromSeconds(1);
            _lockoutTimer.Tick += LockoutTimer_Tick;

            // Инициализация UI
            HideCaptcha();
            tblLockoutTimer.Visibility = Visibility.Collapsed;
        }

        private void btnEnter_Click(object sender, RoutedEventArgs e)
        {
            if (!IsWorkingHours())
            {
                LogAttempt(tbLogin.Text.Trim(), false, "Попытка входа в нерабочее время");
                MessageBox.Show("Доступ запрещен.\nРабочее время системы: с 10:00 до 19:00.",
                                "Ограничение доступа", MessageBoxButton.OK, MessageBoxImage.Stop);
                ClearFields();
                return;
            }

            string login = tbLogin.Text.Trim();
            string password = tbPassword.Password;

            if (string.IsNullOrEmpty(login) || string.IsNullOrEmpty(password))
            {
                MessageBox.Show("Заполните все поля!", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            // Проверка капчи, если она активна (после 1-й ошибки)
            if (_failedAttempts >= 1 && tbCaptchaInput.Text.Trim() != _currentCaptcha)
            {
                MessageBox.Show("Неверный код капчи!", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                ClearFields();
                GenerateCaptcha();
                return;
            }

            // Хеширование и поиск пользователя
            string hashedPassword = Hash.GetHash(password);
            var user = _db.Users.FirstOrDefault(u => u.Login == login && u.PasswordHash == hashedPassword);

            // АУДИТ: Записываем попытку в LoginHistory
            LogAttempt(login, user != null, user != null ? null : "Неверный пароль");

            if (user != null)
            {
                // УСПЕХ
                _failedAttempts = 0;
                ResetUI();
                NavigationService.Navigate(new Client(user));
            }
            else
            {
                // ОШИБКА
                _failedAttempts++;
                ClearFields();

                if (_failedAttempts >= 3)
                {
                    StartLockout(); // Блокировка на 30 сек после 3-й ошибки
                }
                else
                {
                    // Показываем капчу и предупреждение после 1-й и 2-й ошибки
                    GenerateCaptcha();
                    ShowCaptcha();
                    MessageBox.Show($"Неверный логин или пароль! Осталось попыток: {3 - _failedAttempts}",
                                    "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                }
            }
        }

        // --- МЕТОДЫ АУДИТА И БЛОКИРОВКИ ---

        private void LogAttempt(string login, bool isSuccess, string failReason)
        {
            try
            {
                var logEntry = new LoginHistory
                {
                    UserLogin = login,
                    AttemptTime = DateTime.Now,
                    IsSuccess = isSuccess,
                    FailReason = failReason
                };
                _db.LoginHistory.Add(logEntry); // Проверь имя DbSet в модели (обычно множественное число)
                _db.SaveChanges();
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Ошибка аудита: {ex.Message}");
            }
        }
        private bool IsWorkingHours()
        {
            TimeSpan now = DateTime.Now.TimeOfDay;
            TimeSpan startWork = new TimeSpan(10, 0, 0);
            TimeSpan endWork = new TimeSpan(19, 0, 0); // До 19:00 включительно

            return now >= startWork && now <= endWork;
        }

        private void StartLockout()
        {
            _secondsRemaining = 30;
            UpdateLockoutUI();

            // Блокируем элементы интерфейса
            tbLogin.IsEnabled = false;
            tbPassword.IsEnabled = false;
            tbPasswordVisible.IsEnabled = false; // Блокируем и видимое поле пароля
            btnEnter.IsEnabled = false;
            chkShowPassword.IsEnabled = false;
            if (tblCaptchaText != null) tblCaptchaText.IsEnabled = false;
            if (tbCaptchaInput != null) tbCaptchaInput.IsEnabled = false;

            _lockoutTimer.Start();
        }

        private void LockoutTimer_Tick(object sender, EventArgs e)
        {
            _secondsRemaining--;
            UpdateLockoutUI();

            if (_secondsRemaining <= 0)
            {
                StopLockout();
            }
        }

        private void StopLockout()
        {
            _lockoutTimer.Stop();
            ResetUI();
            _failedAttempts = 0; // Сброс счетчика после полной блокировки
            MessageBox.Show("Блокировка снята. Попробуйте войти снова.", "Информация", MessageBoxButton.OK, MessageBoxImage.Information);
        }

        private void UpdateLockoutUI()
        {
            tblLockoutTimer.Text = $"Превышено число попыток. Повторный ввод доступен через: {_secondsRemaining} сек.";
            tblLockoutTimer.Visibility = Visibility.Visible;
        }

        // --- ВСПОМОГАТЕЛЬНЫЕ МЕТОДЫ ---

        private void ClearFields()
        {
            tbLogin.Clear();
            tbPassword.Clear();
            if (tbPasswordVisible != null) tbPasswordVisible.Clear();
            if (tbCaptchaInput != null) tbCaptchaInput.Clear();
        }

        private void GenerateCaptcha()
        {
            Random rand = new Random();
            const string chars = "ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789";
            _currentCaptcha = new string(Enumerable.Repeat(chars, 6)
                .Select(s => s[rand.Next(s.Length)]).ToArray());

            if (tblCaptchaText != null)
            {
                tblCaptchaText.Text = _currentCaptcha;
                tblCaptchaText.Visibility = Visibility.Visible;
            }
            if (tbCaptchaInput != null) tbCaptchaInput.Visibility = Visibility.Visible;
        }

        private void ShowCaptcha()
        {
            if (tblCaptchaText != null) tblCaptchaText.Visibility = Visibility.Visible;
            if (tbCaptchaInput != null) tbCaptchaInput.Visibility = Visibility.Visible;
        }

        private void HideCaptcha()
        {
            if (tblCaptchaText != null) tblCaptchaText.Visibility = Visibility.Collapsed;
            if (tbCaptchaInput != null) tbCaptchaInput.Visibility = Visibility.Collapsed;
        }

        private void ResetUI()
        {
            tblLockoutTimer.Visibility = Visibility.Collapsed;
            HideCaptcha();

            tbLogin.IsEnabled = true;
            tbPassword.IsEnabled = true;
            if (tbPasswordVisible != null) tbPasswordVisible.IsEnabled = true;
            btnEnter.IsEnabled = true;
            chkShowPassword.IsEnabled = true;
            if (tblCaptchaText != null) tblCaptchaText.IsEnabled = true;
            if (tbCaptchaInput != null) tbCaptchaInput.IsEnabled = true;

            ClearFields();
        }

        // --- ЛОГИКА "ПОКАЗАТЬ ПАРОЛЬ" (ИСПРАВЛЕНО) ---

        private void chkShowPassword_Checked(object sender, RoutedEventArgs e)
        {
            // Переносим пароль из скрытого поля в видимое
            if (tbPasswordVisible != null)
            {
                tbPasswordVisible.Text = tbPassword.Password;

                // Скрываем PasswordBox, показываем TextBox
                tbPassword.Visibility = Visibility.Collapsed;
                tbPasswordVisible.Visibility = Visibility.Visible;
            }
        }

        private void chkShowPassword_Unchecked(object sender, RoutedEventArgs e)
        {
            // Возвращаем пароль обратно в скрытое поле
            if (tbPasswordVisible != null)
            {
                tbPassword.Password = tbPasswordVisible.Text;

                // Скрываем TextBox, показываем PasswordBox
                tbPasswordVisible.Visibility = Visibility.Collapsed;
                tbPassword.Visibility = Visibility.Visible;
            }
        }

        private void btnEnterGuest_Click(object sender, RoutedEventArgs e)
        {
            if (!IsWorkingHours())
            {
                LogAttempt("Гость", false, "Попытка гостевого входа в нерабочее время");
                MessageBox.Show("Доступ запрещен.\nРабочее время системы: с 10:00 до 19:00.",
                                "Ограничение доступа", MessageBoxButton.OK, MessageBoxImage.Stop);
                return;
            }
            NavigationService.Navigate(new Client(null));
        }
    }
}