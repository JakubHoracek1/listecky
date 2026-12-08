using CommunityToolkit.Mvvm.ComponentModel;
using Listecky.Models;

namespace Listecky.ViewModels;

/// <summary>Jeden lísteček na nástěnce. Každou trvalou změnu hlásí přes <c>changed</c>.</summary>
public sealed partial class NoteViewModel : ObservableObject
{
    public const double Width = 230;
    public const double Height = 230;

    private readonly Action<NoteViewModel> _changed;

    public NoteViewModel(Note model, Action<NoteViewModel> changed)
    {
        Model = model;
        _changed = changed;
    }

    public Note Model { get; }

    public double Angle => Model.Angle;

    public DateTime CreatedAt => Model.CreatedAt;

    /// <summary>Nově vytvořený lísteček si po zobrazení vezme kurzor.</summary>
    public bool FocusOnLoad { get; set; }

    public string Text
    {
        get => Model.Text;
        set
        {
            if (SetProperty(Model.Text, value, Model, (m, v) => m.Text = v))
            {
                _changed(this);
            }
        }
    }

    public double X
    {
        get => Model.X;
        private set => SetProperty(Model.X, value, Model, (m, v) => m.X = v);
    }

    public double Y
    {
        get => Model.Y;
        private set => SetProperty(Model.Y, value, Model, (m, v) => m.Y = v);
    }

    public int ZIndex
    {
        get => Model.ZIndex;
        set
        {
            if (SetProperty(Model.ZIndex, value, Model, (m, v) => m.ZIndex = v))
            {
                _changed(this);
            }
        }
    }

    /// <summary>
    /// Posune lísteček v rámci nástěnky. Během tažení se neukládá,
    /// uložení spustí až <see cref="CommitPosition"/>.
    /// </summary>
    public void MoveBy(double dx, double dy)
    {
        X = Math.Clamp(X + dx, 0, BoardViewModel.BoardWidth - Width);
        Y = Math.Clamp(Y + dy, 0, BoardViewModel.BoardHeight - Height);
    }

    public void CommitPosition() => _changed(this);
}
