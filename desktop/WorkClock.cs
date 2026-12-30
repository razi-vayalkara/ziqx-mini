using System;

// SampledAt is captured in the page, before WebView2 delivers the result.
sealed record WorkReading(string Time, string State, double SampledAt, int? Timeline, int? Start);

sealed class WorkClock
{
    long anchor, lastFresh, refreshedAt = -1, lastSample;
    int seconds, tolerance = 1;
    int? start, previousTimeline;
    DateTime day;
    public bool Running { get; private set; }
    public bool Done { get; private set; }
    public bool NotStarted { get; private set; }
    public TimeSpan Confirmed { get; private set; }

    public void Refreshing(long now) => refreshedAt = now;

    // Use elapsed time, not the number of dispatcher ticks. Cap unverified work.
    public int At(long now) => seconds + (Running ?
        (int)Math.Max(0, (Math.Min(now, lastFresh + 90000) - anchor) / 1000) : 0);

    public string Display(long now, DateTime today) =>
        day != today.Date ? "--:--:--" : TimeSpan.FromSeconds(Math.Min(86399, At(now))).ToString(@"hh\:mm\:ss");

    public bool Accept(WorkReading r, long now, DateTimeOffset received)
    {
        if (r == null || !TimeSpan.TryParseExact(r.Time, @"hh\:mm\:ss", null, out var time)) return false;
        long age = received.ToUnixTimeMilliseconds() - (long)r.SampledAt;
        if (age < -1000 || age > 15000 || received.AddMilliseconds(-age).Date != received.Date) return false;
        long sampled = now - Math.Max(0, age);
        if (sampled < lastSample) return false;
        bool sameDay = day == received.Date;
        bool sameSession = sameDay && (start == null || r.Start == null || start == r.Start);
        bool advancing = sameSession && time > Confirmed;
        bool running = r.State == "active" || (r.State == "unknown" && sameSession &&
            (advancing || (Running && sampled - lastFresh < 3000 && time == Confirmed)));
        int exact = (int)time.TotalSeconds;
        int expected = At(sampled);

        // Timeline deltas include recorded breaks. Its minute boundaries are rounded,
        // so use them to detect session changes, never to round the seconds timer.
        bool interrupted = previousTimeline is int before && r.Timeline is int after &&
            Math.Abs(after - before - (sampled - lastSample) / 1000) > 2;
        bool continuous = sameSession && Running && running && !interrupted;
        if (continuous && sampled - lastFresh >= 90000 && time == Confirmed) return false;
        if (refreshedAt >= 0)
            tolerance = (int)Math.Clamp((sampled - refreshedAt + 999) / 1000, 1, 8);
        if (!continuous) tolerance = 1;
        // A reload may return the value from the start of the request. Preserve
        // the live anchor for small lags, but accept corrections and state changes.
        if (!continuous || exact > expected || (advancing && expected - exact > tolerance) ||
            (time < Confirmed && expected - exact > tolerance)) {
            anchor = sampled;
            seconds = exact;
        }
        if (!continuous || time != Confirmed) lastFresh = sampled;
        refreshedAt = -1;
        lastSample = sampled;
        day = received.Date;
        start = r.Start;
        previousTimeline = r.Timeline;
        Confirmed = time;
        Running = running;
        Done = r.State == "done";
        NotStarted = r.State == "idle" && time == TimeSpan.Zero;
        return true;
    }
}
