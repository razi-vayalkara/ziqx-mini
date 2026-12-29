using System;
using System.Globalization;

sealed class FinishEstimate
{

    TimeSpan previous;
    DateTime changed, started;
    bool moving;

    public void Reset() { changed = default; moving = false; }

    public string Caption(TimeSpan worked, DateTime now, int hours)
    {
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
        if (worked >= goal) return $"{hours}h goal reached";
        if (!moving || (int)(now - started).TotalSeconds % 10 < 5) return $"{hours}h daily goal";
        var finish = changed + (goal - worked);
        return "Finish by " + finish.ToString("h:mm tt", CultureInfo.InvariantCulture);
    }
}
