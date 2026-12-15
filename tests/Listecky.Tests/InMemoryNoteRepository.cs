using Listecky.Models;
using Listecky.Services;

namespace Listecky.Tests;

internal sealed class InMemoryNoteRepository : INoteRepository
{
    public Dictionary<Guid, Note> Stored { get; } = new();

    public int SaveCount { get; private set; }

    public IReadOnlyList<Note> GetAll() => Stored.Values.ToList();

    public void Save(Note note)
    {
        SaveCount++;
        Stored[note.Id] = note;
    }

    public void Delete(Guid id) => Stored.Remove(id);

    public void DeleteAll() => Stored.Clear();
}
