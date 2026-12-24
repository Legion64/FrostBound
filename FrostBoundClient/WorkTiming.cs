using FrostBoundServer;

namespace FrostBoundClient;

internal readonly record struct WorkTiming(float NativeDuration, float Duration, float Elapsed, float Hours, bool Shared)
{
    internal static WorkTiming Calculate(float hours, float duration, float elapsed, bool shared)
    {
        if (!(hours > 0 && duration > 0 && elapsed >= 0) ||
            !float.IsFinite(hours) || !float.IsFinite(duration) || !float.IsFinite(elapsed)) return default;
        // In solo work the game's chosen display time is independent of the in-world cost.
        if (!shared) return new(duration, duration, elapsed, hours, false);
        float target = hours * Timeline.c_SecondsInHour / DataStr.c_SpeedUpTimeScale;
        return new(duration, target, target * Math.Clamp(elapsed / duration, 0f, 1f), hours, true);
    }

    // Shared timers exist only inside one native Update. Never leave a server duration
    // in a reusable panel, even if the action ends before the next frame.
    internal bool NeedsRestore(float current) => Shared && Duration != NativeDuration && current == Duration;
    internal float NativeElapsed(float after) => NativeDuration * Math.Clamp(after / Duration, 0f, 1f);
    internal int SecondsLeft => (int)MathF.Ceiling(Math.Max(0f, Duration - Elapsed));
    internal float Progress => Duration > 0 ? Math.Clamp(Elapsed / Duration, 0f, 1f) : 0;
    internal string Countdown => $"{SecondsLeft / 60:00}:{SecondsLeft % 60:00}";
    internal static WorkTiming Breakdown(bool active, float hours, float duration, float elapsed, bool shared) =>
        active ? Calculate(hours, duration, elapsed, shared) : default;

    internal float ExtraHours(float after)
    {
        if (Duration <= 0 || Shared) return 0;
        float advanced = Math.Max(0f, Math.Min(after, Duration) - Elapsed);
        return advanced * Math.Max(0f, Hours / Duration - 1f / Timeline.c_SecondsInHour);
    }
}
