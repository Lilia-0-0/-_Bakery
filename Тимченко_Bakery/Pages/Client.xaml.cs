using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using Тимченко_Bakery.Models;

namespace Тимченко_Bakery.Pages
{
    public partial class Client : Page
    {
        private Users _currentUser;
        private DispatcherTimer _shiftTimer;

        public Client(Users user)
        {
            InitializeComponent();
            _currentUser = user;

            _shiftTimer = new DispatcherTimer();
            _shiftTimer.Interval = TimeSpan.FromSeconds(1);
            _shiftTimer.Tick += ShiftTimer_Tick;
            _shiftTimer.Start();

            UpdateGreeting();
        }

        private void ShiftTimer_Tick(object sender, EventArgs e)
        {
            UpdateGreeting();
            UpdateShiftTimer();

            if (DateTime.Now.TimeOfDay > new TimeSpan(19, 0, 1))
            {
                _shiftTimer.Stop();
                MessageBox.Show("Рабочий день окончен. Сеанс завершен.", "Конец смены",
                                MessageBoxButton.OK, MessageBoxImage.Information);

                NavigationService.Navigate(new Autho());
            }
        }

        private void UpdateGreeting()
        {
            if (_currentUser == null) return;

            string fio = string.Join(" ", new[] {
                _currentUser.LastName,
                _currentUser.FirstName,
                _currentUser.MiddleName
            }.Where(s => !string.IsNullOrWhiteSpace(s)));

            string greetingText = "";
            int hour = DateTime.Now.Hour;

            if (hour >= 10 && hour < 12)
                greetingText = $"Доброе утро, {fio}!";
            else if (hour >= 12 && hour < 17)
                greetingText = $"Добрый день, {fio}!";
            else if (hour >= 17 && hour <= 19)
                greetingText = $"Добрый вечер, {fio}!";
            else
                greetingText = $"Здравствуйте, {fio}!"; // На случай если кто-то зашел ровно в границу

            tblGreeting.Text = greetingText;
        }

        private void UpdateShiftTimer()
        {
            TimeSpan endTime = new TimeSpan(19, 0, 0);
            TimeSpan remaining = endTime - DateTime.Now.TimeOfDay;

            if (remaining.TotalSeconds > 0)
            {
                tblShiftTimer.Text = $"До конца рабочей смены: {remaining.Hours:D2}:{remaining.Minutes:D2}:{remaining.Seconds:D2}";
            }
            else
            {
                tblShiftTimer.Text = "Рабочая смена завершена";
                tblShiftTimer.Foreground = System.Windows.Media.Brushes.Red;
            }
        }

        private void btnLogout_Click(object sender, RoutedEventArgs e)
        {
            _shiftTimer.Stop();
            NavigationService.Navigate(new Autho());
        }
    }
}