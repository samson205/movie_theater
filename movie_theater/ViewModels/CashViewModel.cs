using movie_theater.Infrastructure;
using movie_theater.Models;
using movie_theater.Services;
using System.Windows;

namespace movie_theater.ViewModels;

// Один ряд на схеме зала с подписью и упорядоченными местами.
public record SeatRow(string Label, List<SeatItem> Items)
{
    // Группируем места по рядам и отмечаем первое кресло после центрального прохода.
    public static List<SeatRow> Build(Hall? hall, Screening? show, Action<SeatItem>? select = null)
        => hall == null ? [] : hall.Seats.GroupBy(s => s.Row).OrderBy(g => g.Key)
            .Select(g => new SeatRow($"{g.Key}" + (g.First() is VipSeat ? " VIP" : ""),
                g.OrderBy(s => s.Number).Select(s => new SeatItem(s, show, select, s.Number == g.Count() / 2 + 1 && g.Count() > 1)).ToList())).ToList();
}

// Представляет место на схеме с учётом билета и блокировки на выбранном сеансе.
public class SeatItem : ViewModelBase
{
    public bool AfterAisle { get; }
    public bool Interactive { get; }
    public Seat Seat { get; }
    public Ticket? Ticket { get; }
    public bool Sold => Ticket != null;
    public bool Blocked { get; }
    public bool Vip => Seat is VipSeat;
    public string Caption => Blocked ? "×" : Seat.Number.ToString();
    public string Status => Blocked ? "Заблокировано" : Ticket != null ? $"Билет № {Ticket.Id}" : "Свободно";
    public string Label => $"Ряд {Seat.Row} · Место {Seat.Number} · {(Vip ? "VIP" : "Обычное")}";
    public string Hint => $"{Label} · {Status}";
    public RelayCommand Select { get; }
    private bool selected;
    public bool Selected
    {
        get => selected;
        set { selected = value; Notify(); }
    }

    // В режиме просмотра зала обработчик выбора отсутствует, поэтому кресла неактивны.
    public SeatItem(Seat seat, Screening? show, Action<SeatItem>? select, bool afterAisle)
    {
        AfterAisle = afterAisle;
        Interactive = select != null;
        Seat = seat;
        Ticket = show?.Tickets.SingleOrDefault(t => t.SeatId == seat.Id && t.ReturnedAt == null);
        Blocked = show?.Blocks.Any(b => b.SeatId == seat.Id) == true;
        Select = new(() => select?.Invoke(this));
    }
}

// Управляет выбором места и доступными операциями кассы.
public class CashViewModel : ViewModelBase
{
    private readonly ScreeningService screenings;
    private readonly ITicketService tickets;
    private readonly int id;
    public Screening Show { get; private set; } = null!;
    public List<SeatRow> Rows { get; private set; } = [];
    public SeatItem? Current { get; private set; }
    public string Info => $"{Show.Start:dd.MM.yyyy HH:mm}   ·   {Show.Hall.Name}   ·   {Show.Movie.Minutes} мин   ·   {Show.Movie.Age}+   ·   Свободно {Show.Availability}";
    // Для проданного места показываем сумму билета, для свободного рассчитываем текущую цену.
    public string Price => Current == null || Current.Blocked ? "" :
        $"{Current.Ticket?.Price ?? Current.Seat.CalculatePrice(Show.Price):N2} ₽";
    public string SaleText => Current?.Ticket == null ? "Продать билет" : "Вернуть билет";
    public string BlockText => Current?.Blocked == true ? "Разблокировать" : "Заблокировать";
    public string Help => Show.Start <= DateTime.Now ? "Сеанс начался · только просмотр"
        : Current == null ? "Выберите место на схеме" : "Выбранное место";
    public RelayCommand Sale { get; }
    public RelayCommand Block { get; }

    // Выбираем действие по состоянию места. После начала сеанса доступен только просмотр.
    public CashViewModel(int id, ScreeningService screenings, ITicketService tickets)
    {
        this.id = id;
        this.screenings = screenings;
        this.tickets = tickets;
        Reload();
        Sale = new(() => Apply(Current!.Ticket == null ? SeatAction.Sell : SeatAction.Return),
            () => Current is { Blocked: false } && Show.Start > DateTime.Now);
        Block = new(() => Apply(Current!.Blocked ? SeatAction.Unblock : SeatAction.Block),
            () => Current is { Ticket: null } && Show.Start > DateTime.Now);
    }

    // Переносим выделение и обновляем цену, подписи и доступность кнопок.
    private void Select(SeatItem item)
    {
        if (Current != null) Current.Selected = false;
        Current = item;
        item.Selected = true;
        Notify(nameof(Current));
        Notify(nameof(Help));
        Notify(nameof(Price));
        Notify(nameof(SaleText));
        Notify(nameof(BlockText));
        System.Windows.Input.CommandManager.InvalidateRequerySuggested();
    }

    // После загрузки новой схемы находим ранее выбранное место по его идентификатору.
    private void Reload()
    {
        var selectedId = Current?.Seat.Id;
        Show = screenings.Get(id);
        Rows = SeatRow.Build(Show.Hall, Show, Select);
        Current = Rows.SelectMany(r => r.Items).FirstOrDefault(i => i.Seat.Id == selectedId);
        if (Current != null) Current.Selected = true;
        Notify("");
        System.Windows.Input.CommandManager.InvalidateRequerySuggested();
    }

    // После попытки операции перечитываем схему даже при ошибке, чтобы показать актуальное состояние места.
    private void Apply(SeatAction action)
    {
        var title = action is SeatAction.Sell or SeatAction.Return ? SaleText : BlockText;
        if (!Views.Notice.Confirm($"{Current!.Label}\n{Price}", title + "?", title)) return;
        try { tickets.Apply(Show, Current.Seat, action); }
        finally { Reload(); }
    }
}
