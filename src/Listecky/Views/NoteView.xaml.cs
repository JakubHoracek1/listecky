using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;
using Listecky.ViewModels;

namespace Listecky.Views;

/// <summary>Vzhled jednoho lístečku. Code-behind řeší jen animace a fokus.</summary>
public partial class NoteView : UserControl
{
    private bool _isDragging;
    private bool _isFalling;

    public NoteView()
    {
        InitializeComponent();
        Loaded += OnLoaded;
        Unloaded += OnUnloaded;

        // Kliknutí na lísteček nesmí propadnout na nástěnku (tam dvojklik přidává nový).
        MouseLeftButtonDown += (_, e) => e.Handled = true;

        MouseEnter += (_, _) => UpdateLift();
        MouseLeave += (_, _) => UpdateLift();
        AddHandler(Thumb.DragStartedEvent, new DragStartedEventHandler((_, _) => SetDragging(true)));
        AddHandler(Thumb.DragCompletedEvent, new DragCompletedEventHandler((_, _) => SetDragging(false)));
    }

    private NoteViewModel? Note => DataContext as NoteViewModel;

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        if (Note is not { } note)
        {
            return;
        }

        // Při odkrytí zpod jiných lístečků nebo posunu nástěnky se animace nepřehrává znovu.
        if (note.AnimateEntry)
        {
            note.AnimateEntry = false;
            PlayEntry();
        }

        if (note.FocusOnLoad)
        {
            note.FocusOnLoad = false;
            Dispatcher.BeginInvoke(() => Editor.Focus(), DispatcherPriority.Input);
        }
    }

    private void OnUnloaded(object sender, RoutedEventArgs e)
    {
        // Zmizelé zobrazení už nepíše ani netáhne; zbylý příznak by lísteček držel ve vykreslování.
        if (Note is { } note)
        {
            note.IsEditing = false;
            note.IsDragging = false;
        }
    }

    private void OnEditorGotFocus(object sender, KeyboardFocusChangedEventArgs e)
    {
        if (Note is { } note)
        {
            note.IsEditing = true;
        }
    }

    // Binding zapisuje se zpožděním, při opuštění pole text uložíme hned.
    private void OnEditorLostFocus(object sender, KeyboardFocusChangedEventArgs e)
    {
        if (Note is { } note)
        {
            note.IsEditing = false;
        }

        Editor.GetBindingExpression(TextBox.TextProperty)?.UpdateSource();
    }

    private void SetDragging(bool dragging)
    {
        _isDragging = dragging && Note is { IsPinned: false };
        if (Note is { } note)
        {
            note.IsDragging = _isDragging;
            if (!dragging)
            {
                // Po puštění může lísteček zmizet z vykreslování (je mimo viditelnou část).
                note.Moved?.Invoke();
            }
        }

        UpdateLift();
    }

    /// <summary>Čím výš je lísteček nad nástěnkou, tím je větší a stín vzdálenější a slabší.</summary>
    private void UpdateLift()
    {
        var (scale, offset, opacity) =
            _isDragging ? (1.06, 18.0, 0.3) :
            IsMouseOver && Note is { IsPinned: false } ? (1.025, 7.0, 0.38) :
            (1.0, 0.0, 0.42);

        Animate(LiftScale, ScaleTransform.ScaleXProperty, scale, 160);
        Animate(LiftScale, ScaleTransform.ScaleYProperty, scale, 160);
        Animate(ShadowMove, TranslateTransform.YProperty, offset, 160);
        Shadow.BeginAnimation(OpacityProperty, Animation(opacity, 160));
    }

    private void PlayEntry()
    {
        var ease = new BackEase { Amplitude = 0.5, EasingMode = EasingMode.EaseOut };
        var shrink = new DoubleAnimation(1.14, 1, TimeSpan.FromMilliseconds(320)) { EasingFunction = ease };

        EntryScale.BeginAnimation(ScaleTransform.ScaleXProperty, shrink);
        EntryScale.BeginAnimation(ScaleTransform.ScaleYProperty, shrink);
        Body.BeginAnimation(OpacityProperty, new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(180)));
    }

    /// <summary>Lísteček nejdřív odpadne z nástěnky a teprve potom se smaže.</summary>
    private void OnDeleteClick(object sender, RoutedEventArgs e)
    {
        if (_isFalling || Note is not { } note || Window.GetWindow(this)?.DataContext is not BoardViewModel board)
        {
            return;
        }

        _isFalling = true;
        IsHitTestVisible = false;

        var fade = Animation(0, 280);
        fade.Completed += (_, _) => board.DeleteNoteCommand.Execute(note);

        Animate(FallMove, TranslateTransform.YProperty, 110, 280, EasingMode.EaseIn);
        Animate(FallRotate, RotateTransform.AngleProperty, 16, 280, EasingMode.EaseIn);
        Body.BeginAnimation(OpacityProperty, fade);
    }

    private static DoubleAnimation Animation(double to, int milliseconds, EasingMode mode = EasingMode.EaseOut) =>
        new(to, TimeSpan.FromMilliseconds(milliseconds)) { EasingFunction = new CubicEase { EasingMode = mode } };

    private static void Animate(
        Animatable target, DependencyProperty property, double to, int milliseconds,
        EasingMode mode = EasingMode.EaseOut) =>
        target.BeginAnimation(property, Animation(to, milliseconds, mode));
}
