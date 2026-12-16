using System.Globalization;
using System.Text;

namespace ConferenceExample.Conference.Application.GetConferenceProgramCalendar;

internal record CalendarEvent(
    string Uid,
    DateTimeOffset Start,
    DateTimeOffset End,
    string Summary,
    string? Location,
    string Description,
    IReadOnlyList<string> Categories
);

/// <summary>
/// Writes events as an iCalendar (RFC 5545) document: CRLF line ends, text escaped, lines folded
/// at 75 octets, times in UTC.
/// </summary>
internal static class ICalendarWriter
{
    private const int MaxLineOctets = 75;

    public static string Write(string calendarName, IEnumerable<CalendarEvent> events)
    {
        var lines = new List<string>
        {
            "BEGIN:VCALENDAR",
            "VERSION:2.0",
            "PRODID:-//ConferenceExample//Program//DE",
            "CALSCALE:GREGORIAN",
            "METHOD:PUBLISH",
            $"X-WR-CALNAME:{Escape(calendarName)}",
        };

        // Required by the format; the same for every event of one export.
        var stamp = Format(DateTimeOffset.UtcNow);

        foreach (var e in events)
        {
            lines.Add("BEGIN:VEVENT");
            lines.Add($"UID:{e.Uid}");
            lines.Add($"DTSTAMP:{stamp}");
            lines.Add($"DTSTART:{Format(e.Start)}");
            lines.Add($"DTEND:{Format(e.End)}");
            lines.Add($"SUMMARY:{Escape(e.Summary)}");
            if (!string.IsNullOrEmpty(e.Location))
                lines.Add($"LOCATION:{Escape(e.Location)}");
            if (e.Description.Length > 0)
                lines.Add($"DESCRIPTION:{Escape(e.Description)}");
            if (e.Categories.Count > 0)
                lines.Add($"CATEGORIES:{string.Join(",", e.Categories.Select(Escape))}");
            lines.Add("END:VEVENT");
        }

        lines.Add("END:VCALENDAR");

        var builder = new StringBuilder();
        foreach (var line in lines)
        {
            builder.Append(Fold(line)).Append("\r\n");
        }

        return builder.ToString();
    }

    private static string Format(DateTimeOffset value) =>
        value.ToUniversalTime().ToString("yyyyMMdd'T'HHmmss'Z'", CultureInfo.InvariantCulture);

    private static string Escape(string text) =>
        text.Replace("\\", "\\\\")
            .Replace(";", "\\;")
            .Replace(",", "\\,")
            .Replace("\r\n", "\\n")
            .Replace("\n", "\\n")
            .Replace("\r", "\\n");

    /// <summary>Breaks a line into pieces of at most 75 octets; continuations start with a space.</summary>
    private static string Fold(string line)
    {
        if (Encoding.UTF8.GetByteCount(line) <= MaxLineOctets)
            return line;

        var result = new StringBuilder();
        var octets = 0;
        foreach (var element in EnumerateTextElements(line))
        {
            var size = Encoding.UTF8.GetByteCount(element);
            // A continuation line begins with one space, which counts towards its length.
            if (octets + size > MaxLineOctets)
            {
                result.Append("\r\n ");
                octets = 1;
            }

            result.Append(element);
            octets += size;
        }

        return result.ToString();
    }

    private static IEnumerable<string> EnumerateTextElements(string text)
    {
        var enumerator = StringInfo.GetTextElementEnumerator(text);
        while (enumerator.MoveNext())
            yield return (string)enumerator.Current;
    }
}
