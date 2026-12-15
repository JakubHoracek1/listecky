using System.Collections.ObjectModel;
using System.Numerics;
using System.Windows;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Listecky.Models;
using Listecky.Services;

namespace Listecky.ViewModels;

public sealed partial class BoardViewModel : ObservableObject
{
    public const double BoardWidth = 2400;
    public const double BoardHeight = 1600;

    // Hrubost mřížky pro zjišťování zakrytí, vnitřní okraj lístečku, který je jistě
    // neprůhledný (rohy, natočení, zvednutí), a dosah stínu kolem lístečku.
    private const int CellSize = 8;
    private const double CoreInset = 14;
    private const double ShadowReach = 24;

    // Lísteček, který zpod ostatních vykukuje jen drobným proužkem, se nekreslí.
    // Strop chrání před zamrznutím u patologických hromad (běžně je jich vidět desítky).
    private const int MinExposedCells = 8;
    private const int MaxDrawn = 400;

    private readonly INoteRepository _repository;
    private readonly Stack<NoteViewModel> _deleted = new();
    private Rect _viewport = Rect.Empty;
    private bool _refreshPending;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(SearchSummary))]
    private string _searchText = "";

    public BoardViewModel(INoteRepository repository)
    {
        _repository = repository;

        // Pořadí v Notes je pořadí vrstev: poslední lísteček je nahoře.
        Notes = new ObservableCollection<NoteViewModel>(
            repository.GetAll()
                .OrderBy(n => n.ZIndex)
                .Select(CreateViewModel));
        Notes.CollectionChanged += (_, _) =>
        {
            OnPropertyChanged(nameof(IsEmpty));
            OnPropertyChanged(nameof(CountSummary));
            OnPropertyChanged(nameof(SearchSummary));
            ScheduleRefresh();
        };
    }

    /// <summary>Všechny lístečky odspodu nahoru.</summary>
    public ObservableCollection<NoteViewModel> Notes { get; }

    /// <summary>
    /// Jen lístečky, které je opravdu potřeba nakreslit: jsou v zobrazené části nástěnky
    /// a nejsou celé zakryté lístečky nad nimi. Díky tomu nezáleží na tom, kolik jich je.
    /// </summary>
    public ObservableCollection<NoteViewModel> VisibleNotes { get; } = new();

    /// <summary>Jak odložit přepočet viditelných lístečků (okno ho spojuje do jednoho za snímek).</summary>
    public Action<Action> Defer { get; set; } = action => action();

    /// <summary>Nastaví zobrazenou část nástěnky (v souřadnicích nástěnky).</summary>
    public void SetViewport(Rect viewport)
    {
        _viewport = viewport;
        ScheduleRefresh();
    }

    public bool IsEmpty => Notes.Count == 0;

    public string CountSummary => Notes.Count switch
    {
        0 => "zatím žádný lísteček",
        1 => "1 lísteček",
        >= 2 and <= 4 => $"{Notes.Count} lístečky",
        _ => $"{Notes.Count} lístečků"
    };

    public string SearchSummary => string.IsNullOrWhiteSpace(SearchText)
        ? ""
        : $"Nalezeno: {Notes.Count(n => n.IsMatch)} z {Notes.Count}";

    /// <summary>Vytvoří lísteček s levým horním rohem na zadané pozici.</summary>
    [RelayCommand]
    private void AddNote(Point position)
    {
        // Nový prázdný lísteček by jinak hledání hned ztlumilo.
        SearchText = "";
        var note = new Note
        {
            X = Math.Clamp(position.X, 0, BoardWidth - NoteViewModel.Width),
            Y = Math.Clamp(position.Y, 0, BoardHeight - NoteViewModel.Height),
            ZIndex = TopZIndex() + 1,
            // Barvy se u nových lístečků střídají.
            Color = NoteViewModel.Palette[Notes.Count % NoteViewModel.Palette.Count],
            Angle = Math.Round(Random.Shared.NextDouble() * 5 - 2.5, 1)
        };

        _repository.Save(note);
        var viewModel = CreateViewModel(note);
        viewModel.FocusOnLoad = true;
        Notes.Add(viewModel);
    }

    [RelayCommand]
    private void DeleteNote(NoteViewModel note)
    {
        if (Notes.Remove(note))
        {
            _repository.Delete(note.Model.Id);
            _deleted.Push(note);
            UndoDeleteCommand.NotifyCanExecuteChanged();
        }
    }

    /// <summary>Smaže všechny lístečky naráz. Vrátit se nedají.</summary>
    [RelayCommand]
    private void DeleteAll()
    {
        Notes.Clear();
        _deleted.Clear();
        _repository.DeleteAll();
        UndoDeleteCommand.NotifyCanExecuteChanged();
    }

    private bool CanUndoDelete() => _deleted.Count > 0;

    /// <summary>Vrátí naposledy smazaný lísteček (v rámci jednoho spuštění).</summary>
    [RelayCommand(CanExecute = nameof(CanUndoDelete))]
    private void UndoDelete()
    {
        var note = _deleted.Pop();
        UndoDeleteCommand.NotifyCanExecuteChanged();

        note.ApplySearch(SearchText);
        // Nové zobrazení lístečku zase přehraje úvodní animaci.
        note.AnimateEntry = true;
        // Ještě není v Notes, takže se změna vrstvy neukládá; uloží se níž celá.
        note.ZIndex = TopZIndex() + 1;
        Notes.Add(note);
        _repository.Save(note.Model);
    }

    partial void OnSearchTextChanged(string value)
    {
        foreach (var note in Notes)
        {
            note.ApplySearch(value);
        }

        // Neodpovídající lístečky jsou průhledné, takže už nic nezakrývají.
        ScheduleRefresh();
    }

    [RelayCommand]
    private void BringToFront(NoteViewModel note)
    {
        if (Notes.Count == 0 || Notes[^1] == note)
        {
            return;
        }

        var index = Notes.IndexOf(note);
        if (index < 0)
        {
            return;
        }

        Notes.Move(index, Notes.Count - 1);
        note.ZIndex = Notes[^2].ZIndex + 1;
    }

    private int TopZIndex() => Notes.Count == 0 ? 0 : Notes[^1].ZIndex;

    private NoteViewModel CreateViewModel(Note note) => new(note, OnNoteChanged) { Moved = ScheduleRefresh };

    private void ScheduleRefresh()
    {
        if (_refreshPending)
        {
            return;
        }

        _refreshPending = true;
        Defer(() =>
        {
            _refreshPending = false;
            RefreshVisible();
        });
    }

    /// <summary>Srovná <see cref="VisibleNotes"/> s tím, co je teď vidět; stávající lístečky nechá být.</summary>
    public void RefreshVisible()
    {
        var shown = FindVisible();
        var shownSet = shown.ToHashSet();
        var current = VisibleNotes.ToHashSet();

        for (var i = VisibleNotes.Count - 1; i >= 0; i--)
        {
            if (!shownSet.Contains(VisibleNotes[i]))
            {
                VisibleNotes.RemoveAt(i);
            }
        }

        // shown je shora dolů, přidává se odspodu, aby pořadí vrstev zůstalo stejné.
        for (var i = shown.Count - 1; i >= 0; i--)
        {
            if (!current.Contains(shown[i]))
            {
                VisibleNotes.Add(shown[i]);
            }
        }
    }

    /// <summary>
    /// Projde lístečky shora dolů a vynechá ty mimo zobrazenou část a ty, které zpod ostatních
    /// nevykukují aspoň <see cref="MinExposedCells"/> buňkami. Zakrývají jen lístečky, které
    /// odpovídají hledání (ostatní jsou průhledné). Vrací nejvýš <see cref="MaxDrawn"/> lístečků.
    /// </summary>
    private List<NoteViewModel> FindVisible()
    {
        var result = new List<NoteViewModel>();
        if (_viewport.IsEmpty)
        {
            return result;
        }

        var area = _viewport;
        area.Inflate(100, 100);
        area.Intersect(new Rect(0, 0, BoardWidth, BoardHeight));
        if (area.IsEmpty)
        {
            return result;
        }

        var coverage = new Coverage(area, CellSize);
        for (var i = Notes.Count - 1; i >= 0; i--)
        {
            var note = Notes[i];
            var nearArea = new Rect(
                note.X - ShadowReach, note.Y - ShadowReach,
                NoteViewModel.Width + 2 * ShadowReach, NoteViewModel.Height + 2 * ShadowReach)
                .IntersectsWith(area);
            if (!nearArea && !note.IsHeld)
            {
                continue;
            }

            var core = new Rect(
                note.X + CoreInset, note.Y + CoreInset,
                NoteViewModel.Width - 2 * CoreInset, NoteViewModel.Height - 2 * CoreInset);
            var exposed = coverage.Uncovered(core, MinExposedCells);
            if (exposed < MinExposedCells && !note.IsHeld)
            {
                continue;
            }

            result.Add(note);
            var full = note.IsMatch && coverage.Cover(core);
            if (full || result.Count >= MaxDrawn)
            {
                break;
            }
        }

        // Lístečky, do kterých se píše nebo které se táhnou, jsou už vykreslené. Zahodit je kvůli
        // zakrytí nebo stropu by zrušilo rozepsaný text (zpožděný zápis) a přerušilo tažení.
        var included = new HashSet<NoteViewModel>(result);
        foreach (var note in VisibleNotes)
        {
            if (note.IsHeld && Notes.Contains(note) && included.Add(note))
            {
                result.Add(note);
            }
        }

        return result;
    }

    /// <summary>
    /// Mřížka přes zobrazenou část nástěnky, kde každá buňka je buď už zakrytá, nebo ne.
    /// Řádky jsou bitové masky, takže kontrola lístečku stojí jen pár operací.
    /// </summary>
    private sealed class Coverage
    {
        private readonly Point _origin;
        private readonly int _cell;
        private readonly int _columns;
        private readonly int _rows;
        private readonly int _wordsPerRow;
        private readonly ulong[] _bits;
        private int _uncovered;

        public Coverage(Rect area, int cell)
        {
            _origin = area.TopLeft;
            _cell = cell;
            _columns = (int)Math.Ceiling(area.Width / cell);
            _rows = (int)Math.Ceiling(area.Height / cell);
            _wordsPerRow = (_columns + 63) / 64;
            _bits = new ulong[_rows * _wordsPerRow];
            _uncovered = _columns * _rows;
        }

        /// <summary>Kolik buněk uvnitř obdélníku je ještě nezakrytých (počítá nejvýš do <paramref name="limit"/>).</summary>
        public int Uncovered(Rect rect, int limit)
        {
            var (c0, c1, r0, r1) = CellsInside(rect);
            if (c1 <= c0 || r1 <= r0)
            {
                return 0;
            }

            // Maska se počítá jednou na slovo, ne na každý řádek.
            var count = 0;
            for (var word = c0 >> 6; word <= (c1 - 1) >> 6; word++)
            {
                var mask = Mask(word, c0, c1);
                for (var index = r0 * _wordsPerRow + word; index < r1 * _wordsPerRow; index += _wordsPerRow)
                {
                    count += BitOperations.PopCount(mask & ~_bits[index]);
                    if (count >= limit)
                    {
                        return count;
                    }
                }
            }

            return count;
        }

        /// <summary>Zakryje buňky uvnitř obdélníku. Vrací true, když je už zakrytá celá mřížka.</summary>
        public bool Cover(Rect rect)
        {
            var (c0, c1, r0, r1) = CellsInside(rect);
            if (c1 <= c0 || r1 <= r0)
            {
                return _uncovered == 0;
            }

            for (var word = c0 >> 6; word <= (c1 - 1) >> 6; word++)
            {
                var mask = Mask(word, c0, c1);
                for (var index = r0 * _wordsPerRow + word; index < r1 * _wordsPerRow; index += _wordsPerRow)
                {
                    _uncovered -= BitOperations.PopCount(mask & ~_bits[index]);
                    _bits[index] |= mask;
                }
            }

            return _uncovered == 0;
        }

        private (int C0, int C1, int R0, int R1) CellsInside(Rect rect) => (
            Math.Clamp((int)Math.Ceiling((rect.Left - _origin.X) / _cell), 0, _columns),
            Math.Clamp((int)Math.Floor((rect.Right - _origin.X) / _cell), 0, _columns),
            Math.Clamp((int)Math.Ceiling((rect.Top - _origin.Y) / _cell), 0, _rows),
            Math.Clamp((int)Math.Floor((rect.Bottom - _origin.Y) / _cell), 0, _rows));

        /// <summary>Bity slova <paramref name="word"/>, které leží ve sloupcích [c0, c1).</summary>
        private static ulong Mask(int word, int c0, int c1)
        {
            var low = Math.Max(c0, word * 64) - word * 64;
            var count = Math.Min(c1, word * 64 + 64) - word * 64 - low;
            return (count == 64 ? ulong.MaxValue : (1UL << count) - 1) << low;
        }
    }

    private void OnNoteChanged(NoteViewModel note)
    {
        // Textové pole zapisuje se zpožděním, takže změna může dorazit až po smazání.
        // Bez této kontroly by se smazaný lísteček uložil znovu.
        if (Notes.Contains(note))
        {
            _repository.Save(note.Model);
        }
    }
}
