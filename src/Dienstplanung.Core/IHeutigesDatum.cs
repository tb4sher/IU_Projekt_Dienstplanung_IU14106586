namespace Dienstplanung.Core;

/// <summary>
/// Liefert das lokale Betriebsdatum. Fachliche Prüfungen können dadurch
/// mit einem festen Datum statt mit der tatsächlichen Systemzeit arbeiten.
/// </summary>
public interface IHeutigesDatum
{
    DateOnly Heute { get; }
}
