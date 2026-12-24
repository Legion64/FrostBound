namespace FrostBound;

internal sealed class RosterState
{
    internal bool Open { get; private set; }
    internal bool Interactive(bool host) => Open && host;
    internal bool ShowPointer(bool host, bool gameRequested) => gameRequested || Interactive(host);

    internal bool Update(bool available, bool chat, bool tabPressed)
    {
        if (!available) Open = false;
        if (!available || chat || !tabPressed) return false;
        Open = !Open;
        return true;
    }
}
