# Объектная модель

```mermaid
classDiagram
    class Seat {
        <<abstract>>
        +int Row
        +int Number
        +CalculatePrice(decimal basePrice) decimal*
    }
    class StandardSeat {
        +CalculatePrice(decimal basePrice) decimal
    }
    class VipSeat {
        -decimal Multiplier
        +CalculatePrice(decimal basePrice) decimal
    }
    class Movie {
        +string Title
        +int Minutes
        +int Age
        +double Rating
        +Update()
    }
    class Hall {
        +int Capacity
        +int VipCount
        +Configure()
    }
    class Screening {
        +DateTime Start
        +DateTime End
        +decimal Price
        +int Free
        +Schedule()
    }
    class Ticket {
        +decimal Price
        +DateTime SoldAt
        +DateTime? ReturnedAt
        +Return()
    }
    Seat <|-- StandardSeat
    Seat <|-- VipSeat
    Hall "1" *-- "*" Seat
    Genre "1" --> "*" Movie
    Movie "1" --> "*" Screening
    Hall "1" --> "*" Screening
    Screening "1" --> "*" Ticket
    Seat "1" --> "*" Ticket
    Screening "1" --> "*" SeatBlock
    Seat "1" --> "*" SeatBlock
    class ITicketService {
        <<interface>>
        +Apply()
    }
    ITicketService <|.. TicketService
    TicketService ..> Ticket
    class IReportService {
        <<interface>>
        +Calculate()
    }
    IReportService <|.. ReportService
```

## Где показать ООП в коде

Откройте [предметные классы](../movie_theater/Models/Cinema.cs).

- **Абстракция и наследование.** В `Seat` определены общие координаты и контракт расчёта цены. Создать экземпляр абстрактного класса напрямую нельзя. `StandardSeat` и `VipSeat` реализуют контракт.
- **Полиморфизм.** Конструктор `Ticket` получает параметр типа `Seat` и вызывает `seat.CalculatePrice(screening.Price)`. При тарифе 400 ₽ обычное место стоит 400 ₽, VIP стоит 600 ₽. Реализация выбирается во время выполнения по фактическому типу объекта. Для VIP половина копейки округляется вверх.
- **Инкапсуляция.** У `ReturnedAt` закрытый сеттер. Метод `Return()` проверяет, не был ли билет уже возвращён. Метод `Movie.Update` проверяет длительность и рейтинг. Сервис отвечает за ограничения, требующие чтения других записей.
- **Композиция и коллекции.** Зал создаёт места в `Configure`. Внутри хранится `List<Seat>`, снаружи доступна коллекция `IReadOnlyCollection<Seat>`. В одном списке могут находиться оба типа мест. Для номеров VIP-рядов используется `HashSet<int>`, исключающий дубли.
- **Интерфейсы.** Касса вызывает `ITicketService.Apply`, отчёты используют `IReportService.Calculate`. Конкретные реализации передаются при создании моделей представления.
- **Конструкторы и свойства.** Публичные конструкторы получают данные для нового объекта. Закрытые конструкторы без параметров позволяют EF Core восстановить сохранённые сущности. Свойства `End` и `Free` вычисляются по данным сеанса.

Для новой категории мест нужно реализовать наследника, зарегистрировать discriminator в контексте, обновить создание мест и отображение категории в интерфейсе. Формула продажи останется общей.
