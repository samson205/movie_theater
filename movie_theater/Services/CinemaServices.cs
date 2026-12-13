using Microsoft.EntityFrameworkCore;
using movie_theater.Data;
using movie_theater.Models;

namespace movie_theater.Services;

public class MovieService(Func<CinemaDbContext> open)
{
    public List<Movie> All()
    {
        using var db = open();
        return db.Movies.Include(m => m.Genre).AsEnumerable().OrderBy(m => m.Title).ToList();
    }

    public List<string> Genres()
    {
        using var db = open();
        return db.Genres.Select(g => g.Name).AsEnumerable().Order().ToList();
    }

    public void Save(int id, string title, string genre, int minutes, int age, double rating, string description)
    {
        using var db = open();
        using var tx = db.Database.BeginTransaction();
        var category = db.Genres.AsEnumerable().FirstOrDefault(g =>
            g.Name.Equals(genre.Trim(), StringComparison.OrdinalIgnoreCase)) ?? new Genre(genre);
        if (id == 0) db.Add(new Movie(title, category, minutes, age, rating, description));
        else
        {
            var movie = db.Movies.Single(m => m.Id == id);
            if (movie.Minutes != minutes && db.Screenings.Any(s => s.MovieId == id))
                throw new InvalidOperationException("Нельзя менять длительность фильма с сеансами.");
            movie.Update(title, category, minutes, age, rating, description);
        }
        db.SaveChanges();
        tx.Commit();
    }

    public void Delete(int id)
    {
        using var db = open();
        if (db.Screenings.Any(s => s.MovieId == id))
            throw new InvalidOperationException("Нельзя удалить фильм, у которого есть сеансы.");
        db.Remove(db.Movies.Single(m => m.Id == id));
        db.SaveChanges();
    }
}

public class HallService(Func<CinemaDbContext> open)
{
    public List<Hall> All()
    {
        using var db = open();
        return db.Halls.Include(h => h.Seats).OrderBy(h => h.Name).ToList();
    }

    private static Hall Editable(CinemaDbContext db, int id)
    {
        if (db.Screenings.Any(s => s.HallId == id))
            throw new InvalidOperationException("У зала есть сеансы. Изменение и удаление недоступны.");
        return db.Halls.Include(h => h.Seats).Single(h => h.Id == id);
    }

    public void Save(int id, string name, int rows, int width, HashSet<int> vip)
    {
        using var db = open();
        using var tx = db.Database.BeginTransaction();
        if (db.Halls.AsEnumerable().Any(h => h.Id != id &&
            h.Name.Equals(name.Trim(), StringComparison.OrdinalIgnoreCase)))
            throw new ArgumentException("Такой зал уже существует.");
        if (id == 0) db.Add(new Hall(name, rows, width, vip));
        else Editable(db,id).Configure(name, rows, width, vip);
        db.SaveChanges();
        tx.Commit();
    }

    public void Delete(int id)
    {
        using var db = open();
        db.Remove(Editable(db, id));
        db.SaveChanges();
    }
}

public class ScreeningService(Func<CinemaDbContext> open)
{
    internal static IQueryable<Screening> Details(CinemaDbContext db) =>
        db.Screenings.Include(s => s.Movie).Include(s => s.Hall).ThenInclude(h => h.Seats)
            .Include(s => s.Tickets).Include(s => s.Blocks).AsSplitQuery();

    public List<Screening> Day(DateTime date)
    {
        using var db = open();
        var end = date.Date == DateTime.MaxValue.Date ? DateTime.MaxValue : date.Date.AddDays(1);
        return Details(db).Where(s => s.Start >= date.Date && s.Start < end)
            .OrderBy(s => s.Start).ToList();
    }

    public List<Screening> Upcoming(int movieId)
    {
        using var db = open();
        var now = DateTime.Now;
        return Details(db).Where(s => s.MovieId == movieId && s.Start > now)
            .OrderBy(s => s.Start).Take(10).ToList();
    }

    public Screening Get(int id)
    {
        using var db = open();
        return Details(db).Single(s => s.Id == id);
    }

    public void Save(int id, int movieId, int hallId, DateTime start, decimal price)
    {
        using var db = open();
        using var tx = db.Database.BeginTransaction();
        var movie = db.Movies.Single(m => m.Id == movieId);
        var hall = db.Halls.Single(h => h.Id == hallId);
        var end = start.AddMinutes(movie.Minutes);
        if (db.Screenings.Include(s => s.Movie)
            .Where(s => s.HallId == hallId && s.Id != id && s.Start < end)
            .AsEnumerable().Any(s => s.End > start))
            throw new InvalidOperationException("В это время зал занят другим сеансом.");
        if (id == 0) db.Add(new Screening(movie, hall, start, price));
        else Details(db).Single(s => s.Id == id).Schedule(movie, hall, start, price);
        db.SaveChanges();
        tx.Commit();
    }
}
