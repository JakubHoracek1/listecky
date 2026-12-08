namespace Listecky.Models;

/// <summary>Jeden lísteček tak, jak se ukládá do databáze.</summary>
public sealed class Note
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Text { get; set; } = "";
    public NoteColor Color { get; set; } = NoteColor.Yellow;
    public double X { get; set; }
    public double Y { get; set; }
    public int ZIndex { get; set; }

    /// <summary>Mírné natočení ve stupních, aby nástěnka nepůsobila strojově.</summary>
    public double Angle { get; set; }

    /// <summary>Připnutý lísteček nejde přesouvat.</summary>
    public bool IsPinned { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.Now;
}
