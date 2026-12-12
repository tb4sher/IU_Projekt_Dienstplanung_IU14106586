using System.Globalization;
using Dienstplanung.Core;

namespace Dienstplanung.Desktop.ViewModels;

public sealed class MainWindowViewModel
{
    public MainWindowViewModel(IHeutigesDatum datum)
    {
        var heute = datum.Heute;
        var tageSeitMontag = ((int)heute.DayOfWeek + 6) % 7;
        var montag = heute.AddDays(-tageSeitMontag);
        var sonntag = montag.AddDays(6);

        Kalenderwoche = Wochenkennung(heute);
        Zeitraum = $"{montag:dd.MM.yyyy} – {sonntag:dd.MM.yyyy}";
    }

    public string Kalenderwoche { get; }

    public string Zeitraum { get; }

    public static string Wochenkennung(DateOnly tag)
    {
        var zeitpunkt = tag.ToDateTime(TimeOnly.MinValue);
        return $"KW {ISOWeek.GetWeekOfYear(zeitpunkt):00}/{ISOWeek.GetYear(zeitpunkt)}";
    }
}
