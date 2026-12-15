using Listecky.Models;

namespace Listecky.Services;

public interface INoteRepository
{
    IReadOnlyList<Note> GetAll();

    /// <summary>Vloží nový lísteček, nebo přepíše existující se stejným Id.</summary>
    void Save(Note note);

    void Delete(Guid id);

    void DeleteAll();
}
