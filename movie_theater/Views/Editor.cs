using System.Windows;
using System.Windows.Controls;

namespace movie_theater.Views;

// Общее окно для ввода данных фильма, зала или сеанса.
public class Editor : Window
{
    private readonly StackPanel fields = new();

    // Ограничиваем высоту формы рабочей областью экрана и включаем прокрутку длинных форм.
    public Editor(string title)
    {
        Owner = Application.Current.MainWindow;
        Style = (Style)FindResource("Shell");
        Title = title;
        Width = 440;
        SizeToContent = SizeToContent.Height;
        MaxHeight = SystemParameters.WorkArea.Height;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        Content = new ScrollViewer { Content = fields, Padding = new Thickness(24),
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
        fields.Children.Add(new TextBlock { Text = title, Style = (Style)FindResource("Title") });
    }

    // Добавляем подпись и поле, сохраняя конкретный тип элемента управления.
    private T Add<T>(string label, T input) where T : Control
    {
        fields.Children.Add(new TextBlock { Text = label, Style = (Style)FindResource("Label") });
        fields.Children.Add(input);
        return input;
    }

    public TextBox Text(string label, object? value = null)
        => Add(label, new TextBox { Text = value?.ToString() ?? "" });

    public DatePicker Date(DateTime value) => Add("Дата", new DatePicker { SelectedDate = value });

    // Показываем текущее значение или первый доступный вариант из списка.
    public ComboBox Choice<T>(string label, List<T> values, T? current, string display = "")
        => Add(label, new ComboBox { ItemsSource = values, DisplayMemberPath = display,
            SelectedItem = current ?? values.FirstOrDefault() });

    // Закрываем форму после успешного сохранения. При ошибке введённые данные остаются в полях.
    public bool Save(Action apply)
    {
        var buttons = new StackPanel { Orientation = Orientation.Horizontal,
            HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0,20,0,0) };
        buttons.Children.Add(new Button { Content = "Отмена", IsCancel = true });
        var save = new Button { Content = "Сохранить", IsDefault = true, Style = (Style)FindResource("Primary") };
        save.Click += (_, _) =>
        {
            try { apply(); DialogResult = true; }
            catch (Exception ex)
            {
                Notice.Show(ex is FormatException or OverflowException
                    ? "Проверьте числовые поля и формат времени ЧЧ:ММ." : ex.GetBaseException().Message, Title);
            }
        };
        buttons.Children.Add(save);
        fields.Children.Add(buttons);
        return ShowDialog() == true;
    }
}
