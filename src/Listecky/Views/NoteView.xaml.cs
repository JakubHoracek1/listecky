using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Threading;
using Listecky.ViewModels;

namespace Listecky.Views;

public partial class NoteView : UserControl
{
    public NoteView()
    {
        InitializeComponent();
        Loaded += OnLoaded;

        // Kliknutí na lísteček nesmí propadnout na nástěnku (tam dvojklik přidává nový).
        MouseLeftButtonDown += (_, e) => e.Handled = true;
    }

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        if (DataContext is NoteViewModel { FocusOnLoad: true } note)
        {
            note.FocusOnLoad = false;
            Dispatcher.BeginInvoke(() => Editor.Focus(), DispatcherPriority.Input);
        }
    }

    // Binding zapisuje se zpožděním, při opuštění pole text uložíme hned.
    private void OnEditorLostFocus(object sender, KeyboardFocusChangedEventArgs e) =>
        Editor.GetBindingExpression(TextBox.TextProperty)?.UpdateSource();
}
