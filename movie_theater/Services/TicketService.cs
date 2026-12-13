using Microsoft.EntityFrameworkCore;
using movie_theater.Data;
using movie_theater.Models;

namespace movie_theater.Services;

// Доступные кассиру операции с местом на сеансе.
public enum SeatAction { Sell, Return, Block, Unblock }

// Общий контракт для продажи, возврата и изменения доступности места.
public interface ITicketService
{
    void Apply(Screening shown, Seat seat, SeatAction action);
}

// Проверяет состояние места и сохраняет результат кассовой операции.
public class TicketService(Func<CinemaDbContext> open) : ITicketService
{
    // Повторно читаем сеанс внутри транзакции, поскольку после открытия кассы данные могли измениться.
    public void Apply(Screening shown, Seat seat, SeatAction action)
    {
        using var db = open();
        using var tx = db.Database.BeginTransaction();
        var screening = ScreeningService.Details(db).Single(s => s.Id == shown.Id);
        if (screening.Start <= DateTime.Now)
            throw new InvalidOperationException("Сеанс уже начался.");
        var actual = screening.Hall.Seats.SingleOrDefault(x => x.Id == seat.Id);
        if (actual == null || shown.Start != screening.Start || shown.MovieId != screening.MovieId
            || shown.Price != screening.Price)
            throw new InvalidOperationException("Сеанс изменился. Откройте его заново.");

        var ticket = screening.Tickets.SingleOrDefault(t => t.SeatId == actual.Id && t.ReturnedAt == null);
        var block = screening.Blocks.SingleOrDefault(b => b.SeatId == actual.Id);
        switch (action)
        {
            case SeatAction.Sell when ticket == null && block == null:
                db.Add(new Ticket(screening, actual));
                break;
            // Принимаем возврат только того билета, который кассир видел при выборе места.
            case SeatAction.Return when ticket != null && shown.Tickets.Any(t => t.Id == ticket.Id):
                ticket.Return();
                break;
            case SeatAction.Block when ticket == null && block == null:
                db.Add(new SeatBlock(screening.Id, actual.Id));
                break;
            case SeatAction.Unblock when block != null:
                db.Remove(block);
                break;
            default:
                throw new InvalidOperationException("Состояние места изменилось. Обновите схему.");
        }
        db.SaveChanges();
        tx.Commit();
    }
}
