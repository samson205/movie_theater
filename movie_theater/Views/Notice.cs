using System.Windows;
using System.Windows.Controls;

namespace movie_theater.Views;

// Показывает сообщения и запрашивает подтверждение действий в едином стиле приложения.
public static class Notice
{
    public static void Show(string message, string title) => Display(message, title, null);

    // Возвращаем true только при явном подтверждении действия.
    public static bool Confirm(string message, string title, string action)
        => Display(message, title, action);

    // Если действие не задано, в диалоге достаточно одной кнопки закрытия.
    private static bool Display(string message, string title, string? action)
    {
        var app = Application.Current;
        var owner = app.Windows.OfType<Window>().FirstOrDefault(w => w.IsActive);
        var dialog = new Window
        {
            Owner = owner,
            WindowStartupLocation = owner == null ? WindowStartupLocation.CenterScreen : WindowStartupLocation.CenterOwner,
            Width = 430,
            MaxHeight = SystemParameters.WorkArea.Height,
            SizeToContent = SizeToContent.Height,
            ResizeMode = ResizeMode.NoResize,
            Style = (Style)app.FindResource("Shell"),
            Title = title
        };
        var body = new DockPanel { Margin = new Thickness(24) };
        dialog.Content = body;
        var heading = new TextBlock { Text = title, FontSize = 21, FontWeight = FontWeights.SemiBold, TextWrapping = TextWrapping.Wrap };
        DockPanel.SetDock(heading, Dock.Top);
        body.Children.Add(heading);
        var buttons = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right };
        DockPanel.SetDock(buttons, Dock.Bottom);
        body.Children.Add(buttons);
        if (action != null) buttons.Children.Add(new Button { Content = "Отмена", IsCancel = true });
        var accept = new Button
        {
            Content = action ?? "Закрыть",
            Style = (Style)app.FindResource(action == "Удалить" ? "Delete" : "Primary"),
            IsDefault = action == null,
            IsCancel = action == null
        };
        if (action != null) accept.Click += (_, _) => dialog.DialogResult = true;
        buttons.Children.Add(accept);
        body.Children.Add(new ScrollViewer
        {
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
            Margin = new Thickness(0, 14, 0, 20),
            Content = new TextBlock { Text = message, TextWrapping = TextWrapping.Wrap }
        });
        return dialog.ShowDialog() == true;
    }
}
