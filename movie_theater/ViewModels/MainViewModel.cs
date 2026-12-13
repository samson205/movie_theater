using movie_theater.Infrastructure;
using movie_theater.Models;
using movie_theater.Services;
using movie_theater.Views;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;

namespace movie_theater.ViewModels;

public class MainViewModel : ViewModelBase
{
    private readonly MovieService movies;
    private readonly HallService halls;
    private readonly ScreeningService screenings;
    private readonly ITicketService tickets;
    private readonly IReportService reports;

    public List<Movie> Movies { get; private set; } = [];
    public List<Hall> Halls { get; private set; } = [];
    public List<string> Genres { get; private set; } = [];
    public List<Screening> Upcoming { get; private set; } = [];
    public Report Summary { get; private set; } = null!;
    public DateTime From { get; set; } = DateTime.Today.AddDays(-30);
    public DateTime To { get; set; } = DateTime.Today;
    public Screening? SelectedShow { get; set; }
    public Screening? NextShow { get; set; }
    public record FilterOption<T>(string Name, T? Value);
    public List<FilterOption<Movie>> MovieOptions => [new("Все фильмы", null), .. Movies.Select(m => new FilterOption<Movie>(m.Title, m))];
    public List<FilterOption<Hall>> HallOptions => [new("Все залы", null), .. Halls.Select(h => new FilterOption<Hall>(h.Name, h))];
    private List<Screening> day = [];
    private Movie? movie;
    private Hall? hall;
    private DateTime date = DateTime.Today;
    private string search = "";
    private string? genre;
    private Movie? movieFilter;
    private Hall? hallFilter;

    public DateTime Date
    {
        get => date;
        set { date = value.Date; LoadDay(); Notify(); }
    }
    public Movie? MovieFilter
    {
        get => movieFilter;
        set { movieFilter = value; Notify(nameof(Shows)); }
    }
    public Hall? HallFilter
    {
        get => hallFilter;
        set { hallFilter = value; Notify(nameof(Shows)); }
    }
    public IEnumerable<Screening> Shows => day.Where(s => (movieFilter == null || s.MovieId == movieFilter.Id)
        && (hallFilter == null || s.HallId == hallFilter.Id));
    public string Search
    {
        get => search;
        set { search = value; Notify(nameof(FilteredMovies)); }
    }
    public string? Genre
    {
        get => genre;
        set { genre = value; Notify(nameof(FilteredMovies)); }
    }
    public IEnumerable<Movie> FilteredMovies => Movies.Where(m =>
        (genre == null || m.Genre.Name == genre) && m.Title.Contains(search.Trim(), StringComparison.OrdinalIgnoreCase));
    public Movie? SelectedMovie
    {
        get => movie;
        set
        {
            movie = value;
            Upcoming = value == null ? [] : screenings.Upcoming(value.Id);
            Notify(nameof(Upcoming));
            Notify();
        }
    }
    public Hall? SelectedHall
    {
        get => hall;
        set { hall = value; Notify(nameof(Preview)); Notify(); }
    }
    public List<SeatRow> Preview => SeatRow.Build(hall, null);

    public RelayCommand Previous { get; }
    public RelayCommand Next { get; }
    public RelayCommand Today { get; }
    public RelayCommand ClearFilters { get; }
    public RelayCommand AddMovie { get; }
    public RelayCommand EditMovie { get; }
    public RelayCommand DeleteMovie { get; }
    public RelayCommand AddHall { get; }
    public RelayCommand EditHall { get; }
    public RelayCommand DeleteHall { get; }
    public RelayCommand AddShow { get; }
    public RelayCommand EditShow { get; }
    public RelayCommand OpenShow { get; }
    public RelayCommand OpenNext { get; }
    public RelayCommand Calculate { get; }

    public MainViewModel(MovieService movies, HallService halls, ScreeningService screenings,
        ITicketService tickets, IReportService reports)
    {
        this.movies = movies;
        this.halls = halls;
        this.screenings = screenings;
        this.tickets = tickets;
        this.reports = reports;
        Previous = new(() => Date = date.AddDays(-1), () => date > DateTime.MinValue);
        Next = new(() => Date = date.AddDays(1), () => date < DateTime.MaxValue.Date);
        Today = new(() => Date = DateTime.Today);
        ClearFilters = new(() =>
        {
            MovieFilter = null;
            HallFilter = null;
            Genre = null;
            Search = "";
            Notify("");
        });
        AddMovie = new(() => MovieForm(null));
        EditMovie = new(() => MovieForm(movie), () => movie != null);
        DeleteMovie = new(() => Delete(movie!.Title, () => movies.Delete(movie!.Id)), () => movie != null);
        AddHall = new(() => HallForm(null));
        EditHall = new(() => HallForm(hall), () => hall != null);
        DeleteHall = new(() => Delete(hall!.Name, () => halls.Delete(hall!.Id)), () => hall != null);
        AddShow = new(() => ShowForm(null));
        EditShow = new(() => ShowForm(SelectedShow), () => SelectedShow?.Start > DateTime.Now);
        OpenShow = new(() => Open(SelectedShow!), () => SelectedShow != null);
        OpenNext = new(() => Open(NextShow!), () => NextShow != null);
        Calculate = new(UpdateReport);
        Refresh();
    }

    private void LoadDay()
    {
        day = screenings.Day(date);
        Notify(nameof(Shows));
    }

    private void UpdateReport()
    {
        if (From.Date > To.Date)
        {
            MessageBox.Show("Начало периода должно быть не позже окончания.", "Период");
            return;
        }
        Summary = reports.Calculate(From, To);
        Notify(nameof(Summary));
    }

    private void Refresh()
    {
        Movies = movies.All();
        Halls = halls.All();
        Genres = movies.Genres();
        movieFilter = null;
        hallFilter = null;
        SelectedMovie = null;
        SelectedHall = null;
        LoadDay();
        UpdateReport();
        Notify("");
    }

    private void Open(Screening show)
    {
        new CashWindow { Owner = Application.Current.MainWindow,
            DataContext = new CashViewModel(show.Id, screenings, tickets) }.ShowDialog();
        LoadDay();
        SelectedMovie = movie;
        UpdateReport();
    }

    private void Delete(string name, Action action)
    {
        if (MessageBox.Show($"Удалить «{name}»?", "Подтверждение", MessageBoxButton.YesNo) != MessageBoxResult.Yes) return;
        action();
        Refresh();
    }

    private static decimal Number(TextBox field) =>
        decimal.Parse(field.Text.Trim().Replace(',', '.'), NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture);

    private void MovieForm(Movie? item)
    {
        var form = new Editor(item == null ? "Новый фильм" : "Изменить фильм");
        var title = form.Text("Название", item?.Title);
        var category = form.Choice("Жанр · выберите или введите новый", Genres, item?.Genre.Name);
        category.IsEditable = true;
        var duration = form.Text("Длительность, мин", item?.Minutes);
        var age = form.Choice<int>("Возрастное ограничение, лет", [0,6,12,16,18], item?.Age ?? 0);
        var rating = form.Text("Рейтинг от 0 до 10", item?.Rating ?? 0);
        var description = form.Text("Описание", item?.Description);
        description.TextWrapping = TextWrapping.Wrap;
        description.AcceptsReturn = true;
        description.Height = 75;
        description.VerticalScrollBarVisibility = ScrollBarVisibility.Auto;
        if (form.Save(() => movies.Save(item?.Id ?? 0, title.Text, category.Text,
            int.Parse(duration.Text), (int)age.SelectedItem, (double)Number(rating), description.Text))) Refresh();
    }

    private void HallForm(Hall? item)
    {
        var form = new Editor(item == null ? "Новый зал" : "Изменить зал");
        var name = form.Text("Название", item?.Name);
        var rows = form.Text("Количество рядов", item?.Seats.Max(s => s.Row) ?? 6);
        var width = form.Text("Мест в ряду", item?.Seats.Max(s => s.Number) ?? 10);
        var vip = form.Text("VIP-ряды через запятую", item == null ? "" :
            string.Join(", ", item.Seats.OfType<VipSeat>().Select(s => s.Row).Distinct().Order()));
        if (form.Save(() => halls.Save(item?.Id ?? 0, name.Text, int.Parse(rows.Text), int.Parse(width.Text),
            vip.Text.Split(',', StringSplitOptions.RemoveEmptyEntries).Select(int.Parse).ToHashSet()))) Refresh();
    }

    private void ShowForm(Screening? item)
    {
        if (Movies.Count == 0 || Halls.Count == 0)
            throw new InvalidOperationException("Сначала добавьте фильм и зал на соответствующих вкладках.");
        var form = new Editor(item == null ? "Новый сеанс" : "Изменить сеанс");
        var film = form.Choice("Фильм", Movies, Movies.Find(m => m.Id == item?.MovieId) ?? movieFilter, "Title");
        var room = form.Choice("Зал", Halls, Halls.Find(h => h.Id == item?.HallId) ?? hallFilter, "Name");
        var start = form.Date(item?.Start.Date ?? date);
        var time = form.Text("Время начала", item?.Start.ToString("HH:mm") ?? "19:00");
        var price = form.Text("Базовая цена, ₽", item?.Price ?? 350);
        if (form.Save(() =>
        {
            var when = start.SelectedDate ?? throw new ArgumentException("Выберите дату.");
            var clock = TimeOnly.ParseExact(time.Text.Trim(), "HH:mm", CultureInfo.InvariantCulture);
            screenings.Save(item?.Id ?? 0, ((Movie)film.SelectedItem).Id, ((Hall)room.SelectedItem).Id,
                when.Date + clock.ToTimeSpan(), Number(price));
            date = when.Date;
        })) Refresh();
    }
}
