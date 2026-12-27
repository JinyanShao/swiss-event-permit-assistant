using SwissEventPermitAssistant.Domain.Results;

namespace SwissEventPermitAssistant.Domain.Rules;

/// <summary>
/// Captures a single Fribourg (Europe/Zurich) civil date per evaluation so deadline
/// status does not drift when hosted on a UTC server near Swiss midnight.
/// </summary>
public readonly record struct FribourgCalendar
{
    private static readonly TimeZoneInfo Zone = TimeZoneInfo.FindSystemTimeZoneById("Europe/Zurich");

    public FribourgCalendar(TimeProvider clock)
    {
        Today = DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(clock.GetUtcNow(), Zone).DateTime);
    }

    public DateOnly Today { get; }

    internal Deadline CreateDaysBefore(string id, string label, DateOnly eventDate, int days, string sourceId)
    {
        var date = eventDate.AddDays(-days);
        return new Deadline(id, label, date, $"Au moins {days} jours avant la manifestation.", DeadlineStatusFor(date), sourceId);
    }

    internal Deadline CreateMonthsBefore(string id, string label, DateOnly eventDate, int months, string sourceId)
    {
        var date = eventDate.AddMonths(-months);
        return new Deadline(id, label, date, $"Au moins {months} mois avant la manifestation.", DeadlineStatusFor(date), sourceId);
    }

    internal DeadlineStatus DeadlineStatusFor(DateOnly date)
    {
        if (date < Today)
        {
            return DeadlineStatus.Passed;
        }

        return date.DayNumber - Today.DayNumber <= 14 ? DeadlineStatus.Approaching : DeadlineStatus.Confirmed;
    }
}
