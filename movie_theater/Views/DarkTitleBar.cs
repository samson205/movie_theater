using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;

namespace movie_theater.Views;

// Подключает тёмный заголовок окна через присоединённое свойство WPF.
public static class DarkTitleBar
{
    public static readonly DependencyProperty EnabledProperty = DependencyProperty.RegisterAttached(
        "Enabled", typeof(bool), typeof(DarkTitleBar), new PropertyMetadata(false, OnChanged));

    public static bool GetEnabled(Window window) => (bool)window.GetValue(EnabledProperty);
    public static void SetEnabled(Window window, bool value) => window.SetValue(EnabledProperty, value);

    // Применяем оформление после создания системного дескриптора окна.
    private static void OnChanged(DependencyObject target, DependencyPropertyChangedEventArgs args)
    {
        if (target is not Window window || !OperatingSystem.IsWindowsVersionAtLeast(10, 0, 17763)) return;
        window.SourceInitialized -= Apply;
        if ((bool)args.NewValue) window.SourceInitialized += Apply;
    }

    // Передаём настройку заголовка диспетчеру окон Windows.
    private static void Apply(object? sender, EventArgs args)
    {
        var handle = new WindowInteropHelper((Window)sender!).Handle;
        int enabled = 1;
        // Номер атрибута тёмного заголовка зависит от сборки Windows 10.
        int attribute = OperatingSystem.IsWindowsVersionAtLeast(10, 0, 18985) ? 20 : 19;
        DwmSetWindowAttribute(handle, attribute, ref enabled, sizeof(int));
    }

    [DllImport("dwmapi.dll")]
    private static extern int DwmSetWindowAttribute(IntPtr handle, int attribute, ref int value, int size);
}
