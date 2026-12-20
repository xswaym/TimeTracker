using System;
using System.Windows;
using Microsoft.EntityFrameworkCore;

namespace TimeTracker
{
    public partial class App : Application
    {
        protected override void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);

            // Включаем четкий рендеринг (устраняет мыло на шрифтах)
            System.Windows.Media.RenderOptions.ProcessRenderMode = System.Windows.Interop.RenderMode.Default;

            // Создаем базу данных при первом запуске
            using var db = new AppDbContext();
            db.Database.EnsureCreated();
        }
    }
}