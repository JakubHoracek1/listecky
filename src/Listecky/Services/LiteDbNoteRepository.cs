using Listecky.Models;
using LiteDB;

namespace Listecky.Services;

/// <summary>Ukládá lístečky do jednoho souboru pomocí knihovny LiteDB.</summary>
public sealed class LiteDbNoteRepository : INoteRepository, IDisposable
{
    private readonly LiteDatabase _database;
    private readonly ILiteCollection<Note> _notes;

    public LiteDbNoteRepository(string databasePath)
    {
        // LiteDB ve výchozím stavu ořezává mezery a prázdný text mění na null.
        // U lístečků chceme text přesně tak, jak ho uživatel napsal.
        var mapper = new BsonMapper
        {
            TrimWhitespace = false,
            EmptyStringToNull = false
        };

        _database = new LiteDatabase(databasePath, mapper);
        _notes = _database.GetCollection<Note>("notes");
    }

    public IReadOnlyList<Note> GetAll() => _notes.FindAll().ToList();

    public void Save(Note note) => _notes.Upsert(note);

    public void Delete(Guid id) => _notes.Delete(id);

    public void DeleteAll() => _notes.DeleteAll();

    public void Dispose() => _database.Dispose();
}
