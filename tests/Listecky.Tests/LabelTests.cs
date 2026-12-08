using System.Windows;
using Listecky.ViewModels;

namespace Listecky.Tests;

public class LabelTests
{
    [Theory]
    [InlineData("2026-12-08T09:05:00", "dnes 9:05")]
    [InlineData("2026-12-07T23:59:00", "včera 23:59")]
    [InlineData("2026-03-02T12:00:00", "2. 3.")]
    [InlineData("2025-12-31T12:00:00", "31. 12. 2025")]
    public void CreatedDateIsShownInFriendlyForm(string created, string expected)
    {
        var now = new DateTime(2026, 12, 8, 14, 0, 0);

        Assert.Equal(expected, NoteViewModel.FormatCreated(DateTime.Parse(created), now));
    }

    [Theory]
    [InlineData(0, "zatím žádný lísteček")]
    [InlineData(1, "1 lísteček")]
    [InlineData(3, "3 lístečky")]
    [InlineData(5, "5 lístečků")]
    public void NoteCountUsesCzechPlurals(int count, string expected)
    {
        var board = new BoardViewModel(new InMemoryNoteRepository());
        for (var i = 0; i < count; i++)
        {
            board.AddNoteCommand.Execute(new Point(0, 0));
        }

        Assert.Equal(expected, board.CountSummary);
    }
}
