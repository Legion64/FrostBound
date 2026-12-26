namespace FrostBound;

// Persist only observable states in the gear snapshot. A projectile is the
// edge that releases the string, so joining a scene cannot replay a shot.
internal enum BowPose { Empty, Nocked, Drawing, Aiming }

internal sealed class BowMotion
{
    internal float Draw { get; private set; }
    internal float Raise { get; private set; }
    internal float Ready { get; private set; }
    internal float Nock { get; private set; }
    internal float FollowThrough { get; private set; }
    bool released;

    internal void Release()
    {
        if (Nock <= 0 && Draw <= 0) return;
        FollowThrough = Draw;
        released = true;
        Nock = 0;
    }

    internal void Advance(BowPose pose, float dt)
    {
        bool pulling = pose is BowPose.Drawing or BowPose.Aiming;
        if (!pulling) released = false;
        FollowThrough = Math.Max(0, FollowThrough - dt / .32f);
        bool loading = pose != BowPose.Empty && !released && FollowThrough == 0;
        // Keep lowering both arms after the arrow has left the string.
        Ready = loading ? Math.Min(1, Ready + dt / .32f) : Math.Max(0, Ready - dt / .56f);
        // Wait until the drawing hand is near the string to show the arrow.
        Nock = loading ? Math.Clamp(Ready * 2.5f - 1.5f, 0, 1) : 0;
        bool aim = pulling && loading;
        Raise = aim ? Math.Min(1, Raise + dt / .46f) :
            Math.Max(FollowThrough, Raise - dt / .43f);
        Draw = aim ? Math.Min(Nock, Draw + dt / (pose == BowPose.Aiming ? .24f : .85f)) :
            Math.Max(0, Draw - dt / (FollowThrough > 0 ? .055f : .38f));
    }

    internal void Reset()
    {
        Draw = Raise = Ready = Nock = FollowThrough = 0;
        released = false;
    }
}
