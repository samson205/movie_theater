using movie_theater.Data;

namespace movie_theater.Services;

public record HallReport(string Title, string Halls);
public record Report(string Popular, string Best, int Sold, int Returned, List<HallReport> Multiple);

// Предоставляет сводку по кинотеатру и число операций за выбранные даты.
public interface IReportService
{
    Report Calculate(DateTime from, DateTime to);
}

// Рассчитывает показатели посещаемости, выручки и проката фильмов.
public class ReportService(Func<CinemaDbContext> open) : IReportService
{
    // Период ограничивает только счётчики продаж и возвратов.
    public Report Calculate(DateTime from, DateTime to)
    {
        if (to.Date < from.Date) throw new ArgumentException("Проверьте границы периода.");
        // Верхняя граница исключается, поэтому берём начало следующего дня.
        var until = to.Date == DateTime.MaxValue.Date ? DateTime.MaxValue : to.Date.AddDays(1);
        var now = DateTime.Now;
        using var db = open();
        // Из базы получаем сведения о сеансах и цены действующих билетов. После ToList группируем данные в памяти.
        var shows = db.Screenings.Select(s => new
        {
            s.MovieId, s.Movie.Title, s.Hall.Name, s.Start,
            Prices = s.Tickets.Where(t => t.ReturnedAt == null).Select(t => t.Price).ToList()
        }).ToList();
        // Оцениваем посещаемость фильма по сумме действующих билетов на начавшиеся сеансы.
        var popular = shows.Where(s => s.Start <= now && s.Prices.Count > 0)
            .GroupBy(s => new { s.MovieId, s.Title })
            .Select(g => new { g.Key.Title, Count = g.Sum(s => s.Prices.Count) })
            .OrderByDescending(x => x.Count).ThenBy(x => x.Title).FirstOrDefault();
        // Сравниваем выручку сеансов по фактическим ценам продажи, включая будущие показы.
        var best = shows.Where(s => s.Prices.Count > 0).OrderByDescending(s => s.Prices.Sum())
            .ThenBy(s => s.Start).FirstOrDefault();
        // Оставляем фильмы, для которых запланированы показы в нескольких разных залах.
        var multiple = shows.Where(s => s.Start > now).GroupBy(s => new { s.MovieId, s.Title })
            .Where(g => g.Select(s => s.Name).Distinct().Count() > 1)
            .Select(g => new HallReport(g.Key.Title, string.Join(", ", g.Select(s => s.Name).Distinct().Order())))
            .OrderBy(x => x.Title).ToList();
        // SQLite считает продажи по дате покупки, а возвраты по дате возврата.
        return new Report(
            popular == null ? "Нет данных" : $"{popular.Title} · {popular.Count} зр.",
            best == null ? "Нет данных" : $"{best.Title} · {best.Prices.Sum():N2} ₽\n{best.Start:dd.MM.yyyy HH:mm} · {best.Name}",
            db.Tickets.Count(t => t.SoldAt >= from.Date && t.SoldAt < until),
            db.Tickets.Count(t => t.ReturnedAt >= from.Date && t.ReturnedAt < until), multiple);
    }
}
