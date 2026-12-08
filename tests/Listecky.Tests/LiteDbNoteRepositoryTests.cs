using Listecky.Models;
using Listecky.Services;

namespace Listecky.Tests;

public sealed class LiteDbNoteRepositoryTests : IDisposable
{
    private readonly string _path = Path.Combine(Path.GetTempPath(), $"listecky-{Guid.NewGuid():N}.db");

    [Fact]
    public void SavedNoteSurvivesReopening()
    {
        var note = new Note { Text = "Koupit mléko", Color = NoteColor.Blue, X = 10, Y = 20, IsPinned = true };
        using (var repository = new LiteDbNoteRepository(_path))
        {
            repository.Save(note);
        }

        using var reopened = new LiteDbNoteRepository(_path);
        var loaded = Assert.Single(reopened.GetAll());

        Assert.Equal(note.Id, loaded.Id);
        Assert.Equal("Koupit mléko", loaded.Text);
        Assert.Equal(NoteColor.Blue, loaded.Color);
        Assert.Equal((10d, 20d), (loaded.X, loaded.Y));
        Assert.True(loaded.IsPinned);
    }

    [Theory]
    [InlineData("")]
    [InlineData("  odsazený text\n\n")]
    public void TextIsStoredExactly(string text)
    {
        using var repository = new LiteDbNoteRepository(_path);

        repository.Save(new Note { Text = text });

        Assert.Equal(text, Assert.Single(repository.GetAll()).Text);
    }

    [Fact]
    public void SaveTwiceUpdatesInsteadOfDuplicating()
    {
        using var repository = new LiteDbNoteRepository(_path);
        var note = new Note { Text = "první" };

        repository.Save(note);
        note.Text = "druhý";
        repository.Save(note);

        Assert.Equal("druhý", Assert.Single(repository.GetAll()).Text);
    }

    [Fact]
    public void DeleteRemovesNote()
    {
        using var repository = new LiteDbNoteRepository(_path);
        var note = new Note();
        repository.Save(note);

        repository.Delete(note.Id);

        Assert.Empty(repository.GetAll());
    }

    public void Dispose() => File.Delete(_path);
}
