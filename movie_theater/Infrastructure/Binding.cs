using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Input;

namespace movie_theater.Infrastructure;

public abstract class ViewModelBase : INotifyPropertyChanged
{
    public event PropertyChangedEventHandler? PropertyChanged;
    protected void Notify([CallerMemberName] string? name = null)
        => PropertyChanged?.Invoke(this, new(name));
}

public class RelayCommand(Action execute, Func<bool>? allowed = null) : ICommand
{
    public event EventHandler? CanExecuteChanged
    {
        add => CommandManager.RequerySuggested += value;
        remove => CommandManager.RequerySuggested -= value;
    }
    public bool CanExecute(object? parameter) => allowed?.Invoke() ?? true;
    public void Execute(object? parameter)
    {
        try { execute(); }
        catch (Exception ex) { Views.Notice.Show(ex.GetBaseException().Message, "Кинотеатр"); }
    }
}
