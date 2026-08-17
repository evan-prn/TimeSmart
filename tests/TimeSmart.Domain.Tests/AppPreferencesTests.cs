using TimeSmart.Domain;

namespace TimeSmart.Domain.Tests;

public class AppPreferencesTests
{
    private static AppPreferences Defaut() => AppPreferences.CreateDefault(AppPreferences.SingletonId);

    [Fact]
    public void Default_UsesLightThemeAndOneHourBreak()
    {
        var preferences = Defaut();

        Assert.Equal(AppTheme.Light, preferences.Theme);
        Assert.Equal(AccentColor.Blue, preferences.Accent);
        Assert.Equal(1, preferences.RoundingMinutes);
        Assert.Equal(TimeSpan.FromHours(1), preferences.DefaultBreakDuration);
    }

    [Theory]
    [InlineData(2)]
    [InlineData(10)]
    [InlineData(0)]
    [InlineData(-5)]
    public void UpdateWorkRules_RejectsUnsupportedRounding(int arrondi)
    {
        var preferences = Defaut();

        Assert.Throws<ArgumentOutOfRangeException>(
            () => preferences.UpdateWorkRules(arrondi, TimeSpan.FromHours(1), true));
    }

    [Fact]
    public void UpdateWorkRules_RejectsBreakLongerThanFourHours()
    {
        var preferences = Defaut();

        Assert.Throws<ArgumentOutOfRangeException>(
            () => preferences.UpdateWorkRules(5, TimeSpan.FromHours(5), true));
    }

    [Fact]
    public void UpdateWorkRules_RejectsNegativeBreak()
    {
        var preferences = Defaut();

        Assert.Throws<ArgumentOutOfRangeException>(
            () => preferences.UpdateWorkRules(5, TimeSpan.FromMinutes(-1), true));
    }

    [Fact]
    public void RoundEntryTime_WithOneMinuteStep_LeavesTimeUntouched()
    {
        var preferences = Defaut();

        Assert.Equal(new TimeOnly(8, 37), preferences.RoundEntryTime(new TimeOnly(8, 37)));
    }

    [Theory]
    [InlineData(8, 32, 8, 30)]
    [InlineData(8, 33, 8, 35)]
    [InlineData(8, 37, 8, 35)]
    [InlineData(8, 38, 8, 40)]
    public void RoundEntryTime_WithFiveMinuteStep_SnapsToNearest(
        int heure, int minute, int heureAttendue, int minuteAttendue)
    {
        var preferences = Defaut();
        preferences.UpdateWorkRules(5, TimeSpan.FromHours(1), true);

        var arrondi = preferences.RoundEntryTime(new TimeOnly(heure, minute));

        Assert.Equal(new TimeOnly(heureAttendue, minuteAttendue), arrondi);
    }

    [Theory]
    [InlineData(8, 7, 8, 0)]
    [InlineData(8, 8, 8, 15)]
    [InlineData(8, 52, 8, 45)]
    [InlineData(8, 53, 9, 0)]
    public void RoundEntryTime_WithFifteenMinuteStep_SnapsToNearest(
        int heure, int minute, int heureAttendue, int minuteAttendue)
    {
        var preferences = Defaut();
        preferences.UpdateWorkRules(15, TimeSpan.FromHours(1), true);

        var arrondi = preferences.RoundEntryTime(new TimeOnly(heure, minute));

        Assert.Equal(new TimeOnly(heureAttendue, minuteAttendue), arrondi);
    }

    [Fact]
    public void RoundEntryTime_LateEvening_DoesNotWrapPastMidnight()
    {
        // 23h58 arrondi au quart d'heure donnerait minuit, soit le jour suivant :
        // une fin de journée basculerait avant son début. On reste sur le dernier pas.
        var preferences = Defaut();
        preferences.UpdateWorkRules(15, TimeSpan.FromHours(1), true);

        var arrondi = preferences.RoundEntryTime(new TimeOnly(23, 58));

        Assert.Equal(new TimeOnly(23, 45), arrondi);
    }

    [Fact]
    public void UpdateProfileDetails_TrimsAndFallsBackToParisTimeZone()
    {
        var preferences = Defaut();

        preferences.UpdateProfileDetails("  evan@exemple.fr  ", "  Développeur  ", "   ");

        Assert.Equal("evan@exemple.fr", preferences.Email);
        Assert.Equal("Développeur", preferences.JobTitle);
        Assert.Equal("Romance Standard Time", preferences.TimeZoneId);
    }
}
