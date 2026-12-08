using System.Windows.Controls.Primitives;
using Listecky.ViewModels;
using Microsoft.Xaml.Behaviors;

namespace Listecky.Behaviors;

/// <summary>Přesouvá lísteček tažením za úchyt (<see cref="Thumb"/>).</summary>
public sealed class DragNoteBehavior : Behavior<Thumb>
{
    protected override void OnAttached()
    {
        base.OnAttached();
        AssociatedObject.DragDelta += OnDragDelta;
        AssociatedObject.DragCompleted += OnDragCompleted;
    }

    protected override void OnDetaching()
    {
        AssociatedObject.DragDelta -= OnDragDelta;
        AssociatedObject.DragCompleted -= OnDragCompleted;
        base.OnDetaching();
    }

    private void OnDragDelta(object sender, DragDeltaEventArgs e)
    {
        if (AssociatedObject.DataContext is not NoteViewModel note)
        {
            return;
        }

        // Úchyt je natočený spolu s lístečkem, posun myši je proto potřeba
        // přepočítat zpět do souřadnic nástěnky.
        var radians = note.Angle * Math.PI / 180;
        var (sin, cos) = Math.SinCos(radians);
        note.MoveBy(
            e.HorizontalChange * cos - e.VerticalChange * sin,
            e.HorizontalChange * sin + e.VerticalChange * cos);
    }

    private void OnDragCompleted(object sender, DragCompletedEventArgs e) =>
        (AssociatedObject.DataContext as NoteViewModel)?.CommitPosition();
}
