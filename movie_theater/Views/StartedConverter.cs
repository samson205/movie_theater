using System.Globalization;
using System.Windows.Data;

namespace movie_theater.Views;

public sealed class StartedConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        => value is DateTime start && start <= DateTime.Now;

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        => throw new NotSupportedException();
}
