using Dienstplanung.Core;

namespace Dienstplanung.Infrastructure;

public sealed class Systemdatum : IHeutigesDatum
{
    public DateOnly Heute => DateOnly.FromDateTime(DateTime.Today);
}
