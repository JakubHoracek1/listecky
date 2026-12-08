using System.Collections.ObjectModel;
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

    private readonly INoteRepository _repository;
    private readonly Stack<NoteViewModel> _deleted = new();

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(SearchSummary))]
    private string _searchText = "";

    public BoardViewModel(INoteRepository repository)
    {
        _repository = repository;

        Notes = new ObservableCollection<NoteViewModel>(
            repository.GetAll()
                .OrderBy(n => n.ZIndex)
                .Select(n => new NoteViewModel(n, OnNoteChanged)));
        Notes.CollectionChanged += (_, _) =>
        {
            OnPropertyChanged(nameof(IsEmpty));
            OnPropertyChanged(nameof(CountSummary));
            OnPropertyChanged(nameof(SearchSummary));
        };
    }

    public ObservableCollection<NoteViewModel> Notes { get; }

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
        Notes.Add(new NoteViewModel(note, OnNoteChanged) { FocusOnLoad = true });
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

    private bool CanUndoDelete() => _deleted.Count > 0;

    /// <summary>Vrátí naposledy smazaný lísteček (v rámci jednoho spuštění).</summary>
    [RelayCommand(CanExecute = nameof(CanUndoDelete))]
    private void UndoDelete()
    {
        var note = _deleted.Pop();
        UndoDeleteCommand.NotifyCanExecuteChanged();

        note.ApplySearch(SearchText);
        Notes.Add(note);
        _repository.Save(note.Model);
        BringToFront(note);
    }

    partial void OnSearchTextChanged(string value)
    {
        foreach (var note in Notes)
        {
            note.ApplySearch(value);
        }
    }

    [RelayCommand]
    private void BringToFront(NoteViewModel note)
    {
        var top = TopZIndex();
        if (note.ZIndex < top || Notes.Count(n => n.ZIndex == top) > 1)
        {
            note.ZIndex = top + 1;
        }
    }

    private int TopZIndex() => Notes.Count == 0 ? 0 : Notes.Max(n => n.ZIndex);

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
