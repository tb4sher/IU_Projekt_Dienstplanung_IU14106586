using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;
using Dienstplanung.Core;

namespace Dienstplanung.Infrastructure;

public static class Beispielimport
{
    public const string Dateiname = "Beispieldepot.json";

    public static Planungsdaten Lesen(string pfad, DateOnly heute)
    {
        try
        {
            using var datei = File.OpenRead(pfad);
            using var vorlage = JsonDocument.Parse(datei);
            var wurzel = vorlage.RootElement;
            if (wurzel.ValueKind != JsonValueKind.Object ||
                !wurzel.TryGetProperty("Bezugsmontag", out var bezug) || bezug.ValueKind != JsonValueKind.String ||
                !DateOnly.TryParseExact(bezug.GetString(), "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var montag) ||
                montag.DayOfWeek != DayOfWeek.Monday || !wurzel.TryGetProperty("Daten", out var inhalt))
                throw new JsonException();

            var dieseWoche = Planungswoche.Wochenbeginn(heute);
            var optionen = new JsonSerializerOptions { RespectNullableAnnotations = true, RespectRequiredConstructorParameters = true };
            optionen.Converters.Add(new Vorlagendatum(dieseWoche.DayNumber - montag.DayNumber));
            var daten = inhalt.Deserialize<Planungsdaten>(optionen) ?? throw new JsonException();
            Datenpruefung.Pruefen(daten);
            if (!daten.Wochen.Any(w => w.Montag == dieseWoche && w.Abschluss == null))
                throw new Planungsfehler("Der Beispieldatei fehlt der Entwurf für die Bezugswoche.");
            return daten;
        }
        catch (Exception e) when (e is FileNotFoundException or DirectoryNotFoundException)
        {
            throw new Planungsfehler($"Die Beispieldatei „{Dateiname}“ fehlt. Bitte den vollständigen Auslieferungsordner verwenden.");
        }
        catch (Exception e) when (e is JsonException or ArgumentOutOfRangeException or NullReferenceException)
        {
            throw new Planungsfehler($"„{Dateiname}“ enthält ungültige Beispieldaten.");
        }
    }

    // Ein gemeinsamer Zeitversatz erhält Wochentage, Nachweisfristen und Abstände der drei Wochen.
    private sealed class Vorlagendatum(int versatz) : JsonConverter<DateOnly>
    {
        public override DateOnly Read(ref Utf8JsonReader reader, Type type, JsonSerializerOptions options)
        {
            if (reader.TokenType != JsonTokenType.String ||
                !DateOnly.TryParseExact(reader.GetString(), "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var tag))
                throw new JsonException();
            return tag.AddDays(versatz);
        }

        public override void Write(Utf8JsonWriter writer, DateOnly value, JsonSerializerOptions options) =>
            writer.WriteStringValue(value.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture));
    }
}
