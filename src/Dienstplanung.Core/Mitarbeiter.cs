namespace Dienstplanung.Core;

public class Mitarbeiter
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Personalnummer { get; set; } = string.Empty;
    public string Vorname { get; set; } = string.Empty;
    public string Nachname { get; set; } = string.Empty;
    public DateOnly Eintritt { get; set; }
    public decimal Wochenstunden { get; set; } = 0;
    public bool Aktiv { get; set; } = true;
    public Dictionary<Guid, DateOnly> Nachweise { get; set; } = new();

    public bool HatGueltigeWochenstunden() => Wochenstunden > 0;
    public override string ToString() => $"{Nachname}, {Vorname} ({Personalnummer})";
}
