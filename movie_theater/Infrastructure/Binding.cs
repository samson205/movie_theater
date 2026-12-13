using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Input;

namespace movie_theater.Infrastructure;

// Базовый класс моделей представления уведомляет WPF об изменении данных.
public abstract class ViewModelBase : INotifyPropertyChanged
{
    public event PropertyChangedEventHandler? PropertyChanged;
    // По умолчанию CallerMemberName подставляет имя свойства. Пустая строка обновляет все привязки.
    protected void Notify([CallerMemberName] string? name = null)
        => PropertyChanged?.Invoke(this, new(name));
}

// Связывает команду WPF с действием и необязательной проверкой его доступности.
public class RelayCommand(Action execute, Func<bool>? allowed = null) : ICommand
{
    // При повторной проверке команд WPF обновляет доступность связанных кнопок.
    public event EventHandler? CanExecuteChanged
    {
        add => CommandManager.RequerySuggested += value;
        remove => CommandManager.RequerySuggested -= value;
    }
    // Если условие не задано, действие доступно всегда.
    public bool CanExecute(object? parameter) => allowed?.Invoke() ?? true;
    // Выполняем команду и показываем пользователю причину ошибки.
    public void Execute(object? parameter)
    {
        try { execute(); }
        catch (Exception ex) { Views.Notice.Show(ex.GetBaseException().Message, "Кинотеатр"); }
    }
}
