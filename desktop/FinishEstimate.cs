using System;
using System.Globalization;

static class FinishEstimate
{
    public static string Caption(WorkClock clock, DateTime now, int hours)
    {
        var worked = clock.Confirmed;
        var goal = TimeSpan.FromHours(hours);
        if (clock.OnBreak) return clock.BreakCaption(Environment.TickCount64);
        if (clock.NotStarted) return "Check in now";
        if (clock.Done) return "Done for today";
        if (worked >= goal) {
            var extra = worked - goal;
            if (extra.TotalMinutes < 1 || now.Second % 10 >= 5) return "Goal completed";
            return extra.TotalHours < 1 ? $"+{extra.Minutes} min overtime"
                : $"+{extra.Hours}h {extra.Minutes}m overtime";
        }
        if (!clock.Running || now.Second % 10 < 5) return $"{hours}h daily goal";
        var finish = now + (goal - TimeSpan.FromSeconds(clock.At(Environment.TickCount64)));
        return "Finish by " + finish.ToString("h:mm tt", CultureInfo.InvariantCulture);
    }
}
