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
