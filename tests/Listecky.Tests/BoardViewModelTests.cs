using System.Windows;
using Listecky.Models;
using Listecky.ViewModels;

namespace Listecky.Tests;

public class BoardViewModelTests
{
    private readonly InMemoryNoteRepository _repository = new();

    private BoardViewModel CreateBoard() => new(_repository);

    private NoteViewModel AddNote(BoardViewModel board, double x = 100, double y = 100)
    {
        board.AddNoteCommand.Execute(new Point(x, y));
        return board.Notes[^1];
    }

    [Fact]
    public void DeleteAllRemovesEverythingAndCannotBeUndone()
    {
        var board = CreateBoard();
        AddNote(board);
        AddNote(board);
        board.DeleteNoteCommand.Execute(board.Notes[0]);

        board.DeleteAllCommand.Execute(null);

        Assert.True(board.IsEmpty);
        Assert.Empty(_repository.Stored);
        Assert.False(board.UndoDeleteCommand.CanExecute(null));
    }

    [Fact]
    public void AddNoteSavesItOnTop()
    {
        var board = CreateBoard();

        var first = AddNote(board);
        var second = AddNote(board);

        Assert.Equal(2, _repository.Stored.Count);
        Assert.True(second.ZIndex > first.ZIndex);
        Assert.False(board.IsEmpty);
    }

    [Fact]
    public void NoteCannotLeaveTheBoard()
    {
        var board = CreateBoard();
        var note = AddNote(board, -50, 99999);

        Assert.Equal(0, note.X);
        Assert.Equal(BoardViewModel.BoardHeight - NoteViewModel.Height, note.Y);

        note.MoveBy(99999, -99999);

        Assert.Equal(BoardViewModel.BoardWidth - NoteViewModel.Width, note.X);
        Assert.Equal(0, note.Y);
    }

    [Fact]
    public void MovingSavesOnlyOnCommit()
    {
        var board = CreateBoard();
        var note = AddNote(board);
        var savesBefore = _repository.SaveCount;

        note.MoveBy(10, 10);
        note.MoveBy(10, 10);
        Assert.Equal(savesBefore, _repository.SaveCount);

        note.CommitPosition();
        Assert.Equal(savesBefore + 1, _repository.SaveCount);
    }

    [Fact]
    public void LateEditDoesNotResurrectDeletedNote()
    {
        var board = CreateBoard();
        var note = AddNote(board);

        board.DeleteNoteCommand.Execute(note);
        note.Text = "opožděný zápis";

        Assert.Empty(_repository.Stored);
        Assert.True(board.IsEmpty);
    }

    [Fact]
    public void BringToFrontRaisesNoteAboveOthers()
    {
        var board = CreateBoard();
        var first = AddNote(board);
        var second = AddNote(board);

        board.BringToFrontCommand.Execute(first);

        Assert.True(first.ZIndex > second.ZIndex);
    }

    private static void ShowWholeBoard(BoardViewModel board) =>
        board.SetViewport(new Rect(0, 0, BoardViewModel.BoardWidth, BoardViewModel.BoardHeight));

    [Fact]
    public void FullyCoveredNotesAreNotDrawn()
    {
        var board = CreateBoard();
        ShowWholeBoard(board);

        for (var i = 0; i < 500; i++)
        {
            AddNote(board);
        }

        var visible = Assert.Single(board.VisibleNotes);
        Assert.Same(board.Notes[^1], visible);
        Assert.Equal(500, board.Notes.Count);
    }

    [Fact]
    public void ScatteredNotesAreAllDrawn()
    {
        var board = CreateBoard();
        ShowWholeBoard(board);

        AddNote(board, 0, 0);
        AddNote(board, 600, 0);
        AddNote(board, 0, 600);
        // Jen částečně zakrytý lísteček se kreslí.
        AddNote(board, 100, 0);

        Assert.Equal(4, board.VisibleNotes.Count);
    }

    [Fact]
    public void DensePileOfManyNotesKeepsDrawnCountSmall()
    {
        var random = new Random(1);
        for (var i = 0; i < 20_000; i++)
        {
            var note = new Note { ZIndex = i, X = random.Next(0, 2170), Y = random.Next(0, 1370) };
            _repository.Stored[note.Id] = note;
        }

        var board = CreateBoard();
        // Levý horní roh nástěnky: tady se okno otevře a kolem okraje je krytí nejřidší.
        board.SetViewport(new Rect(0, 0, 1160, 600));

        Assert.InRange(board.VisibleNotes.Count, 1, 400);
        Assert.All(board.VisibleNotes, n => Assert.True(n.X < 1160 + 100 && n.Y < 600 + 100));
        Assert.Equal(20_000, board.Notes.Count);
    }

    [Fact]
    public void NotesOutsideViewportAreNotDrawn()
    {
        var board = CreateBoard();
        board.SetViewport(new Rect(0, 0, 500, 500));

        var near = AddNote(board, 100, 100);
        AddNote(board, 1500, 1000);

        Assert.Same(near, Assert.Single(board.VisibleNotes));

        board.SetViewport(new Rect(1400, 900, 500, 500));

        Assert.Same(board.Notes[1], Assert.Single(board.VisibleNotes));
    }

    [Fact]
    public void RemovingTopNoteRevealsTheOneBelow()
    {
        var board = CreateBoard();
        ShowWholeBoard(board);
        var below = AddNote(board);
        var top = AddNote(board);
        Assert.Same(top, Assert.Single(board.VisibleNotes));

        board.DeleteNoteCommand.Execute(top);

        Assert.Same(below, Assert.Single(board.VisibleNotes));
    }

    [Fact]
    public void MovingTopNoteAwayRevealsTheOneBelow()
    {
        var board = CreateBoard();
        ShowWholeBoard(board);
        var below = AddNote(board);
        var top = AddNote(board);

        top.MoveBy(400, 0);

        Assert.Equal(2, board.VisibleNotes.Count);
        Assert.Contains(below, board.VisibleNotes);
    }

    [Fact]
    public void NotesFilteredOutBySearchDoNotHideOthers()
    {
        var board = CreateBoard();
        ShowWholeBoard(board);
        var below = AddNote(board);
        below.Text = "mléko";
        var top = AddNote(board);
        top.Text = "chleba";
        Assert.Same(top, Assert.Single(board.VisibleNotes));

        board.SearchText = "mleko";

        Assert.Equal(2, board.VisibleNotes.Count);
        Assert.Contains(below, board.VisibleNotes);
    }

    [Fact]
    public void NoteBeingEditedIsAlwaysDrawn()
    {
        var board = CreateBoard();
        ShowWholeBoard(board);
        var edited = AddNote(board);
        edited.IsEditing = true;
        AddNote(board);

        board.RefreshVisible();

        Assert.Contains(edited, board.VisibleNotes);
    }

    [Fact]
    public void HeldNoteStaysDrawnEvenWhenViewportIsFullyCoveredAboveIt()
    {
        var board = CreateBoard();
        // Zobrazená část leží celá uvnitř lístečku, takže ho nahoře zakryje úplně.
        board.SetViewport(new Rect(150, 150, 20, 20));
        var held = AddNote(board);
        held.IsDragging = true;
        AddNote(board);

        Assert.Contains(held, board.VisibleNotes);

        held.IsDragging = false;
        board.RefreshVisible();

        Assert.DoesNotContain(held, board.VisibleNotes);
    }

    [Fact]
    public void ZOrderFollowsCollectionOrderAfterBringToFrontAndUndo()
    {
        var board = CreateBoard();
        var first = AddNote(board);
        var second = AddNote(board);
        var third = AddNote(board);

        board.BringToFrontCommand.Execute(first);
        Assert.Equal([second, third, first], board.Notes);

        board.DeleteNoteCommand.Execute(first);
        AddNote(board);
        board.UndoDeleteCommand.Execute(null);

        Assert.Same(first, board.Notes[^1]);
        Assert.Equal(board.Notes.OrderBy(n => n.ZIndex), board.Notes);
        Assert.Equal(board.Notes.Select(n => n.ZIndex).Distinct().Count(), board.Notes.Count);
    }

    [Fact]
    public void PinnedNoteCannotBeMoved()
    {
        var note = AddNote(CreateBoard());

        note.TogglePinCommand.Execute(null);
        note.MoveBy(50, 50);

        Assert.Equal((100d, 100d), (note.X, note.Y));
        Assert.True(Assert.Single(_repository.Stored.Values).IsPinned);
    }

    [Fact]
    public void ChangingColorIsSaved()
    {
        var note = AddNote(CreateBoard());

        note.ChangeColorCommand.Execute(NoteColor.Purple);

        Assert.Equal(NoteColor.Purple, Assert.Single(_repository.Stored.Values).Color);
    }

    [Fact]
    public void UndoRestoresDeletedNote()
    {
        var board = CreateBoard();
        var note = AddNote(board);
        note.Text = "vrať mě";
        Assert.False(board.UndoDeleteCommand.CanExecute(null));

        board.DeleteNoteCommand.Execute(note);
        board.UndoDeleteCommand.Execute(null);

        Assert.Equal("vrať mě", Assert.Single(board.Notes).Text);
        Assert.Single(_repository.Stored);
        Assert.False(board.UndoDeleteCommand.CanExecute(null));
    }

    [Theory]
    [InlineData("mleko")]
    [InlineData("MLÉKO ")]
    public void SearchIgnoresCaseAndDiacritics(string query)
    {
        var board = CreateBoard();
        var milk = AddNote(board);
        milk.Text = "Koupit mléko";
        var other = AddNote(board);
        other.Text = "Zavolat domů";

        board.SearchText = query;

        Assert.True(milk.IsMatch);
        Assert.False(other.IsMatch);
        Assert.Equal("Nalezeno: 1 z 2", board.SearchSummary);
    }

    [Fact]
    public void AddingNoteClearsSearch()
    {
        var board = CreateBoard();
        var note = AddNote(board);
        board.SearchText = "nic takového";

        AddNote(board);

        Assert.Equal("", board.SearchText);
        Assert.True(note.IsMatch);
    }

    [Fact]
    public void NotesAreLoadedFromRepository()
    {
        AddNote(CreateBoard()).Text = "uložený";

        var reloaded = CreateBoard();

        Assert.Equal("uložený", Assert.Single(reloaded.Notes).Text);
    }
}
