using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls; // Добавлено для работы с Button
using Microsoft.EntityFrameworkCore;

namespace TimeTracker
{
    // ================== МОДЕЛИ ДАННЫХ ==================
    public class Employee
    {
        public int Id { get; set; }
        public string FullName { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
    }

    public class TimeEntry
    {
        public int Id { get; set; }
        public int EmployeeId { get; set; }
        public Employee? Employee { get; set; }
        public DateTime Date { get; set; } = DateTime.Today;
        public DateTime? StartTime { get; set; }
        public DateTime? EndTime { get; set; }
        public string Description { get; set; } = string.Empty;

        public double? DurationHours
        {
            get
            {
                if (StartTime.HasValue && EndTime.HasValue)
                    return (EndTime.Value - StartTime.Value).TotalHours;
                return null;
            }
        }
    }

    // ================== КОНТЕКСТ БАЗЫ ДАННЫХ ==================
    public class AppDbContext : DbContext
    {
        public DbSet<Employee> Employees { get; set; }
        public DbSet<TimeEntry> TimeEntries { get; set; }

        protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
        {
            string appDataPath = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            string dbPath = System.IO.Path.Combine(appDataPath, "RemoteTimeTracker.db");
            optionsBuilder.UseSqlite($"Data Source={dbPath}");
        }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<TimeEntry>().Ignore(t => t.DurationHours);
        }
    }

    // ================== ЛОГИКА ОКНА ==================
    public partial class MainWindow : Window
    {
        public MainWindow()
        {
            InitializeComponent();
            LoadEmployees();
            LoadEntries();
        }

        // === ПЕРЕКЛЮЧЕНИЕ ВКЛАДОК ===
        private void MenuDashboard_Checked(object sender, RoutedEventArgs e)
        {
            if (ViewDashboard == null) return;
            ViewDashboard.Visibility = Visibility.Visible;
            ViewEmployees.Visibility = Visibility.Collapsed;
            ViewReports.Visibility = Visibility.Collapsed;
        }

        private void MenuEmployees_Checked(object sender, RoutedEventArgs e)
        {
            if (ViewDashboard == null) return;
            ViewDashboard.Visibility = Visibility.Collapsed;
            ViewEmployees.Visibility = Visibility.Visible;
            ViewReports.Visibility = Visibility.Collapsed;
            LoadEmployeesList();
        }

        private void MenuReports_Checked(object sender, RoutedEventArgs e)
        {
            if (ViewDashboard == null) return;
            ViewDashboard.Visibility = Visibility.Collapsed;
            ViewEmployees.Visibility = Visibility.Collapsed;
            ViewReports.Visibility = Visibility.Visible;
            LoadReports();
        }

        // === ЗАГРУЗКА ДАННЫХ ===
        private void LoadEmployees()
        {
            using var db = new AppDbContext();
            if (!db.Employees.Any())
            {
                db.Employees.Add(new Employee { FullName = "Иван Иванов", Email = "ivan@remote.ru" });
                db.Employees.Add(new Employee { FullName = "Мария Петрова", Email = "maria@remote.ru" });
                db.SaveChanges();
            }
            cmbEmployees.ItemsSource = db.Employees.ToList();
            if (cmbEmployees.Items.Count > 0) cmbEmployees.SelectedIndex = 0;

            LoadEmployeesList();
        }

        private void LoadEmployeesList()
        {
            using var db = new AppDbContext();
            dgEmployees.ItemsSource = db.Employees.ToList();
        }

        private void LoadReports()
        {
            using var db = new AppDbContext();
            var reports = db.TimeEntries
                .Include(t => t.Employee)
                .Where(t => t.EndTime != null)
                .AsEnumerable()
                .GroupBy(t => t.Employee?.FullName ?? "Неизвестно")
                .Select(g => new
                {
                    Name = g.Key,
                    TotalHours = g.Sum(t => t.DurationHours ?? 0)
                })
                .OrderByDescending(x => x.TotalHours)
                .ToList();

            dgReports.ItemsSource = reports;
        }

        private void LoadEntries()
        {
            using var db = new AppDbContext();
            dgTimeEntries.ItemsSource = db.TimeEntries
                .Include(t => t.Employee)
                .OrderByDescending(t => t.Date)
                .ThenByDescending(t => t.StartTime)
                .ToList();
        }

        // === ДЕЙСТВИЯ ===
        private void BtnAddEmployee_Click(object sender, RoutedEventArgs e)
        {
            string name = txtNewName.Text.Trim();
            string email = txtNewEmail.Text.Trim();

            if (string.IsNullOrWhiteSpace(name))
            {
                MessageBox.Show("Введите ФИО сотрудника!", "Внимание", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            using var db = new AppDbContext();
            db.Employees.Add(new Employee { FullName = name, Email = email });
            db.SaveChanges();

            txtNewName.Clear();
            txtNewEmail.Clear();
            LoadEmployees();
            MessageBox.Show("Сотрудник успешно добавлен!", "Успех", MessageBoxButton.OK, MessageBoxImage.Information);
        }

        // === УДАЛЕНИЕ СОТРУДНИКА ===
        private void BtnDeleteEmployee_Click(object sender, RoutedEventArgs e)
        {
            // Получаем сотрудника из Tag кнопки
            if (sender is not Button btn || btn.Tag is not Employee empToDelete)
                return;

            var result = MessageBox.Show(
                $"Вы уверены, что хотите удалить сотрудника {empToDelete.FullName}?\nВсе его записи о сменах также будут удалены.",
                "Подтверждение удаления",
                MessageBoxButton.YesNo,
                MessageBoxImage.Warning);

            if (result != MessageBoxResult.Yes)
                return;

            using var db = new AppDbContext();

            // 1. Удаляем записи времени
            var entriesToDelete = db.TimeEntries.Where(t => t.EmployeeId == empToDelete.Id);
            db.TimeEntries.RemoveRange(entriesToDelete);

            // 2. Удаляем сотрудника
            var empInDb = db.Employees.Find(empToDelete.Id);
            if (empInDb != null) db.Employees.Remove(empInDb);

            db.SaveChanges();

            // 3. Обновляем интерфейс
            LoadEmployees();
            LoadEntries();
            LoadReports();

            MessageBox.Show("Сотрудник и его записи успешно удалены.", "Успех", MessageBoxButton.OK, MessageBoxImage.Information);
        }

        private void BtnStart_Click(object sender, RoutedEventArgs e)
        {
            if (cmbEmployees.SelectedItem is not Employee selectedEmp)
            {
                MessageBox.Show("Выберите сотрудника!", "Внимание", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            using var db = new AppDbContext();
            bool hasOpenShift = db.TimeEntries.Any(t => t.EmployeeId == selectedEmp.Id && t.EndTime == null);

            if (hasOpenShift)
            {
                MessageBox.Show("У сотрудника уже есть открытая смена. Завершите её сначала.", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            db.TimeEntries.Add(new TimeEntry
            {
                EmployeeId = selectedEmp.Id,
                Date = DateTime.Today,
                StartTime = DateTime.Now,
                Description = "Смена начата"
            });

            db.SaveChanges();
            LoadEntries();
        }

        private void BtnStop_Click(object sender, RoutedEventArgs e)
        {
            if (cmbEmployees.SelectedItem is not Employee selectedEmp)
            {
                MessageBox.Show("Выберите сотрудника!", "Внимание", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            using var db = new AppDbContext();
            var openEntry = db.TimeEntries
                .Where(t => t.EmployeeId == selectedEmp.Id && t.EndTime == null)
                .OrderByDescending(t => t.StartTime)
                .FirstOrDefault();

            if (openEntry == null)
            {
                MessageBox.Show("Нет активной смены для этого сотрудника.", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            openEntry.EndTime = DateTime.Now;
            openEntry.Description = "Смена завершена";

            db.SaveChanges();
            LoadEntries();
        }

        private void BtnRefresh_Click(object sender, RoutedEventArgs e)
        {
            LoadEmployees();
            LoadEntries();
        }
    }
}