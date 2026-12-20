using System;
using System.Windows.Input;

namespace DontWasteYourGame.Window;

/// <summary>Collega un pulsante a un'azione.</summary>
public sealed class Command(Action action) : ICommand
{
    // I comandi sono sempre attivi, quindi l'evento non serve.
    public event EventHandler? CanExecuteChanged { add { } remove { } }

    public bool CanExecute(object? parameter) => true;

    public void Execute(object? parameter) => action();
}
