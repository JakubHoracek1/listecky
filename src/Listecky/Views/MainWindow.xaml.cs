using System.ComponentModel;
using System.Windows;
using System.Windows.Input;
using CommunityToolkit.Mvvm.Input;
using Listecky.ViewModels;
using Wpf.Ui.Controls;

namespace Listecky.Views;

public partial class MainWindow : FluentWindow
{
    private readonly BoardViewModel _board;

    public MainWindow(BoardViewModel board)
    {
        _board = board;
        InitializeComponent();
        DataContext = board;
        BoardSurface.Background = CorkTexture.Create();

        InputBindings.Add(new KeyBinding(new RelayCommand(AddNoteInView), Key.N, ModifierKeys.Control));
    }

    protected override void OnClosing(CancelEventArgs e)
    {
        // Ztráta fokusu uloží rozepsaný text.
        Keyboard.ClearFocus();
        base.OnClosing(e);
    }

    private void OnAddNoteClick(object sender, RoutedEventArgs e) => AddNoteInView();

    /// <summary>Přidá lísteček doprostřed právě viditelné části nástěnky.</summary>
    private void AddNoteInView()
    {
        // Malý rozptyl, aby se lístečky neskládaly přesně na sebe.
        var x = Scroller.HorizontalOffset + (Scroller.ViewportWidth - NoteViewModel.Width) / 2
                + Random.Shared.Next(-120, 121);
        var y = Scroller.VerticalOffset + (Scroller.ViewportHeight - NoteViewModel.Height) / 2
                + Random.Shared.Next(-80, 81);

        _board.AddNoteCommand.Execute(new Point(x, y));
    }

    private void OnBoardMouseDown(object sender, MouseButtonEventArgs e)
    {
        if (e.ClickCount == 2)
        {
            var click = e.GetPosition(BoardSurface);
            // Špendlík skončí přesně pod kurzorem.
            _board.AddNoteCommand.Execute(new Point(click.X - NoteViewModel.Width / 2, click.Y - 16));
        }
        else
        {
            Keyboard.ClearFocus();
        }

        e.Handled = true;
    }
}
