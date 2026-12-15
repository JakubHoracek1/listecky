using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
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

    public static IReadOnlyList<NoteColor> Palette { get; } = Enum.GetValues<NoteColor>();

    public Note Model { get; }

    public double Angle => Model.Angle;

    public string CreatedLabel => FormatCreated(Model.CreatedAt, DateTime.Now);

    /// <summary>"dnes 14:05", "včera 9:12", jinak datum.</summary>
    public static string FormatCreated(DateTime created, DateTime now) =>
        created.Date == now.Date ? $"dnes {created:H:mm}"
        : created.Date == now.Date.AddDays(-1) ? $"včera {created:H:mm}"
        : created.Year == now.Year ? $"{created.Day}. {created.Month}."
        : $"{created.Day}. {created.Month}. {created.Year}";

    /// <summary>Nově vytvořený lísteček si po zobrazení vezme kurzor.</summary>
    public bool FocusOnLoad { get; set; }

    /// <summary>Úvodní animace se přehraje jen při prvním zobrazení, ne při každém odkrytí.</summary>
    public bool AnimateEntry { get; set; } = true;

    /// <summary>Do lístečku se právě píše, takže se nesmí zahodit z vykreslování.</summary>
    public bool IsEditing { get; set; }

    /// <summary>Lísteček se právě táhne; zmizením z vykreslování by se tažení přerušilo a poloha neuložila.</summary>
    public bool IsDragging { get; set; }

    /// <summary>Lísteček, který se nesmí zahodit z vykreslování (píše se do něj nebo se táhne).</summary>
    public bool IsHeld => IsEditing || IsDragging;

    /// <summary>Zavolá se při posunu, aby nástěnka přepočítala, co je vidět.</summary>
    public Action? Moved { get; set; }

    /// <summary>Odpovídá hledanému výrazu? Neodpovídající lístečky se ztlumí.</summary>
    [ObservableProperty]
    private bool _isMatch = true;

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

    public NoteColor Color
    {
        get => Model.Color;
        private set
        {
            if (SetProperty(Model.Color, value, Model, (m, v) => m.Color = v))
            {
                _changed(this);
            }
        }
    }

    public bool IsPinned
    {
        get => Model.IsPinned;
        private set
        {
            if (SetProperty(Model.IsPinned, value, Model, (m, v) => m.IsPinned = v))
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
        if (IsPinned)
        {
            return;
        }

        X = Math.Clamp(X + dx, 0, BoardViewModel.BoardWidth - Width);
        Y = Math.Clamp(Y + dy, 0, BoardViewModel.BoardHeight - Height);
        Moved?.Invoke();
    }

    public void CommitPosition() => _changed(this);

    /// <summary>Porovnává bez ohledu na velikost písmen a diakritiku ("mleko" najde "Mléko").</summary>
    public void ApplySearch(string query) =>
        IsMatch = string.IsNullOrWhiteSpace(query)
            || CultureInfo.InvariantCulture.CompareInfo.IndexOf(
                Text, query.Trim(), CompareOptions.IgnoreCase | CompareOptions.IgnoreNonSpace) >= 0;

    [RelayCommand]
    private void ChangeColor(NoteColor color) => Color = color;

    [RelayCommand]
    private void TogglePin() => IsPinned = !IsPinned;
}
