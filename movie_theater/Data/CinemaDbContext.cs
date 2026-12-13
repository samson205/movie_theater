using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using movie_theater.Models;
using System.IO;

namespace movie_theater.Data;

// Контекст EF Core связывает предметные классы с таблицами SQLite.
public class CinemaDbContext : DbContext
{
    public static string DatabasePath => Path.Combine(Environment.GetFolderPath(
        Environment.SpecialFolder.LocalApplicationData), "MovieTheater", "cinema.db");
    public DbSet<Movie> Movies => Set<Movie>();
    public DbSet<Genre> Genres => Set<Genre>();
    public DbSet<Hall> Halls => Set<Hall>();
    public DbSet<Seat> Seats => Set<Seat>();
    public DbSet<Screening> Screenings => Set<Screening>();
    public DbSet<Ticket> Tickets => Set<Ticket>();
    public DbSet<SeatBlock> SeatBlocks => Set<SeatBlock>();

    public CinemaDbContext() { }
    public CinemaDbContext(DbContextOptions<CinemaDbContext> options) : base(options) { }
    // Используем локальную базу, если параметры подключения не переданы извне.
    protected override void OnConfiguring(DbContextOptionsBuilder options)
    {
        if (!options.IsConfigured)
            options.UseSqlite(new Microsoft.Data.Sqlite.SqliteConnectionStringBuilder
                { DataSource = DatabasePath, ForeignKeys = true }.ToString());
    }

    // Настраиваем хранение цен, иерархию мест и ограничения целостности данных.
    protected override void OnModelCreating(ModelBuilder b)
    {
        // В модели цены выражены в рублях, а в SQLite хранятся целым числом копеек.
        var money = new ValueConverter<decimal,long>(v => (long)(v * 100), v => v / 100m);
        b.Entity<Screening>().Property(s => s.Price).HasConversion(money);
        b.Entity<Ticket>().Property(t => t.Price).HasConversion(money);
        b.Entity<Genre>().HasIndex(g => g.Name).IsUnique();
        b.Entity<Hall>().HasIndex(h => h.Name).IsUnique();
        // Оба типа мест хранятся в одной таблице (TPH). По SeatType EF Core выбирает класс места.
        b.Entity<Seat>().HasDiscriminator<string>("SeatType")
            .HasValue<StandardSeat>("Standard").HasValue<VipSeat>("VIP");
        b.Entity<Seat>().HasIndex(s => new { s.HallId, s.Row, s.Number }).IsUnique();
        b.Entity<SeatBlock>().HasKey(x => new { x.ScreeningId, x.SeatId });
        // Уникальность проверяется только для действующих билетов. После возврата возможна новая продажа.
        b.Entity<Ticket>().HasIndex(x => new { x.ScreeningId, x.SeatId })
            .IsUnique().HasFilter("ReturnedAt IS NULL");
        b.Entity<Ticket>().HasOne<Seat>().WithMany().HasForeignKey(x => x.SeatId);
        b.Entity<SeatBlock>().HasOne<Seat>().WithMany().HasForeignKey(x => x.SeatId);
        // Каскадно удаляем только места вместе с залом. Остальные связи защищаем от удаления.
        foreach (var fk in b.Model.GetEntityTypes().SelectMany(t => t.GetForeignKeys()))
            if (fk.DeclaringEntityType.ClrType != typeof(Seat))
                fk.DeleteBehavior = DeleteBehavior.Restrict;
    }
}
