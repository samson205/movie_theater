-- Запускайте скрипт после создания пустой базы приложением.
PRAGMA foreign_keys = ON;
BEGIN IMMEDIATE;
CREATE TEMP TABLE IF NOT EXISTS demo_guard(ok INTEGER);
DELETE FROM demo_guard;
-- Если справочники уже заполнены, пустая таблица demo_guard исключит строки из всех вставок.
INSERT INTO demo_guard SELECT 1 WHERE NOT EXISTS (SELECT 1 FROM Genres)
    AND NOT EXISTS (SELECT 1 FROM Movies) AND NOT EXISTS (SELECT 1 FROM Halls);

WITH data(id,name) AS (VALUES (1,'Фантастика'),(2,'Драма'),(3,'Комедия'),
    (4,'Приключения'),(5,'Мультфильм'),(6,'Детектив'))
INSERT INTO Genres SELECT id,name FROM data CROSS JOIN demo_guard;

WITH data(id,title,genre,minutes,age,rating,description) AS (VALUES
    (1,'Интерстеллар',1,169,12,8.6,'Экипаж исследует далёкие планеты в поисках нового дома.'),
    (2,'Начало',1,148,12,8.7,'Команда специалистов отправляется в чужой сон.'),
    (3,'Дюна',1,155,12,8.1,'Наследник дома Атрейдесов прибывает на пустынную планету.'),
    (4,'Одержимость',2,107,16,8.5,'Молодой барабанщик стремится попасть в лучший оркестр.'),
    (5,'Достать ножи',6,130,16,8.0,'Детектив расследует загадочную смерть писателя.'),
    (6,'Рататуй',5,111,0,8.2,'Реми мечтает стать поваром в Париже.'),
    (7,'Один дома',3,103,6,8.3,'Кевин остаётся дома один перед Рождеством.'),
    (8,'Жизнь Пи',4,127,12,7.9,'После кораблекрушения юноша оказывается в лодке с тигром.'),
    (9,'Душа',5,100,6,8.4,'Пианист Джо заново открывает радость простых вещей.'),
    (10,'Трасса 60',3,116,16,8.0,'Необычная поездка по дороге, которой нет на карте.'))
INSERT INTO Movies(Id,Title,GenreId,Minutes,Age,Rating,Description)
SELECT data.* FROM data CROSS JOIN demo_guard;

WITH data(id,name) AS (VALUES (1,'Большой'),(2,'Малый'),(3,'Камерный'))
INSERT INTO Halls SELECT id,name FROM data CROSS JOIN demo_guard;

-- Создаём места по размерам каждого зала. Четвёртый ряд отводим под VIP.
WITH RECURSIVE seq(n) AS (SELECT 1 UNION ALL SELECT n+1 FROM seq WHERE n<10)
INSERT INTO Seats(HallId,Row,Number,SeatType)
SELECT h.Id,r.n,c.n,CASE WHEN r.n=4 THEN 'VIP' ELSE 'Standard' END
FROM Halls h CROSS JOIN seq r CROSS JOIN seq c CROSS JOIN demo_guard
WHERE r.n<=7-h.Id AND c.n<=12-h.Id*2;

-- Если такого числа в соседнем месяце нет, берём последний день этого месяца.
WITH RECURSIVE
today(day) AS (SELECT date('now','localtime')),
bounds(first_day,last_day) AS (
    SELECT min(date(day,'-1 month'), date(day,'start of month','-1 day')),
           min(date(day,'+1 month'), date(day,'start of month','+2 months','-1 day'))
    FROM today
),
-- Перебираем даты включительно. Индекс дня задаёт смену фильмов в расписании.
days(show_date,day_index) AS (
    SELECT first_day,0 FROM bounds
    UNION ALL
    SELECT date(show_date,'+1 day'),day_index+1 FROM days,bounds WHERE show_date<last_day
),
slots(hour) AS (VALUES(10),(14),(18),(22))
INSERT INTO Screenings(MovieId,HallId,Start,Price)
SELECT 1+((hour-10)/4 + (h.Id-1)*3 + day_index*2)%10, h.Id,
    datetime(show_date,hour||' hours'),
    25000+5000*h.Id+2500*((hour-10)/4)
FROM days CROSS JOIN slots CROSS JOIN Halls h CROSS JOIN demo_guard;

-- Продажи датируем за два часа до сеанса или текущего момента, если показ ещё впереди.
-- Для первого места первого ряда имитируем возврат через полчаса после покупки.
WITH sales AS (
    SELECT s.Id AS showId, p.Id AS placeId, s.Price, p.SeatType,
        datetime(min(s.Start,datetime('now','localtime')),'-2 hours') AS sold,
        p.Row=1 AND p.Number=1 AS refunded
    FROM Screenings s JOIN Seats p ON s.HallId=p.HallId CROSS JOIN demo_guard
    WHERE (p.Number+p.Row*3+s.Id)%11 < 2+s.MovieId%5 OR (p.Row=1 AND p.Number=1)
)
INSERT INTO Tickets(ScreeningId,SeatId,Price,SoldAt,ReturnedAt)
SELECT showId,placeId,CASE WHEN SeatType='VIP' THEN Price*3/2 ELSE Price END,
    sold,CASE WHEN refunded THEN datetime(sold,'+30 minutes') END FROM sales;

-- Блокируем часть мест второго ряда только при отсутствии действующего билета.
INSERT INTO SeatBlocks(ScreeningId,SeatId)
SELECT s.Id,p.Id FROM Screenings s JOIN Seats p ON s.HallId=p.HallId CROSS JOIN demo_guard
WHERE p.Row=2 AND p.Number<=3 AND NOT EXISTS
    (SELECT 1 FROM Tickets t WHERE t.ScreeningId=s.Id AND t.SeatId=p.Id AND t.ReturnedAt IS NULL);
DROP TABLE demo_guard;
COMMIT;
