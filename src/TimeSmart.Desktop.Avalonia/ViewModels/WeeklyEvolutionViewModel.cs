using System.Collections.ObjectModel;
using TimeSmart.Application;

namespace TimeSmart.Desktop.ViewModels;

public sealed class WeeklyEvolutionViewModel
{
    public ObservableCollection<WeeklyEvolutionBarViewModel> Bars { get; } = new();

    public void Update(IReadOnlyList<WeekBalancePoint> points)
    {
        Bars.Clear();
        for (var i = 0; i < points.Count; i++)
            Bars.Add(new WeeklyEvolutionBarViewModel(points[i], isCurrentWeek: i == points.Count - 1));
    }
}
