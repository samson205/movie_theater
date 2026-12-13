namespace movie_theater.Models;

public class Genre
{
    public int Id { get; private set; }
    public string Name { get; private set; }
    public Genre(string name) => Name = string.IsNullOrWhiteSpace(name)
        ? throw new ArgumentException("Введите жанр.") : name.Trim();
}

public class Movie
{
    public int Id { get; private set; }
    public string Title { get; private set; } = "";
    public string Description { get; private set; } = "";
    public int GenreId { get; private set; }
    public Genre Genre { get; private set; } = null!;
    public int Minutes { get; private set; }
    public int Age { get; private set; }
    public double Rating { get; private set; }

    private Movie() { }
    public Movie(string title, Genre genre, int minutes, int age, double rating, string description)
        => Update(title, genre, minutes, age, rating, description);

    public void Update(string title, Genre genre, int minutes, int age, double rating, string description)
    {
        if (string.IsNullOrWhiteSpace(title) || minutes <= 0 || !double.IsFinite(rating)
            || rating is < 0 or > 10 || age is not (0 or 6 or 12 or 16 or 18))
            throw new ArgumentException("Проверьте название, длительность, возраст и рейтинг (0–10).");
        Title = title.Trim();
        Genre = genre;
        Minutes = minutes;
        Age = age;
        Rating = rating;
        Description = description.Trim();
    }
}

public class Hall
{
    public int Id { get; private set; }
    public string Name { get; private set; } = "";
    private readonly List<Seat> _seats = [];
    public IReadOnlyCollection<Seat> Seats => _seats.AsReadOnly();
    public int Capacity => Seats.Count;
    public int VipCount => Seats.OfType<VipSeat>().Count();

    private Hall() { }
    public Hall(string name, int rows, int width, HashSet<int> vip)
        => Configure(name, rows, width, vip);

    public void Configure(string name, int rows, int width, HashSet<int> vip)
    {
        if (string.IsNullOrWhiteSpace(name) || rows is < 1 or > 50 || width is < 1 or > 50
            || vip.Any(r => r < 1 || r > rows))
            throw new ArgumentException("Укажите название, от 1 до 50 рядов и мест в ряду и существующие VIP-ряды.");
        Name = name.Trim();
        _seats.Clear();
        for (int r = 1; r <= rows; r++)
            for (int n = 1; n <= width; n++)
                _seats.Add(vip.Contains(r) ? new VipSeat(r,n) : new StandardSeat(r,n));
    }
}

public abstract class Seat(int row, int number)
{
    public int Id { get; private set; }
    public int HallId { get; private set; }
    public int Row { get; private set; } = row;
    public int Number { get; private set; } = number;
    public abstract decimal CalculatePrice(decimal basePrice);
}

public sealed class StandardSeat(int row, int number) : Seat(row, number)
{
    public override decimal CalculatePrice(decimal basePrice) => basePrice;
}

public sealed class VipSeat(int row, int number) : Seat(row, number)
{
    private const decimal Multiplier = 1.5m;
    public override decimal CalculatePrice(decimal basePrice)
        => Math.Round(basePrice * Multiplier, 2, MidpointRounding.AwayFromZero);
}

public class Screening
{
    public int Id { get; private set; }
    public int MovieId { get; private set; }
    public Movie Movie { get; private set; } = null!;
    public int HallId { get; private set; }
    public Hall Hall { get; private set; } = null!;
    public DateTime Start { get; private set; }
    public decimal Price { get; private set; }
    public List<Ticket> Tickets { get; } = [];
    public List<SeatBlock> Blocks { get; } = [];
    public int Free => Hall.Capacity - Tickets.Count(t => t.ReturnedAt == null) - Blocks.Count;
    public string Availability => $"{Free} из {Hall.Capacity}";
    public DateTime End => Start.AddMinutes(Movie.Minutes);

    private Screening() { }
    public Screening(Movie movie, Hall hall, DateTime start, decimal price)
        => Schedule(movie, hall, start, price);

    public void Schedule(Movie movie, Hall hall, DateTime start, decimal price)
    {
        if (price <= 0 || price > 1000000 || decimal.Round(price, 2) != price || start <= DateTime.Now)
            throw new ArgumentException("Укажите будущее время и цену от 0,01 до 1 000 000 ₽ с точностью до копейки.");
        if (Id != 0 && Start <= DateTime.Now)
            throw new InvalidOperationException("Сеанс уже начался.");
        if (Tickets.Count > 0 && (MovieId != movie.Id || HallId != hall.Id)
            || Blocks.Count > 0 && HallId != hall.Id)
            throw new InvalidOperationException("Смене фильма или зала мешают билеты или блокировки.");
        Movie = movie;
        Hall = hall;
        Start = start;
        Price = price;
    }
}

public class Ticket
{
    public int Id { get; private set; }
    public int ScreeningId { get; private set; }
    public int SeatId { get; private set; }
    public decimal Price { get; private set; }
    public DateTime SoldAt { get; private set; }
    public DateTime? ReturnedAt { get; private set; }
    private Ticket() { }
    public Ticket(Screening screening, Seat seat)
    {
        ScreeningId = screening.Id;
        SeatId = seat.Id;
        Price = seat.CalculatePrice(screening.Price);
        SoldAt = DateTime.Now;
    }
    public void Return()
    {
        if (ReturnedAt != null) throw new InvalidOperationException("Билет уже возвращён.");
        ReturnedAt = DateTime.Now;
    }
}

public class SeatBlock(int screeningId, int seatId)
{
    public int ScreeningId { get; private set; } = screeningId;
    public int SeatId { get; private set; } = seatId;
}
