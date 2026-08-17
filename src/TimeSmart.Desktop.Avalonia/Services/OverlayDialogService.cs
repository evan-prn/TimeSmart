using Avalonia.Controls;
using CommunityToolkit.Mvvm.ComponentModel;

namespace TimeSmart.Desktop.Services;

public sealed partial class OverlayDialogService : ObservableObject, IDialogService
{
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsOpen))]
    private Control? _content;

    private TaskCompletionSource<bool>? _attente;

    public bool IsOpen => Content is not null;

    public Task<bool> ShowAsync(Control content)
    {
        // Une seconde ouverture pendant qu'un dialogue est affiche laisserait le premier
        // appelant bloque indefiniment : on le libere par un refus explicite.
        _attente?.TrySetResult(false);

        _attente = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        Content = content;
        return _attente.Task;
    }

    public void Close(bool result)
    {
        Content = null;
        _attente?.TrySetResult(result);
        _attente = null;
    }
}
