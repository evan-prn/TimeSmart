namespace TimeSmart.Domain;

public sealed class WeeklySchedule
{
    public const int SingletonId = 1;

    public int Id { get; }
    public TimeSpan Monday { get; private set; }
    public TimeSpan Tuesday { get; private set; }
    public TimeSpan Wednesday { get; private set; }
    public TimeSpan Thursday { get; private set; }
    public TimeSpan Friday { get; private set; }
    public TimeSpan Saturday { get; private set; }
    public TimeSpan Sunday { get; private set; }

    public WeeklySchedule(int id, TimeSpan monday, TimeSpan tuesday, TimeSpan wednesday,
        TimeSpan thursday, TimeSpan friday, TimeSpan saturday, TimeSpan sunday)
    {
        Id = id;
        Update(monday, tuesday, wednesday, thursday, friday, saturday, sunday);
    }

    public static WeeklySchedule CreateDefault(int id) =>
        new(id, TimeSpan.FromHours(7), TimeSpan.FromHours(7), TimeSpan.FromHours(7),
            TimeSpan.FromHours(7), TimeSpan.FromHours(7), TimeSpan.Zero, TimeSpan.Zero);

    public TimeSpan TotalWeeklyDuration => Monday + Tuesday + Wednesday + Thursday + Friday + Saturday + Sunday;

    public TimeSpan GetExpectedDuration(DayOfWeek dayOfWeek) => dayOfWeek switch
    {
        DayOfWeek.Monday => Monday,
        DayOfWeek.Tuesday => Tuesday,
        DayOfWeek.Wednesday => Wednesday,
        DayOfWeek.Thursday => Thursday,
        DayOfWeek.Friday => Friday,
        DayOfWeek.Saturday => Saturday,
        DayOfWeek.Sunday => Sunday,
        _ => throw new ArgumentOutOfRangeException(nameof(dayOfWeek))
    };

    public void Update(TimeSpan monday, TimeSpan tuesday, TimeSpan wednesday, TimeSpan thursday,
        TimeSpan friday, TimeSpan saturday, TimeSpan sunday)
    {
        foreach (var duration in new[] { monday, tuesday, wednesday, thursday, friday, saturday, sunday })
        {
            if (duration < TimeSpan.Zero || duration > TimeSpan.FromHours(24))
                throw new ArgumentOutOfRangeException(nameof(duration), "Une durée quotidienne doit être comprise entre 0 et 24 heures.");
        }

        Monday = monday;
        Tuesday = tuesday;
        Wednesday = wednesday;
        Thursday = thursday;
        Friday = friday;
        Saturday = saturday;
        Sunday = sunday;
    }
}
