namespace FrostBoundClient;

internal sealed class ExitSave
{
    internal enum Step { Wait, Request, Leave, Failed, TimedOut }
    private enum Phase { Idle, Queued, Saving, Saved, Failed }
    private Phase phase;
    private long deadline;

    internal bool Begin(long now)
    {
        if (phase != Phase.Idle) return false;
        deadline = now + 30_000;
        phase = Phase.Queued;
        return true;
    }

    internal void Complete(bool success)
    {
        if (phase == Phase.Saving) phase = success ? Phase.Saved : Phase.Failed;
    }

    internal void Cancel() => phase = Phase.Idle;

    internal Step Tick(long now, bool busy)
    {
        if (phase == Phase.Idle) return Step.Wait;
        if (phase == Phase.Failed) return Finish(Step.Failed);
        if (phase == Phase.Saved && !busy) return Finish(Step.Leave);
        if (now >= deadline) return Finish(Step.TimedOut);
        if (phase != Phase.Queued || busy) return Step.Wait;
        phase = Phase.Saving;
        return Step.Request;
    }

    private Step Finish(Step result)
    {
        Cancel();
        return result;
    }
}
