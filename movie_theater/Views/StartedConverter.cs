using System.Globalization;
using System.Windows.Data;

namespace movie_theater.Views;

// Преобразует время начала в признак для оформления строки расписания.
public sealed class StartedConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        => value is DateTime start && start <= DateTime.Now;

    // Привязка односторонняя. По признаку начала восстановить время сеанса нельзя.
    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        => throw new NotSupportedException();
}
