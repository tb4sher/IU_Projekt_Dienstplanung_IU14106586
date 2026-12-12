namespace Dienstplanung.Core;

public enum Qualifikationstyp { Unbefristet, Befristet, Unterweisungsgebunden }
public enum Abwesenheitsart { Urlaub, Krankheit, Fortbildung, Sonstiges }

public sealed class Qualifikationsart
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Name { get; set; } = "";
    public Qualifikationstyp Typ { get; set; }
    public int Monate { get; set; } = 12;
    public DateOnly? Frist(DateOnly stichtag) => Typ switch
    {
        Qualifikationstyp.Unbefristet => null,
        Qualifikationstyp.Befristet => stichtag,
        _ => stichtag.AddMonths(Monate)
    };
    public override string ToString() => Name;
}

public sealed class Schichtart
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Name { get; set; } = "";
    public TimeOnly Beginn { get; set; } = new(6, 0);
    public TimeOnly Ende { get; set; } = new(14, 0);
    public int Pause { get; set; } = 30;
    public bool Ausgleich { get; set; }
    public bool Aktiv { get; set; } = true;
    public HashSet<Guid> Anforderungen { get; set; } = new();
    // Montag bis Sonntag. Jede Planungswoche erhält davon eine unabhängige Kopie.
    public int[] Vorlage { get; set; } = new int[7];
    public DateTime Von(DateOnly tag) => tag.ToDateTime(Beginn);
    public DateTime Bis(DateOnly tag) => tag.ToDateTime(Ende).AddDays(Ende < Beginn ? 1 : 0);
    public override string ToString() => Name;
}

public sealed record Abwesenheit(Guid Person, DateOnly Von, DateOnly Bis, Abwesenheitsart Art);
public sealed record Wunsch(Guid Person, DateOnly Tag, Guid? Schichtart);
public sealed record Zuweisung(Guid Person, bool Uebersteuert)
{
    // Beim Abschluss oder bei einer späteren Ersatzzuweisung festgehalten.
    // Bei älteren abgeschlossenen Plänen ist der damalige Status unbekannt.
    public bool? AktivBeiFreigabe { get; init; }
}
public sealed class Schicht
{
    public DateOnly Tag { get; set; }
    public Guid Art { get; set; }
    public int Bedarf { get; set; }
    public List<Zuweisung> Besetzung { get; set; } = new();
    // Eine gemeldete Person darf für dieselbe Schicht auch später nicht als Ersatz zurückkehren.
    public HashSet<Guid> Ausfaelle { get; set; } = new();
    public int Ersatzplaetze { get; set; }
}
public sealed class Planungswoche
{
    public DateOnly Montag { get; set; }
    public DateOnly? Abschluss { get; set; }
    public List<Schicht> Schichten { get; set; } = new();
    public static DateOnly Wochenbeginn(DateOnly tag) => tag.AddDays(-(((int)tag.DayOfWeek + 6) % 7));
}
public sealed class Regelparameter
{
    public decimal Ruhezeit { get; set; } = 11;
    public decimal Schichtstunden { get; set; } = 10;
    public int Arbeitstage { get; set; } = 6;
    public int Wochen { get; set; } = 8;
    public decimal Toleranz { get; set; } = 1;
    public int Warnfrist { get; set; } = 30;
}
public sealed class Planungsdaten
{
    public int Version { get; set; } = 1;
    public List<Mitarbeiter> Personal { get; set; } = new();
    public List<Qualifikationsart> Qualifikationen { get; set; } = new();
    public List<Schichtart> Arten { get; set; } = new();
    public List<Abwesenheit> Abwesenheiten { get; set; } = new();
    public List<Wunsch> Wuensche { get; set; } = new();
    public List<Planungswoche> Wochen { get; set; } = new();
    public Regelparameter Regeln { get; set; } = new();
    public Schichtart Art(Guid id) => Arten.Single(a => a.Id == id);
    public Mitarbeiter Person(Guid id) => Personal.Single(p => p.Id == id);
    public Planungswoche Woche(DateOnly montag) => Wochen.Single(w => w.Montag == montag);
}
public sealed class Planungsfehler(string meldung) : Exception(meldung);
public sealed record Konflikt(string Gruppe, string Regel, string Meldung, Schicht? Schicht, Guid? Person);
public sealed record Anteil(Mitarbeiter Person, int Ist, decimal Soll)
{
    public decimal Rueckstand => Soll - Ist;
}
public sealed record Kandidat(Mitarbeiter Person, string[] Hinweise, decimal Rueckstand, int Wunschwert)
{
    public override string ToString() => Hinweise.Length == 0 ? Person.ToString() : $"{Person} · {string.Join(", ", Hinweise)}";
}
