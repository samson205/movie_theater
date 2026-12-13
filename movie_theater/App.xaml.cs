using Microsoft.EntityFrameworkCore;
using movie_theater.Data;
using movie_theater.Services;
using movie_theater.ViewModels;
using System.IO;
using System.Windows;

namespace movie_theater;

public partial class App : Application
{
    // Перед открытием главного окна применяем миграции и подключаем сервисы.
    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(CinemaDbContext.DatabasePath)!);
            using (var db = new CinemaDbContext()) db.Database.Migrate();
            // Каждая операция сервиса получает собственный контекст EF Core.
            static CinemaDbContext Open() => new();
            var vm = new MainViewModel(new MovieService(Open), new HallService(Open),
                new ScreeningService(Open), new TicketService(Open), new ReportService(Open));
            new MainWindow { DataContext = vm }.Show();
        }
        catch (Exception ex)
        {
            Views.Notice.Show(ex.GetBaseException().Message, "Ошибка запуска");
            Shutdown(1);
        }
    }
}
