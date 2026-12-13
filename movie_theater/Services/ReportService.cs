using movie_theater.Data;

namespace movie_theater.Services;

public record HallReport(string Title, string Halls);
public record Report(string Popular, string Best, int Sold, int Returned, List<HallReport> Multiple);

public interface IReportService
{
    Report Calculate(DateTime from, DateTime to);
}

public class ReportService(Func<CinemaDbContext> open) : IReportService
{
    public Report Calculate(DateTime from, DateTime to)
    {
        if (to.Date < from.Date) throw new ArgumentException("Проверьте границы периода.");
        var until = to.Date == DateTime.MaxValue.Date ? DateTime.MaxValue : to.Date.AddDays(1);
        var now = DateTime.Now;
        using var db = open();
        var shows = db.Screenings.Select(s => new
        {
            s.MovieId, s.Movie.Title, s.Hall.Name, s.Start,
            Prices = s.Tickets.Where(t => t.ReturnedAt == null).Select(t => t.Price).ToList()
        }).ToList();
        var popular = shows.Where(s => s.Start <= now && s.Prices.Count > 0)
            .GroupBy(s => new { s.MovieId, s.Title })
            .Select(g => new { g.Key.Title, Count = g.Sum(s => s.Prices.Count) })
            .OrderByDescending(x => x.Count).ThenBy(x => x.Title).FirstOrDefault();
        var best = shows.Where(s => s.Prices.Count > 0).OrderByDescending(s => s.Prices.Sum())
            .ThenBy(s => s.Start).FirstOrDefault();
        var multiple = shows.Where(s => s.Start > now).GroupBy(s => new { s.MovieId, s.Title })
            .Where(g => g.Select(s => s.Name).Distinct().Count() > 1)
            .Select(g => new HallReport(g.Key.Title, string.Join(", ", g.Select(s => s.Name).Distinct().Order())))
            .OrderBy(x => x.Title).ToList();
        return new Report(
            popular == null ? "Нет данных" : $"{popular.Title} · {popular.Count} зр.",
            best == null ? "Нет данных" : $"{best.Title} · {best.Prices.Sum():N2} ₽\n{best.Start:dd.MM.yyyy HH:mm} · {best.Name}",
            db.Tickets.Count(t => t.SoldAt >= from.Date && t.SoldAt < until),
            db.Tickets.Count(t => t.ReturnedAt >= from.Date && t.ReturnedAt < until), multiple);
    }
}
