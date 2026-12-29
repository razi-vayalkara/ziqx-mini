using System;
using System.Globalization;

sealed class FinishEstimate
{

    TimeSpan previous;
    DateTime changed, started;
    bool moving;

    DateTime lastReading;

    // Never feed a projected value back into goal or finish-time calculations.
    public string DuringSync(DateTime now, bool offline)
    {
        if (lastReading == default || now.Date != lastReading.Date) return "--:--:--";
        double age = (now - lastReading).TotalSeconds;
        bool advancing = moving && (lastReading - changed).TotalSeconds <= 2;
        int extra = !offline && advancing && age > 0 && age <= 15 ? (int)age : 0;
        var display = previous + TimeSpan.FromSeconds(extra);
        return (display.TotalDays >= 1 ? previous : display).ToString(@"hh\:mm\:ss");
    }

    public string Caption(TimeSpan worked, DateTime now, int hours, bool checkedOut)
    {
        lastReading = now;
        var elapsed = now - changed;
        if (changed == default || elapsed.TotalSeconds > 5 || elapsed < TimeSpan.Zero || worked < previous) {
            started = changed = now;
            moving = false;
        } else if (worked > previous) {
            moving = Math.Abs((worked - previous - elapsed).TotalSeconds) <= 2;
            changed = now;
        }
        previous = worked;
        var goal = TimeSpan.FromHours(hours);
        if (checkedOut) {
            moving = false;
            return "Done for today";
        }
        if (worked >= goal) {
            var extra = worked - goal;
            if (extra.TotalMinutes < 1 || now.Second % 10 >= 5) return "Goal completed";
            return extra.TotalHours < 1 ? $"+{extra.Minutes} min overtime"
                : $"+{extra.Hours}h {extra.Minutes}m overtime";
        }
        if (!moving || (int)(now - started).TotalSeconds % 10 < 5) return $"{hours}h daily goal";
        var finish = changed + (goal - worked);
        return "Finish by " + finish.ToString("h:mm tt", CultureInfo.InvariantCulture);
    }
}
